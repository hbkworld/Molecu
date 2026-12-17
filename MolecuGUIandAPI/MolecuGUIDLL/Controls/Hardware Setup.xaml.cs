using CommonServiceLocator;
using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
using MolekuGUIDLL.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO.Ports;
using System.Windows.Threading;
using static MolekuGUIDLL.Controls.DllTestControl;

namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for Hardware_Setup.xaml
    /// </summary>
    public partial class Hardware_Setup : UserControl, IStateUINotification
    {
        private int selectedComPort = -1; // -1 means Auto

        public Hardware_Setup()
        {



            InitializeComponent();

            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();

            bool designMode = (LicenseManager.UsageMode == LicenseUsageMode.Designtime);
            if (designMode) return;

            x = new MkDllWrapper.callback_func(local_log);
            MkDllWrapper.InstallCallbacks(21, (MkDllWrapper.callback_func)x);

            PopulateComPortComboBox();
            EnableUIElements();

            System.Threading.Thread.Sleep(1000);

        }

        private void BtnNewSensorWizzard_Click(object sender, RoutedEventArgs e)
        {
            WizardSetup window = new WizardSetup();
            window.Show();

            SetupWizControlStep1.IsOpen = true;
        }

        private void PopulateComPortComboBox()
        {
            cmbComPort.Items.Clear();

            // Add "Auto" option
            ComboBoxItem autoItem = new ComboBoxItem();
            autoItem.Content = "Auto";
            autoItem.Tag = -1;
            cmbComPort.Items.Add(autoItem);

            // Add available COM ports
            string[] ports = SerialPort.GetPortNames();
            foreach (string port in ports)
            {
                ComboBoxItem item = new ComboBoxItem();
                item.Content = port;
                item.Tag = int.Parse(port.Replace("COM", ""));
                cmbComPort.Items.Add(item);
            }

            // Set default selection to "Auto"
            cmbComPort.SelectedIndex = 0;
            selectedComPort = -1;
        }

        private void CmbComPort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbComPort.SelectedItem is ComboBoxItem selectedItem)
            {
                selectedComPort = (int)selectedItem.Tag;
            }
        }


        private void ButNext_Click(object sender, RoutedEventArgs e)
        {
            SetupWizControlStep1.IsOpen = false;
            SetupWizControlStep2.IsOpen = true;
        }

        static object x = null;
        private bool connectInProgress = false;
        private bool initializePending = false;
        private DispatcherTimer initializeWatch;

        // Set from the native log callback (may run on a native/worker thread)
        private volatile bool networkFailureReported = false;
        private volatile bool comPortErrorReported = false;
        private volatile bool serialIoErrorReported = false;
        private volatile bool gatewayResponded = false;

        private async void butConnnect_Click(object sender, RoutedEventArgs e)
        {
            // Clicks queued while a previous connect was running must not start a second InitDeviceComm
            // (the COM port is already open -> "Comport Error" -> -1).
            if (connectInProgress) return;
            connectInProgress = true;
            butConnnect.IsEnabled = false;
            try
            {
                await ConnectAsync();
            }
            finally
            {
                connectInProgress = false;
                butConnnect.IsEnabled = true;
            }
        }

        private class Diagnosis
        {
            public UsbDiagnosis Usb;
            public EthernetDiagnosis Eth;
        }

        /// <summary>Runs work in the background with the wait cursor, keeping the UI responsive.</summary>
        private static async Task<T> RunBusy<T>(Func<T> work)
        {
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                return await Task.Run(work);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        private static Task<Diagnosis> DiagnoseAsync()
        {
            return RunBusy(() => new Diagnosis { Usb = FtdiDeviceDetector.Diagnose(), Eth = GatewayNetwork.Diagnose() });
        }

        /// <summary>
        /// The gateway USB port only exists while the gateway is switched on, and with direct cables the Ethernet
        /// link is only up while it is on too. USB missing: Ethernet link up means a USB cable problem, otherwise the gateway is off.
        /// </summary>
        private static void ShowUsbMissing(UsbDiagnosis usb, EthernetDiagnosis eth, bool connected)
        {
            GatewayDialog.Show(eth.HasGatewayLink
                ? GatewayMessages.UsbNotDetected(usb, eth, connected)
                : GatewayMessages.GatewayOff(usb, eth, connected));
        }

        private async Task ConnectAsync()
        {
            x = new MkDllWrapper.callback_func(local_log);
            MkDllWrapper.InstallCallbacks(21, (MkDllWrapper.callback_func)x);

            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            if (!MainVM.MCDC.ConfigurationLoaded)
            {
                GatewayDialog.Show(GatewayMessages.ConfigurationNotLoaded());
                return;
            }

            if (MainVM.MCDC.CommunicationStatus.USARStat == CommStatusValues.COMM_Connected)
            {
                EnableUIElements();
                return;
            }

            var d = await DiagnoseAsync();
            var usb = d.Usb;
            var eth = d.Eth;

            bool selectedPortMissing = selectedComPort != -1 && !SerialPort.GetPortNames().Contains($"COM{selectedComPort}");
            if (usb.State == UsbState.NotFound && (selectedComPort == -1 || selectedPortMissing))
            {
                ShowUsbMissing(usb, eth, connected: false);
                return;
            }

            int comPort = ResolveComPort(usb, eth, selectedPortMissing);
            if (comPort < 0) return;

            if (!await EnsureEthernetReadyAsync(usb, eth)) return;

            // InitDeviceComm returns -1 for both network and serial failures; the cause is only
            // reported through the log callback (synchronously, during the call).
            networkFailureReported = false;
            comPortErrorReported = false;
            int initResult = MainVM.MCDC.InitDevice(comPort);

            if (initResult < 0)
            {
                if (comPortErrorReported)
                    GatewayDialog.Show(GatewayMessages.PortInUse(comPort));
                else if (networkFailureReported)
                    GatewayDialog.Show(GatewayMessages.EthernetInitFailed());
                else
                    GatewayDialog.Show(GatewayMessages.ConnectFailed(comPort));
                return;
            }

            EnableUIElements();
        }

        /// <summary>Returns the COM port to use, or -1 after showing the reason why there is none.</summary>
        private int ResolveComPort(UsbDiagnosis usb, EthernetDiagnosis eth, bool selectedPortMissing)
        {
            if (usb.State == UsbState.DriverProblem)
            {
                GatewayDialog.Show(GatewayMessages.UsbDriverProblem(usb, eth));
                return -1;
            }

            if (selectedComPort == -1) return usb.ComPort;

            if (selectedPortMissing)
            {
                GatewayDialog.Show(GatewayMessages.PortNotFound(selectedComPort, usb));
                PopulateComPortComboBox();
                return -1;
            }

            if (usb.State == UsbState.Found && usb.ComPort != selectedComPort)
            {
                string answer = GatewayDialog.Show(GatewayMessages.DifferentPort(selectedComPort, usb.ComPort));
                if (answer == $"Use COM{usb.ComPort}") return usb.ComPort;
                if (answer != $"Use COM{selectedComPort}") return -1;
            }

            return selectedComPort;
        }

        private async Task<bool> EnsureEthernetReadyAsync(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            switch (eth.State)
            {
                case EthernetState.Ready:
                    // Address may still be in duplicate address detection right after the link came up
                    var dad = await RunBusy(() => GatewayNetwork.WaitForAddressReady(eth.Adapter.Id, TimeSpan.FromSeconds(5)));
                    if (dad == System.Net.NetworkInformation.DuplicateAddressDetectionState.Duplicate)
                    {
                        GatewayDialog.Show(GatewayMessages.AddressConflict(eth.Adapter, usb, eth));
                        return false;
                    }
                    return true;

                case EthernetState.NotConfigured:
                    return await ConfigureAdapterAsync(usb, eth);

                case EthernetState.AddressConflict:
                    GatewayDialog.Show(GatewayMessages.AddressConflict(eth.Adapter, usb, eth));
                    return false;

                case EthernetState.MultipleConfigured:
                    GatewayDialog.Show(GatewayMessages.MultipleAdaptersConfigured(usb, eth));
                    return false;

                case EthernetState.NotConfiguredAmbiguous:
                    GatewayDialog.Show(GatewayMessages.AmbiguousAdapters(usb, eth));
                    return false;

                case EthernetState.NoAdapter:
                    GatewayDialog.Show(GatewayMessages.NoEthernetAdapter(usb, eth));
                    return false;

                default:
                    GatewayDialog.Show(GatewayMessages.EthernetNotDetected(usb, eth));
                    return false;
            }
        }

        private async Task<bool> ConfigureAdapterAsync(UsbDiagnosis usb, EthernetDiagnosis eth)
        {
            var nic = eth.Adapter;
            if (GatewayDialog.Show(GatewayMessages.ConfigureAdapter(nic, usb, eth)) != "Configure")
                return false;

            // Waits for netsh and for the address to become usable
            var result = await RunBusy(() => GatewayNetwork.ConfigureAdapter(nic, eth.OtherConfigured));

            switch (result)
            {
                case ConfigureResult.Success:
                    return true;

                case ConfigureResult.Cancelled:
                    GatewayDialog.Show(GatewayMessages.AdminPermissionDenied());
                    return false;

                case ConfigureResult.AddressConflict:
                    GatewayDialog.Show(GatewayMessages.AddressConflict(nic, usb, GatewayNetwork.Diagnose()));
                    return false;

                case ConfigureResult.NotReady:
                    GatewayDialog.Show(GatewayMessages.IpNotActiveYet());
                    return false;

                default:
                    // netsh may report an error although the address was applied
                    if (GatewayNetwork.Diagnose().State == EthernetState.Ready) return true;
                    GatewayDialog.Show(GatewayMessages.ConfigureFailed(nic));
                    return false;
            }
        }

        // just to link to the main view model
        public void local_log(string str)
        {

            LogEventArgs ea = new LogEventArgs();
            ea.Message = str;
            ea.logCode = 1;

            LogMainEvent(ea);

            if (str != null)
            {
                if (str.Contains("NETWORK Initialiaztion failed")) networkFailureReported = true;
                if (str.Contains("Comport Error") || str.Contains("configuration port has problem") || str.Contains("Setting Time outs"))
                    comPortErrorReported = true;
                if (str.Contains("serial communication has problem")) serialIoErrorReported = true;
                if (str.Contains("Command validated")) gatewayResponded = true;
            }

            //Console.WriteLine("RCV : " + str.ToString());
        }

        public static event EventHandler<LogEventArgs> LogMessageFunc;
        private void LogMainEvent(LogEventArgs e)
        {
            if (LogMessageFunc != null)
                LogMessageFunc?.BeginInvoke(this, e, null, null);
        }


        private void butDisconnect_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.CloseDevice();
        }

        private async void butInitRack_Click(object sender, RoutedEventArgs e)
        {
            if (initializePending) return;
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();

            var d = await DiagnoseAsync();

            if (d.Usb.State != UsbState.Found && selectedComPort == -1)
            {
                ShowUsbMissing(d.Usb, d.Eth, connected: true);
                return;
            }

            if (d.Eth.State != EthernetState.Ready &&
                GatewayDialog.Show(GatewayMessages.InitializeWithoutEthernet(d.Usb, d.Eth)) != "Initialize anyway")
                return;

            gatewayResponded = false;
            serialIoErrorReported = false;

            if (!MainVM.MCDC.ResetRackEx(InitMasterMode.IMMNoPostPing))
            {
                GatewayDialog.Show(GatewayMessages.NotConnected());
                EnableUIElements();
                return;
            }

            // ResetRackEx sets ST_Busy synchronously and runs the initialization in the background
            initializePending = true;
            var started = DateTime.Now;
            initializeWatch = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            initializeWatch.Tick += (s, args) =>
            {
                Status state = MainVM.MCDC.AppState;
                if (state == Status.ST_Busy && DateTime.Now - started < TimeSpan.FromMinutes(3)) return;

                initializeWatch.Stop();
                initializePending = false;
                if (state != Status.ST_Active) OnInitializeFailed();
            };
            initializeWatch.Start();
        }

        private async void OnInitializeFailed()
        {
            var d = await DiagnoseAsync();

            if (selectedComPort == -1 && d.Usb.State != UsbState.Found)
                ShowUsbMissing(d.Usb, d.Eth, connected: true);
            else if (serialIoErrorReported || !gatewayResponded)
                GatewayDialog.Show(GatewayMessages.GatewayNotResponding(d.Usb, d.Eth));
            else
                GatewayDialog.Show(GatewayMessages.InitializeFailed());
        }

        private void EnableUIElements()
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            if (MainVM.MCDC.CommunicationStatus.USARStat == CommStatusValues.COMM_Connected)
            {
                butDisconnect.Visibility = Visibility.Visible;
                butConnnect.Visibility = Visibility.Collapsed;
                cmbComPort.Visibility = Visibility.Collapsed;
                butInitRack.IsEnabled = true;
                cmbComPort.IsEnabled = false;
            } else { 
                butConnnect.Visibility = Visibility.Visible;
                butDisconnect.Visibility = Visibility.Collapsed;
                cmbComPort.Visibility = Visibility.Visible;
                butInitRack.IsEnabled = false;
                cmbComPort.IsEnabled = true;
            }

            switch (MainVM.MCDC.AppState)
            {
                case Status.ST_Setting:
                case Status.ST_Active:

                    break;
                case Status.ST_Armed:
                case Status.ST_Busy:
                case Status.ST_Downloading:
                case Status.ST_Running:
                case Status.ST_None:
                case Status.ST_Error:

                    break;
            }
        }
        public void MasterStateChanged()
        {
            EnableUIElements();
        }

        private void cmbComPort_DropDownOpened(object sender, EventArgs e)
        {
            PopulateComPortComboBox();
        }
    }
}
