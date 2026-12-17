using CommonServiceLocator;
using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;


namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for DllTestControl.xaml
    /// </summary>
    public partial class DllTestControl : UserControl
    {

        public DllTestControl()
        {
            InitializeComponent();
        }

        private void ButTestDllCall_Click(object sender, RoutedEventArgs e)
        {
            // dll call test
            short p = 101;            
            int a = MkDllWrapper.Test_identity(p);
            lblIdentityResult.Content = a;
        }

        private void ButTestApiCall_Click(object sender, RoutedEventArgs e)
        {
            // .net std class call
            short p = 101;
            MolekuDllCallTest mkdc = new MolekuDllCallTest();
            lblIdentityResult2.Content = mkdc.test(p);
        }

        private void ButTestDllSerialport_Click(object sender, RoutedEventArgs e)
        {
            // dll call test
            short p = 101;
            int a = MkDllWrapper.Test_serialport(p);
            lblIdentityResult.Content = a;
        }

        private void ButDllInitDevice_Click(object sender, RoutedEventArgs e)
        {
            short p = 101;
            int a = MkDllWrapper.ReadConfiguration();
            a = MkDllWrapper.InitDeviceComm(p);
            lblIdentityResult.Content = a;
        }

        private void ButDllCloseDevice_Click(object sender, RoutedEventArgs e)
        {
            short p = 101;
            int a = MkDllWrapper.CloseDeviceComm(p);
            lblIdentityResult.Content = a;
        }

        private void ButDllStats_Click(object sender, RoutedEventArgs e)
        {
            short p = 0x0101;
            int sid = 0;
            bool sidok = Int32.TryParse(TBSensorId.Text, NumberStyles.HexNumber, null, out sid);

            if (!sidok)
            {
                lblIdentityResult.Content = "Error SensorID";
                return;
            }

            //int rep_id = MainVM.MCDC.Sensors.GetBySensorId(sid).SensorID;
            //int rep_fx = MainVM.MCDC.Sensors.GetBySensorId(sid).Frequency;


            MkDllWrapper.datatest dt = new MkDllWrapper.datatest();
            int a = MkDllWrapper.TestStats(sid, ref dt);
            lblIdentityResult.Content = a.ToString() + " sid " + dt.sensorid.ToString("X4") + " downloaded " + dt.seg_total_dwld.ToString() + " len " + dt.len + " seg ok  " + dt.seg_ok + " " + dt.ToString();
        }

        /*
         * Obsolete: Only state managed version allowed
         */

        private void ButDllDownload_Click(object sender, RoutedEventArgs e)
        {

            /*
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            bool ret = MainVM.MCDC.Download(MainVM.MCDC.MeasurementList.Values.Last());

            if (!ret) { 
                int a = MainVM.MCDC.ErrCode;
                String errmessage = MainVM.MCDC.ErrString;
            }
            */

        }

        private void ButDllArm_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.Arm();
        }

        private void ButDllInitRack_Click(object sender, RoutedEventArgs e)
        {
            lblIdentityResult.Content = "Initializing racks...";

            AsyncOperationResetRack();
            lblIdentityResult.Content = "Initializing racks started...";
        }

        private int LongRunningOperation(int p)
        {
            int a = MkDllWrapper.ResetRack(p);
            return a;
        }

        public async void AsyncOperationResetRack()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperation(p));
            lblIdentityResult.Content = "Result:" + t;
        }


        private void ButDllWakeUp_Click(object sender, RoutedEventArgs e)
        {

            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.WakeUp();
        }

        private void ButDllInitSensors_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.InitSensors();
        }

        private void ButDllTestConfiguration_Click(object sender, RoutedEventArgs e)
        {
            short p = 0x0101;
            MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
            int a = MkDllWrapper.TestConfiguration(p, ref ti);

            string testName = Marshal.PtrToStringAnsi(ti.testName);            
            string activeSet = Marshal.PtrToStringAnsi(ti.activeWVSSetName);

            lblIdentityResult.Content = a.ToString() + " Name " + testName + "ActiveSet :" + activeSet + " ActiveWWS Set Id " + ti.activeWVSSet.ToString();

        }

        static object x = null;
        private void ButDllInstallCallbacks_Click(object sender, RoutedEventArgs e)
        {
            String input = "Ptrstr";
            IntPtr ptrstr = new IntPtr(10);

            x = new MkDllWrapper.callback_func(local_log);
            MkDllWrapper.InstallCallbacks(21, (MkDllWrapper.callback_func)x);

        }

        // just to link to the main view model
        public void local_log(string str)
        {

            LogEventArgs ea = new LogEventArgs();
            ea.Message = str;
            ea.logCode = 1;

            LogMainEvent(ea);

            //Console.WriteLine("RCV : " + str.ToString());
        }

        public class LogEventArgs : EventArgs{
            public String Message;
            public int logCode;
        }

        public static event EventHandler<LogEventArgs> LogMessageFunc;
        private void LogMainEvent(LogEventArgs e)
        {
            if (LogMessageFunc != null)
            {
                //LogMessageFunc?.Invoke(this, e);
                LogMessageFunc?.BeginInvoke(this,e,null,null);
            }
        }

        private void ButDllSensorData_Click(object sender, RoutedEventArgs e)
        {
            MkDllWrapper.deviceS ds = new MkDllWrapper.deviceS();
                       
            int sid = 0;
            bool sidok = Int32.TryParse(TBSensorId.Text, NumberStyles.HexNumber, null, out sid);

            if (sidok)
            {
                int a = MkDllWrapper.SensorStats(sid, ref ds);
                lblIdentityResult.Content = String.Format("{0,5:X4} active {1} appstate:{2} fq:{3:X4} lid:{4:X4} smode:{5} rid:{6} sensitivity:{7:X}"
                    , sid, ds.sensor_active, ds.sensor_app_state, ds.sensor_fq, ds.sensor_led_ids, ds.sensor_mode, ds.sensor_rid, ds.sensor_sensitivity);
            }
            else
            {
                lblIdentityResult.Content = "Error SensorID";
            }

        }
               
        private void ButDllGetSensorsCount_Click(object sender, RoutedEventArgs e)
        {
            int sc = MkDllWrapper.DevSensorCount();
            int rc = MkDllWrapper.DevRackCount();

            int sid = 0;
            bool sidok = Int32.TryParse(TBSensorId.Text, NumberStyles.HexNumber, null, out sid);

            if (!sidok) { 
                lblIdentityResult.Content = "Error SensorID";
            }


            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MkDllWrapper.deviceS ds = new MkDllWrapper.deviceS();
            
            //int rep_id = MainVM.MCDC.Sensors[0].SensorID;
            //int rep_fx = MainVM.MCDC.Sensors[0].Frequency;
            int rep_id = MainVM.MCDC.Sensors.GetBySensorId(sid).SensorID;
            int rep_fx = MainVM.MCDC.Sensors.GetBySensorId(sid).Frequency;

            // cycel for record

            lblIdentityResult.Content = String.Format("SC : {0} , RC {1} TDLL{2:X4} ,{3:X4}", sc, rc, rep_id, rep_fx);
          
        }

        private void butDllInitRackAsyncStates_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.ResetRackEx(InitMasterMode.IMMPostPing);
        }

        private void readMolecuStatus_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            Status st = MainVM.MCDC.AppState;
            lblIdentityResult.Content = st;
        }

        private void ButDllPing_Click(object sender, RoutedEventArgs e)
        {
            short p = 0x0101;
            int a = -8;

            Task t = Task.Run(() => {
                Console.WriteLine("Ping thread run");
                a = MkDllWrapper.Ping(p);
            });

            TimeSpan ts = TimeSpan.FromMilliseconds(150);
            if (!t.Wait(ts))
                Console.WriteLine("The timeout interval elapsed.");

            lblPingResult.Content = a;
        }

        private void butDllPingAll_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.PingAll();
        }

        private void butDllPingAllOld_Click(object sender, RoutedEventArgs e)
        {
            short p = 0x0101;
            int a = -8;

            Task t = Task.Run(() => {
                Console.WriteLine("Ping thread run");
                a = MkDllWrapper.PingAll(p);
            });

            TimeSpan ts = TimeSpan.FromMilliseconds(150);
            if (!t.Wait(ts))
                Console.WriteLine("The timeout interval elapsed.");

            lblPingResult.Content = a;
        }

        private void butDllMeasure_Click(object sender, RoutedEventArgs e)
        {
            //MkDllWrapper.Measure(0);
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.Measure();
        }

        private void butDllWakeUpLongOp_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.ActivateSensors();
        }

        private void butDllMeasureLongOp_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.StartMeasurement();
        }

        private void butAPIGetMemory_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.GetMemory();
        }

        private void butAPIGetMemory_Copy_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.GetHouseKeepingInfo();
        }

        private void butAPIPersistChannelInfo_Click(object sender, RoutedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.SaveChannelData();
        }
    }
}
