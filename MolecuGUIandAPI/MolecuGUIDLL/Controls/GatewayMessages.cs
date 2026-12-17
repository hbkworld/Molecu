using MolecuAPINetStd;
using MolekuGUIDLL.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;

namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// All gateway connection messages, kept together so they share one structure:
    /// heading (what is wrong) - USB/Ethernet status - "What to do" bullets - optional user manual link.
    /// </summary>
    public static class GatewayMessages
    {
        private static string Ip => GatewayNetwork.HostIp;
        private static string Mask => GatewayNetwork.SubnetMask;
        private static string IpSetting => $"IP address **{Ip}**, subnet mask **{Mask}**";
        private const string WhatToDo = "**What to do**";

        public static List<StatusItem> Status(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            var items = new List<StatusItem>();

            switch (usb.State)
            {
                case UsbState.Found:
                    items.Add(new StatusItem { Label = "USB", Level = StatusLevel.Ok, Text = $"Connected (COM{usb.ComPort})" });
                    break;
                case UsbState.DriverProblem:
                    items.Add(new StatusItem { Label = "USB", Level = StatusLevel.Warning, Text = "Connected, serial port not working" });
                    break;
                default:
                    items.Add(new StatusItem { Label = "USB", Level = StatusLevel.Missing, Text = "Not detected" });
                    break;
            }

            switch (eth.State)
            {
                case EthernetState.Ready:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Ok, Text = $"Connected (\"{eth.Adapter.Name}\")" });
                    break;
                case EthernetState.NotConfigured:
                    items.Add(new StatusItem
                    {
                        Label = "Ethernet",
                        Level = StatusLevel.Warning,
                        Text = eth.AddressHeldElsewhere
                            ? $"Connected (\"{eth.Adapter.Name}\"), {Ip} held by another adapter"
                            : $"Connected, adapter \"{eth.Adapter.Name}\" not configured"
                    });
                    break;
                case EthernetState.NotConfiguredAmbiguous:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Warning, Text = "Several possible adapters, none configured" });
                    break;
                case EthernetState.MultipleConfigured:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Warning, Text = $"Several adapters use {Ip}" });
                    break;
                case EthernetState.AddressConflict:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Warning, Text = "Connected, IP address conflict" });
                    break;
                case EthernetState.NoAdapter:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Missing, Text = "No adapter found" });
                    break;
                default:
                    items.Add(new StatusItem { Label = "Ethernet", Level = StatusLevel.Missing, Text = "Not detected" });
                    break;
            }

            return items;
        }

        // ---------------------------------------------------------------- Gateway / cables

        /// <param name="connected">True if the PC was already connected (the gateway was switched off or unplugged afterwards).</param>
        public static DialogSpec GatewayOff(UsbDiagnosis usb, EthernetDiagnosis eth, bool connected = false)
        {
            var spec = new DialogSpec
            {
                Title = "Gateway not detected",
                Heading = "The gateway is switched off or not connected.",
                Status = Status(usb, eth),
                HelpPage = UserManual.SetupPage,
                Lines =
                {
                    WhatToDo,
                    "• Switch on the gateway with the front power button (the indicator turns green).",
                    "• Check the **USB** cable (gateway port 'PC Con').",
                    "• Check the **Ethernet** cable (gateway port 'Data Out')."
                }
            };
            if (connected) spec.Lines.Add("• Then click **Disconnect** and **Connect**.");
            return spec;
        }

        /// <param name="connected">True if the USB connection was lost after connecting.</param>
        public static DialogSpec UsbNotDetected(UsbDiagnosis usb, EthernetDiagnosis eth, bool connected = false)
        {
            var spec = new DialogSpec
            {
                Title = "USB not detected",
                Heading = connected
                    ? "The gateway is on, but the **USB** connection was lost."
                    : "The gateway is on, but the **USB** connection is not detected.",
                Status = Status(usb, eth),
                HelpPage = UserManual.SetupPage,
                Lines =
                {
                    WhatToDo,
                    "• Check the **USB** cable between the gateway port 'PC Con' and the PC.",
                    "• Connect it directly to the PC rather than through a hub or dock."
                }
            };
            if (connected) spec.Lines.Add("• Then click **Disconnect** and **Connect**.");
            return spec;
        }

        public static DialogSpec UsbDriverProblem(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            return new DialogSpec
            {
                Title = "USB driver problem",
                Heading = "The gateway is connected through **USB**, but its serial port is not working.",
                Status = Status(usb, eth),
                Lines =
                {
                    WhatToDo,
                    "• Unplug and replug the **USB** cable.",
                    "• If the problem persists, reinstall the FTDI USB driver."
                }
            };
        }

        public static DialogSpec EthernetNotDetected(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            bool gatewayOn = usb.State != UsbState.NotFound;
            var spec = new DialogSpec
            {
                Title = "Ethernet not detected",
                Heading = gatewayOn
                    ? "The gateway is on, but the **Ethernet** connection is not detected."
                    : "The **Ethernet** connection to the gateway is not detected.",
                Status = Status(usb, eth),
                HelpPage = UserManual.SetupPage,
                Lines =
                {
                    WhatToDo,
                    "• Check the **Ethernet** cable between the gateway port 'Data Out' and the PC.",
                    "• Check that the **Ethernet** adapter or dock is plugged into the PC."
                }
            };
            if (!gatewayOn) spec.Lines.Add("• Check that the gateway is switched on.");
            return spec;
        }

        public static DialogSpec NoEthernetAdapter(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            return new DialogSpec
            {
                Title = "No Ethernet adapter",
                Heading = "No **Ethernet** adapter was found on this PC.",
                Status = Status(usb, eth),
                HelpPage = UserManual.SetupPage,
                Lines =
                {
                    WhatToDo,
                    "• Plug in the **Ethernet** adapter or docking station used for the gateway.",
                    "• Connect it to the gateway port 'Data Out'."
                }
            };
        }

        // ---------------------------------------------------------------- Serial port

        public static DialogSpec PortNotFound(int selectedPort, UsbDiagnosis usb)
        {
            return new DialogSpec
            {
                Title = "Serial port not found",
                Heading = $"COM{selectedPort} does not exist.",
                Lines =
                {
                    WhatToDo,
                    usb.State == UsbState.Found
                        ? $"• Select **COM{usb.ComPort}** (the gateway) or **Auto**."
                        : "• Select another port or **Auto**."
                }
            };
        }

        /// <summary>Buttons: "Use COM{detected}", "Use COM{selected}", "Cancel".</summary>
        public static DialogSpec DifferentPort(int selectedPort, int detectedPort)
        {
            return new DialogSpec
            {
                Kind = DialogKind.Question,
                Title = "Different serial port selected",
                Heading = $"The gateway is on **COM{detectedPort}**, but **COM{selectedPort}** is selected.",
                Buttons = new[] { $"Use COM{detectedPort}", $"Use COM{selectedPort}", "Cancel" }
            };
        }

        public static DialogSpec PortInUse(int port)
        {
            return new DialogSpec
            {
                Title = "Serial port in use",
                Heading = $"COM{port} could not be opened.",
                Lines =
                {
                    WhatToDo,
                    "• Close other programs using it (another Molecu GUI, a Python session or a serial terminal).",
                    "• Unplug and replug the **USB** cable."
                }
            };
        }

        public static DialogSpec ConnectFailed(int port)
        {
            return new DialogSpec
            {
                Title = "Connection failed",
                Heading = $"Could not connect to the gateway on COM{port}.",
                Lines = { "• See the log for details." }
            };
        }

        // ---------------------------------------------------------------- Ethernet configuration

        /// <summary>Buttons: "Configure", "Cancel".</summary>
        public static DialogSpec ConfigureAdapter(NetworkInterface nic, UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            var spec = new DialogSpec
            {
                Kind = DialogKind.Question,
                Title = "Configure Ethernet adapter",
                Heading = eth.AddressHeldElsewhere
                    ? $"The **Ethernet** adapter connected to the gateway cannot use {Ip}, because another adapter holds it."
                    : "The **Ethernet** adapter connected to the gateway is not configured.",
                Status = Status(usb, eth),
                Changes = { new ChangeItem { Name = nic.Name, Detail = nic.Description, NewValue = $"{Ip} / {Mask}" } },
                Lines = { "Administrator permission is required." },
                Buttons = new[] { "Configure", "Cancel" }
            };
            foreach (var other in eth.OtherConfigured.Where(n => n.Id != nic.Id))
                spec.Changes.Add(new ChangeItem { Name = other.Name, Detail = other.Description, NewValue = "Automatic (DHCP)" });
            return spec;
        }

        public static DialogSpec AdminPermissionDenied()
        {
            return new DialogSpec
            {
                Title = "Administrator permission required",
                Heading = "Administrator permission was not granted, so the **Ethernet** adapter was not configured.",
                HelpPage = UserManual.ManualIpPage,
                Lines =
                {
                    WhatToDo,
                    "• Click **Connect** again and accept the Windows prompt, or",
                    $"• Ask your IT department to set {IpSetting} (it requires administrator rights)."
                }
            };
        }

        public static DialogSpec IpNotActiveYet()
        {
            return new DialogSpec
            {
                Kind = DialogKind.Information,
                Title = "IP address not active yet",
                Heading = "The IP address is set, but not active yet.",
                Lines = { "• Wait a few seconds and click **Connect** again." }
            };
        }

        public static DialogSpec ConfigureFailed(NetworkInterface nic)
        {
            return new DialogSpec
            {
                Title = "Configuration failed",
                Heading = $"The IP address could not be set on {GatewayNetwork.Describe(nic)}.",
                HelpPage = UserManual.ManualIpPage,
                Lines =
                {
                    WhatToDo,
                    $"• Set {IpSetting} manually."
                }
            };
        }

        public static DialogSpec AddressConflict(NetworkInterface nic, UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            return new DialogSpec
            {
                Title = "IP address conflict",
                Heading = $"Another device already uses {Ip}.",
                Status = Status(usb, eth),
                HelpPage = UserManual.AdaptersPage,
                Lines =
                {
                    WhatToDo,
                    $"• Connect the **Ethernet** adapter {GatewayNetwork.Describe(nic)} directly to the gateway, not to an office network or switch."
                }
            };
        }

        public static DialogSpec MultipleAdaptersConfigured(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            var spec = new DialogSpec
            {
                Title = "IP address used twice",
                Heading = $"Several **Ethernet** adapters use {Ip}:",
                Status = Status(usb, eth),
                HelpPage = UserManual.AdaptersPage
            };
            spec.Lines.AddRange(eth.Adapters.Select(n => "• " + GatewayNetwork.Describe(n)));
            spec.Lines.Add("");
            spec.Lines.Add(WhatToDo);
            spec.Lines.Add($"• Keep {Ip} only on the adapter connected to the gateway.");
            spec.Lines.Add("• Set the others to 'Obtain an IP address automatically'.");
            return spec;
        }

        public static DialogSpec AmbiguousAdapters(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            var spec = new DialogSpec
            {
                Title = "Ethernet adapter not configured",
                Heading = "Several **Ethernet** adapters could be connected to the gateway:",
                Status = Status(usb, eth),
                HelpPage = UserManual.ManualIpPage
            };
            spec.Lines.AddRange(eth.Adapters.Select(n => "• " + GatewayNetwork.Describe(n)));
            spec.Lines.Add("");
            spec.Lines.Add(WhatToDo);
            spec.Lines.Add("• Unplug the adapters not used for the gateway and click **Connect** again, or");
            spec.Lines.Add($"• Set {IpSetting} manually on the adapter connected to the gateway.");
            return spec;
        }

        public static DialogSpec EthernetInitFailed()
        {
            return new DialogSpec
            {
                Title = "Ethernet initialization failed",
                Heading = "The **Ethernet** connection to the gateway could not be initialized.",
                HelpPage = UserManual.ManualIpPage,
                Lines =
                {
                    WhatToDo,
                    $"• Check that the adapter connected to the gateway has {IpSetting}."
                }
            };
        }

        public static DialogSpec ConfigurationNotLoaded()
        {
            return new DialogSpec
            {
                Kind = DialogKind.Error,
                Title = "Configuration not loaded",
                Heading = "The MolecuLib configuration files were not found.",
                Lines =
                {
                    "• Expected: **DataFiles\\*_COMMANDS.txt** and **cfg\\*.txt**",
                    $"• Working directory: {Environment.CurrentDirectory}"
                }
            };
        }

        // ---------------------------------------------------------------- Initialize

        /// <summary>Buttons: "Initialize anyway", "Cancel".</summary>
        public static DialogSpec InitializeWithoutEthernet(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            bool linkMissing = eth.LinkMissing;
            return new DialogSpec
            {
                Kind = DialogKind.Question,
                Title = "Ethernet not detected",
                Heading = linkMissing
                    ? "The gateway is on, but the **Ethernet** connection is not detected."
                    : "The **Ethernet** adapter is not configured for the gateway.",
                Status = Status(usb, eth),
                Lines =
                {
                    WhatToDo,
                    linkMissing
                        ? "• Check the **Ethernet** cable between the gateway port 'Data Out' and the PC."
                        : "• Click **Disconnect** and **Connect** to configure it.",
                    "",
                    "Initialization works over **USB**, but data cannot be downloaded without **Ethernet**."
                },
                Buttons = new[] { "Initialize anyway", "Cancel" }
            };
        }

        public static DialogSpec NotConnected()
        {
            return new DialogSpec
            {
                Title = "Not connected",
                Heading = "The gateway is not connected.",
                Lines = { "• Click **Connect** first." }
            };
        }

        public static DialogSpec GatewayNotResponding(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            bool gatewayOn = usb.State == UsbState.Found;
            return new DialogSpec
            {
                Title = "Gateway not responding",
                Heading = gatewayOn ? "The gateway is on, but it does not respond." : "The gateway does not respond.",
                Status = Status(usb, eth),
                HelpPage = UserManual.SetupPage,
                Lines = gatewayOn
                    ? new List<string>
                    {
                        WhatToDo,
                        "• If you just switched it on, wait a few seconds and click **Initialize** again.",
                        "• Otherwise switch the gateway off and on, then click **Disconnect** and **Connect**."
                    }
                    : new List<string>
                    {
                        WhatToDo,
                        "• Check that the gateway is switched on."
                    }
            };
        }

        public static DialogSpec InitializeFailed()
        {
            return new DialogSpec
            {
                Title = "Initialization failed",
                Heading = "The gateway responded, but initialization failed.",
                Lines =
                {
                    WhatToDo,
                    "• Check the rack configuration in **cfg\\RackIds.txt**.",
                    "• See the log for details."
                }
            };
        }
    }
}
