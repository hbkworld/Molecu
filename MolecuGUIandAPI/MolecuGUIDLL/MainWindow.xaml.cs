using CommonServiceLocator;
using MolecuAPINetStd;
using MolekuGUIDLL.Controls;
using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Timers;
using System.Windows;
using static MolekuGUIDLL.Controls.DllTestControl;
using static MolekuGUIDLL.ViewModel.Sandbox;

namespace MolekuGUIDLL
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        static int idx;
        private static readonly object logFileLock = new object();
        public bool ShowCommunication = true;
        Sandbox sandboxInstance;
        

        List<IStateUINotification> StateNotificationObj = new List<IStateUINotification>();
        public MainWindow()
        {
            //MkDllWrapper.SetStdHandle(-10, IntPtr.Zero); // stdin
            //MkDllWrapper.SetStdHandle(-11, IntPtr.Zero); // stdou
            //MkDllWrapper.SetStdHandle(-12, IntPtr.Zero); // stderr
            //MkDllWrapper.AllocConsole(); //https://learn.microsoft.com/en-us/windows/console/allocconsole
            
            InitializeComponent();
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();

            System.Timers.Timer aTimer = new System.Timers.Timer();
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);
            aTimer.Interval = 200;
            aTimer.Enabled = true;
          
            /// To Do: Add list max size. Delete initial messages
            ///
            LogMessageUI("Application initialized");
            LogMessageUI("Molecu Graphical User Interface - Support: molecu.support@hbkworld.com");
            DllTestControl.LogMessageFunc += new EventHandler<LogEventArgs>(updateUILog);
            Hardware_Setup.LogMessageFunc += new EventHandler<LogEventArgs>(updateUILog);
            if (Application.Current != null)
                Application.Current.Dispatcher.BeginInvoke((Action)delegate
                {
                    EnableUIElements();
                });
            ConnectStatus = MainVM.MCDC.CommunicationStatus.UDPStat;

            this.Subscribe(ControlRecord);
            this.Subscribe(ControlHWSetup);
            this.Subscribe(ControlMeasurementSetup);
            this.Subscribe(ControlMonitor);

            // Disable loc console
            EnableDisableLogConsole();

            TabRecord.IsEnabled = true;
            TabSandbox.Visibility = Visibility.Hidden;
            TabDebug.Visibility = Visibility.Hidden;
        }

        private void Subscribe(IStateUINotification SUN)
        {
            StateNotificationObj.Add(SUN);
        }

        void updateUILog(object sender, LogEventArgs e)
        {
            LogMessageUI(e.Message);
        }

        void LogMessageUI(string message)
        {
            DateTime dt = DateTime.Now;
            string logEntry = $"{idx} {dt} {message}";

            // Save to UI
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            if (Application.Current != null)
            {
                Application.Current.Dispatcher.BeginInvoke((Action)delegate
                {
                    MainVM.LogMessageList.Add(logEntry);
                    LVLogView.SelectedIndex = LVLogView.Items.Count - 1;
                    LVLogView.ScrollIntoView(LVLogView.Items[LVLogView.Items.Count - 1]);
                });
            }

            // Save to file
            string logFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");
            lock (logFileLock)
            {
                try
                {
                    System.IO.File.AppendAllText(logFilePath, logEntry + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    // Handle file write errors (optional)
                    Debug.WriteLine("Error writing to log file: " + ex.Message);
                }
            }

            idx++;
        }

        // Timere event. Reading all Molecu async statates
        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
           
            MainVM.MolecuStatus = MainVM.MCDC.AppState;
            MainVM.CommUdpStatus = MainVM.MCDC.CommunicationStatus.UDPStat;
            MainVM.CommUsartStatus = MainVM.MCDC.CommunicationStatus.USARStat;
            MainVM.MolecuErrorMessage = MainVM.MCDC.ErrString;
            MainVM.RecordingElapsed = MainVM.MCDC.RecordingElapsed;

//          foreach (MolecuSensor ms in MainVM.MCDC.Sensors)
            foreach (SensorHW sw in MainVM.SensorHWList)
            {
                sw.Status = (int) MainVM.MCDC.Sensors[sw.Id].Status;              
                sw.BatteryLevel = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.BatteryLevel;
                sw.MemoryRemaining = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.MemoryRemaining;
                sw.BatteryVoltage = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.BatteryVoltage;
                sw.Temperature = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.Temperature;

                sw.FlashSize = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.FlashSize;
                sw.SX = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.SX;
                sw.SY = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.SY;
                sw.SZ = MainVM.MCDC.Sensors[sw.Id].housekeepingMemory.SZ;

            }

            //int st = MainVM.MCDC.Sensors[0].Frequency;
            //int testNumber = MainVM.MCDC.Sensors[0].measurementTestData.TestNumber;
            //int testType = MainVM.MCDC.Sensors[0].measurementTestData.TestType;

            // Notify interface elements update 
            UpdateUI();
        }

        Status DisplayStatus;
        CommStatusValues ConnectStatus;
        private void UpdateUI()
        {
            if (Application.Current!=null)
                Application.Current.Dispatcher.BeginInvoke((Action)delegate
                {
                    MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
                    //TabRecord.IsEnabled = true;
                    //TabRecord.Visibility = Visibility.Visible;



                    if (MyClass.MyStaticBool)
                    {
                        InitDeveloper();
                    }
                    //if (true)
                    //{
                    //    InitDeveloper();
                    //}

                    if (DisplayStatus != MainVM.MCDC.AppState){
                        // MainView UI update
                        EnableUIElements();

                        TriggerControlsMasterStateChanged();

                        DisplayStatus = MainVM.MCDC.AppState;                        
                    }

                    if (ConnectStatus != MainVM.MCDC.CommunicationStatus.UDPStat)
                    {
                        TriggerControlsMasterStateChanged();
                        ConnectStatus = MainVM.MCDC.CommunicationStatus.UDPStat;
                    }
                });
        }

        private void TriggerControlsMasterStateChanged()
        {
            // Controls UI Update
            foreach (IStateUINotification SUN in StateNotificationObj)
                SUN.MasterStateChanged();
        }

        private void EnableUIElements()
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            
            

            
            
            // Global sections UI activation            
            switch (MainVM.MCDC.AppState)
            {
                case Status.ST_RealTime:
                    TabHWSetup.IsEnabled = false;
                    TabMeasure.IsEnabled = false;
                    TabRecord.IsEnabled = false;
                    TabMonitor.IsEnabled = true;
                    break;
                case Status.ST_Active:
                    for (int i = 0; i < MainVM.MCDC.Sensors.Count; i++)
                    {
                        //int a = MainVM.MCDC.Sensors[i].RecordingsCount; // just to readback
                        if (MainVM.MCDC.Sensors[i].Status == SensorStatus.ST_None)
                        {
                            TabHWSetup.IsEnabled = true;
                            TabMeasure.IsEnabled = true;
                            TabRecord.IsEnabled = false;
                            TabMonitor.IsEnabled = false;
                            
                        }
                        else
                        {
                            TabHWSetup.IsEnabled = true;
                            TabMeasure.IsEnabled = true;
                            TabRecord.IsEnabled = true;
                            TabMonitor.IsEnabled = true;
                            TabDownload.IsEnabled = true;
                            TabMaint.IsEnabled = true;
                            break;
                        }
                    }

                    //TabHWSetup.IsEnabled = true;
                    //TabMeasure.IsEnabled = true;
                    //TabRecord.IsEnabled = true;
                    //TabMonitor.IsEnabled = true;
                    //TabDownload.IsEnabled = true;
                    //TabMaint.IsEnabled = true;
                    break;
                case Status.ST_Armed:
                    TabHWSetup.IsEnabled = false;
                    TabMeasure.IsEnabled = false;
                    TabRecord.IsEnabled = true;
                    TabMonitor.IsEnabled = false;
                    TabDownload.IsEnabled = false;
                    TabMaint.IsEnabled = false;
                    break;
                case Status.ST_Busy:
                    break;
                case Status.ST_Downloading:
                    TabHWSetup.IsEnabled = false;
                    TabMeasure.IsEnabled = false;
                    TabRecord.IsEnabled = false;
                    TabMonitor.IsEnabled = false;
                    break;
                case Status.ST_Running:
                    break;
                case Status.ST_None:
                case Status.ST_Error:
                    TabHWSetup.IsEnabled = true;
                    TabMeasure.IsEnabled = false;
                    TabRecord.IsEnabled = false;
                    TabMonitor.IsEnabled = false;
                    break;
                case Status.ST_Setting:
                    TabHWSetup.IsEnabled = true;
                    TabMeasure.IsEnabled = true;
                    TabRecord.IsEnabled = true;
                    TabMonitor.IsEnabled = true;
                    break;
            }
   
        }

        private void ButShowHideCommunication_Click(object sender, RoutedEventArgs e)
        {
            EnableDisableLogConsole();

        }

        private void EnableDisableLogConsole()
        {
            ShowCommunication = !ShowCommunication;

            if (ShowCommunication)
            {
                MainGrid.RowDefinitions[0].Height = new GridLength(539, GridUnitType.Star);
                MainGrid.RowDefinitions[1].Height = GridLength.Auto;
                MainGrid.RowDefinitions[2].Height = new GridLength(141, GridUnitType.Star);
                CommWindowSplitter.Visibility = Visibility.Visible;
            }
            else
            {
                MainGrid.RowDefinitions[0].Height = new GridLength(680, GridUnitType.Star);
                MainGrid.RowDefinitions[1].Height = new GridLength(0, GridUnitType.Star);
                MainGrid.RowDefinitions[2].Height = new GridLength(0, GridUnitType.Star);
                CommWindowSplitter.Visibility = Visibility.Collapsed;
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MainVM.MCDC.SaveChannelData();
            
            if (MessageBox.Show("Are you sure you want to close the application?",
                "Confirmation", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                var windows = Application.Current.Windows;
                foreach (var window in windows)
                {
                    if (window!=this) ((Window)window).Close();

                }

            }
            else
            {
                e.Cancel = true;
            }
        }

        private void butTestPlot_Click(object sender, RoutedEventArgs e)
        {
            Window testP = new TestPlot();

            testP.Show();
        }
        public void InitDeveloper()
        {
            TabSandbox.Visibility = Visibility.Visible;
            TabSandbox.IsEnabled = true;
            TabDebug.Visibility = Visibility.Visible;

            TabHWSetup.IsEnabled = true;
            TabMeasure.IsEnabled = true;
            TabRecord.IsEnabled = true;
            TabMonitor.IsEnabled = true;
        }
        private void MaintC_Loaded(object sender, RoutedEventArgs e)
        {
            
        }

        private void sandTC_Loaded(object sender, RoutedEventArgs e)
        {

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                //string htmlPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,  @"UserGuide\User Guide page\site\molecu\dev\index.html");
                string htmlPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"User Guide\Resources\Help\site\index.html");

                Process.Start(new ProcessStartInfo
                {
                    FileName = htmlPath,
                    UseShellExecute = true // Required for .NET Core / .NET 5+
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("An error occurred while opening the documentation: " + ex.Message);
            }



            MainViewModel mainVM = ServiceLocator.Current.GetInstance<MainViewModel>();

            string aboutInfo = "Molecu Dashboard Demo\n" +
                               $"Version: {mainVM.AppVersion}\n" +
                               "Company: Hottinger Brüel & Kjær\n" +
                               "Support: molecu.support@hbkworld.com";
            MessageBox.Show(aboutInfo, "About", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Image_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://www.hbkworld.com/en",
                UseShellExecute = true // Required for .NET Core / .NET 5+
            });
        }
    }
}
