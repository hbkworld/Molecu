using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace MolecuAPINetStd
{
    public enum EthernetState
    {
        /// <summary>One connected adapter has the host IP.</summary>
        Ready,
        /// <summary>No wired Ethernet adapter is present (USB adapter / dock not plugged in).</summary>
        NoAdapter,
        /// <summary>An adapter is configured with the host IP but has no link (cable unplugged or gateway off).</summary>
        LinkDown,
        /// <summary>The host IP is already used by another device on that network.</summary>
        AddressConflict,
        /// <summary>More than one connected adapter has the host IP.</summary>
        MultipleConfigured,
        /// <summary>Exactly one connected adapter without a usable address: it can be configured automatically.</summary>
        NotConfigured,
        /// <summary>Several connected adapters could be the one connected to the gateway.</summary>
        NotConfiguredAmbiguous,
        /// <summary>No adapter has the host IP and no connected adapter is available for the gateway.</summary>
        NoLink
    }

    public class EthernetDiagnosis
    {
        public EthernetState State { get; set; }

        /// <summary>The adapter the state refers to, if a single one applies.</summary>
        public NetworkInterface Adapter { get; set; }

        /// <summary>The adapters involved, for states that concern several adapters.</summary>
        public List<NetworkInterface> Adapters { get; set; } = new List<NetworkInterface>();

        /// <summary>Other adapters with the host IP saved; they are set to DHCP when <see cref="Adapter"/> is configured.</summary>
        public List<NetworkInterface> OtherConfigured { get; set; } = new List<NetworkInterface>();

        /// <summary>NotConfigured because another adapter holds the host IP that <see cref="Adapter"/> has saved.</summary>
        public bool AddressHeldElsewhere { get; set; }

        public bool HasGatewayLink => State == EthernetState.Ready || State == EthernetState.AddressConflict || State == EthernetState.NotConfigured;

        public bool LinkMissing => State == EthernetState.LinkDown || State == EthernetState.NoLink || State == EthernetState.NoAdapter;
    }

    public enum ConfigureResult { Success, Cancelled, Failed, AddressConflict, NotReady }

    /// <summary>
    /// Detects and (optionally) configures the network adapter connected to the Molecu gateway.
    /// </summary>
    public static class GatewayNetwork
    {
        public const string HostIp = "192.168.0.4";
        public const string SubnetMask = "255.255.255.0";
        private const string SubnetPrefix = "192.168.0.";

        private const int ERROR_CANCELLED = 1223;

        private static readonly string[] ExcludedDescriptions =
        {
            "virtual", "hyper-v", "bluetooth", "vpn", "tap-", "wan miniport", "loopback",
            "npcap", "vmware", "virtualbox", "wintun", "wireguard"
        };

        public static EthernetDiagnosis Diagnose()
        {
            var wired = GetWiredAdapters().ToList();
            if (wired.Count == 0)
                return new EthernetDiagnosis { State = EthernetState.NoAdapter };

            var configured = wired.Where(IsConfiguredWithHostIp).ToList();
            var configuredUp = configured.Where(IsUp).ToList();

            if (configuredUp.Count > 1)
                return new EthernetDiagnosis { State = EthernetState.MultipleConfigured, Adapters = configuredUp };

            if (configuredUp.Count == 1)
            {
                var nic = configuredUp[0];
                var others = configured.Where(n => n.Id != nic.Id).ToList();
                var ipState = GetHostIpState(nic);

                // Windows activates a static IP on one adapter only; a disconnected adapter can keep it.
                if (ipState == null && others.Any(n => GetHostIpState(n) != null))
                    return new EthernetDiagnosis { State = EthernetState.NotConfigured, Adapter = nic, OtherConfigured = others, AddressHeldElsewhere = true };

                var state = ipState == DuplicateAddressDetectionState.Duplicate
                    ? EthernetState.AddressConflict
                    : EthernetState.Ready;
                return new EthernetDiagnosis { State = state, Adapter = nic };
            }

            // Checked before LinkDown: the configured adapter may have been replaced (e.g. hub swapped for a direct adapter).
            var candidates = wired.Where(nic => IsUp(nic) && IsUnconfiguredCandidate(nic)).ToList();
            if (candidates.Count == 1)
                return new EthernetDiagnosis { State = EthernetState.NotConfigured, Adapter = candidates[0], OtherConfigured = configured };
            if (candidates.Count > 1)
                return new EthernetDiagnosis { State = EthernetState.NotConfiguredAmbiguous, Adapters = candidates };

            if (configured.Count > 0)
                return new EthernetDiagnosis { State = EthernetState.LinkDown, Adapter = configured[0], Adapters = configured };

            return new EthernetDiagnosis { State = EthernetState.NoLink, Adapters = wired };
        }

        /// <summary>
        /// Sets the static IP on the adapter via netsh (prompts for UAC elevation once). Adapters in
        /// <paramref name="resetToDhcp"/> are switched to DHCP first, so they cannot keep holding the address.
        /// </summary>
        public static ConfigureResult ConfigureAdapter(NetworkInterface nic, IEnumerable<NetworkInterface> resetToDhcp)
        {
            // The target is reset too: re-setting an identical saved static IP is rejected and would not re-activate it.
            // Joined with "&" so a failed reset does not skip the rest; the exit code is that of the last command.
            var commands = (resetToDhcp ?? Enumerable.Empty<NetworkInterface>())
                .Where(n => n.Id != nic.Id)
                .Concat(new[] { nic })
                .Select(n => $"netsh interface ipv4 set address name=\"{n.Name}\" source=dhcp")
                .Concat(new[] { $"netsh interface ipv4 set address name=\"{nic.Name}\" static {HostIp} {SubnetMask}" });

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c " + string.Join(" & ", commands),
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (var p = Process.Start(psi))
                {
                    if (p == null || !p.WaitForExit(15000) || p.ExitCode != 0) return ConfigureResult.Failed;
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == ERROR_CANCELLED)
            {
                return ConfigureResult.Cancelled;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return ConfigureResult.Failed;
            }

            var dad = WaitForAddressReady(nic.Id, TimeSpan.FromSeconds(15));
            if (dad == DuplicateAddressDetectionState.Duplicate) return ConfigureResult.AddressConflict;
            return IsUsable(dad) ? ConfigureResult.Success : ConfigureResult.NotReady;
        }

        /// <summary>
        /// Waits until the host IP on the adapter has passed duplicate address detection, so sockets can bind to it.
        /// Returns the last observed state (null if the address is not present).
        /// </summary>
        public static DuplicateAddressDetectionState? WaitForAddressReady(string adapterId, TimeSpan timeout)
        {
            var sw = Stopwatch.StartNew();
            DuplicateAddressDetectionState? state;
            while (true)
            {
                var nic = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n => n.Id == adapterId);
                state = nic == null ? null : GetHostIpState(nic);
                if (IsUsable(state) || state == DuplicateAddressDetectionState.Duplicate || sw.Elapsed >= timeout)
                    return state;
                System.Threading.Thread.Sleep(250);
            }
        }

        public static bool IsUsable(DuplicateAddressDetectionState? state)
        {
            return state == DuplicateAddressDetectionState.Preferred || state == DuplicateAddressDetectionState.Deprecated;
        }

        public static string Describe(NetworkInterface nic)
        {
            return $"\"{nic.Name}\" ({nic.Description})";
        }

        private static IEnumerable<NetworkInterface> GetWiredAdapters()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic => (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                               || nic.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet
                               || nic.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT
                               || nic.NetworkInterfaceType == NetworkInterfaceType.FastEthernetFx
                               || nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet3Megabit)
                              && nic.OperationalStatus != OperationalStatus.NotPresent
                              && !ExcludedDescriptions.Any(x => nic.Description.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        private static bool IsUp(NetworkInterface nic)
        {
            return nic.OperationalStatus == OperationalStatus.Up;
        }

        private static bool IsConfiguredWithHostIp(NetworkInterface nic)
        {
            return GetIPv4(nic).Any(ip => ip.ToString() == HostIp) || HasStaticHostIpInRegistry(nic);
        }

        // Registry access via P/Invoke: netstandard2.0 has no Microsoft.Win32.Registry without an extra package.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegGetValue(IntPtr hkey, string subKey, string value, int flags, out int type, byte[] data, ref int size);

        private static readonly IntPtr HKEY_LOCAL_MACHINE = new IntPtr(unchecked((int)0x80000002));
        private const int RRF_RT_REG_DWORD = 0x10;
        private const int RRF_RT_REG_MULTI_SZ = 0x20;

        /// <summary>
        /// Windows does not report the static address of an adapter without link,
        /// so the persisted TCP/IP configuration is checked as well.
        /// </summary>
        private static bool HasStaticHostIpInRegistry(NetworkInterface nic)
        {
            string key = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{nic.Id}";

            var dword = new byte[4];
            int size = dword.Length;
            if (RegGetValue(HKEY_LOCAL_MACHINE, key, "EnableDHCP", RRF_RT_REG_DWORD, out _, dword, ref size) != 0
                || BitConverter.ToInt32(dword, 0) != 0)
                return false;

            size = 0;
            if (RegGetValue(HKEY_LOCAL_MACHINE, key, "IPAddress", RRF_RT_REG_MULTI_SZ, out _, null, ref size) != 0 || size == 0)
                return false;
            var data = new byte[size];
            if (RegGetValue(HKEY_LOCAL_MACHINE, key, "IPAddress", RRF_RT_REG_MULTI_SZ, out _, data, ref size) != 0)
                return false;

            return Encoding.Unicode.GetString(data, 0, size).Split('\0').Contains(HostIp);
        }

        /// <summary>Connected adapter without an address on another network (none, APIPA or in the gateway subnet).</summary>
        private static bool IsUnconfiguredCandidate(NetworkInterface nic)
        {
            return GetIPv4(nic).All(ip =>
            {
                string s = ip.ToString();
                return s.StartsWith("169.254.") || s.StartsWith(SubnetPrefix);
            });
        }

        private static DuplicateAddressDetectionState? GetHostIpState(NetworkInterface nic)
        {
            var addr = nic.GetIPProperties().UnicastAddresses
                .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork && u.Address.ToString() == HostIp);
            return addr?.DuplicateAddressDetectionState;
        }

        private static IEnumerable<IPAddress> GetIPv4(NetworkInterface nic)
        {
            return nic.GetIPProperties().UnicastAddresses
                .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(u => u.Address);
        }
    }
}
