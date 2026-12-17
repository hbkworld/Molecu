using CommonServiceLocator;
using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using static MolekuGUIDLL.ViewModel.Sandbox;


namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for Record.xaml
    /// </summary>
    public partial class Record : UserControl, IStateUINotification
    {
        MainViewModel MainVM = null;
        Molecu MolecuInst = null;
        public Record()
        {
            InitializeComponent();
            MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MolecuInst = MainVM.MCDC;
        }

        private void FilterEnabledItems(object sender, FilterEventArgs e)
        {
            if (e.Item is SensorHW sensor)
            {
                e.Accepted = sensor.IsEnabled;
            }
        }

        public void RefreshFilter()
        {
            CollectionViewSource viewSource = (CollectionViewSource) this.FindResource("SensorHWCollectionView");
            if ((viewSource!=null) && (viewSource.View != null))
                viewSource.View.Refresh();
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            //_ = Dispatcher.InvokeAsync(async () => {
            //var x = await Task.Run(() => RefresAllTest()); ;
            //});

            await Task.Run(() => { RefreshAllTest(); });
        }

        async void RefreshAllTest()
        {
            foreach (MolecuSensor sensor in MolecuInst.Sensors)
            {                
                //sensor.GetTestCount();
            }

            //MolecuInst.GetTestCountAll();

            // this is running again in the main thread - blocks but just a little
            _ = Dispatcher.InvokeAsync(async () => {
                    RefreshFilter();      
            });

            //RefreshFilter();
            //return System.Threading.Tasks.Task.CompletedTask;
        }

        private void butConfigSensors_Click(object sender, RoutedEventArgs e)
        {
            // always force record mode
            MolecuInst.TestConfiguration.TestType = TestMode.TT_RECORD;
            MolecuInst.InitSensors();
        }

        private void butWakeConfig_Click(object sender, RoutedEventArgs e)
        {
            // always force record mode
            MolecuInst.TestConfiguration.TestType = TestMode.TT_RECORD;
            MolecuInst.ActivateSensors();
        }

        private void butStart_Click(object sender, RoutedEventArgs e)
        {
            if (MolecuInst.TestConfiguration.TestName == "fordevelopersonly")
            {
                MessageBox.Show($"You have entered developer mode: Enabling sandbox tap");
                MyClass.MyStaticBool = true;
            }
            else
            {
                //MessageBox.Show($"It does not work: {MolecuInst.TestConfiguration.TestName}");
                MolecuInst.StartMeasurement();
            }
        }





        private void butArm_Click(object sender, RoutedEventArgs e)
        {
            if(MolecuInst.AppState == Status.ST_Setting)
            {
                butConfigSensors_Click(sender, e);
                
            }

            bool okToArm = false;
            // check tha sensors are configured
            foreach(MolecuSensor sensor in MolecuInst.Sensors)
            {

                if ((sensor.Enabled) && (sensor.Status == SensorStatus.ST_Configured)) 
                    okToArm = true;
                int a = sensor.RecordingsCount; // just to readback
            }

            if (okToArm)
                MolecuInst.Arm();
            else
            {
                MessageBox.Show("Please make sure at least one sensor is Active!");
            }
        }

        private void butDisarm_Click(object sender, RoutedEventArgs e)
        {
            MolecuInst.DisArm();
        }

        public void MasterStateChanged()
        {
            EnableUIElements();
        }

        private void EnableUIElements()
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            switch (MainVM.MCDC.AppState)
            {
                case Status.ST_Active:
                    //TabRecord.IsEnabled = true;
                    butArm.IsEnabled = true;
                    butDisarm.IsEnabled = false;
                    butStart.IsEnabled = false;//modified
                    butConfigSensors.IsEnabled = true;
                    butWakeConfig.IsEnabled = true;
                    break;
                case Status.ST_Armed:
                    //TabRecord.IsEnabled = true;
                    butArm.IsEnabled = false;
                    butDisarm.IsEnabled = true;
                    butStart.IsEnabled = true;
                    butConfigSensors.IsEnabled = false;
                    butWakeConfig.IsEnabled = false;
                    break;
                case Status.ST_Busy:
                    butArm.IsEnabled = false;
                    butDisarm.IsEnabled = false;
                    butStart.IsEnabled = false;
                    butConfigSensors.IsEnabled = false;
                    butWakeConfig.IsEnabled = false;
                    break;
                case Status.ST_Downloading:
                    //TabRecord.IsEnabled = false;
                    butArm.IsEnabled = false;
                    butDisarm.IsEnabled = false;
                    butStart.IsEnabled = false;
                    butConfigSensors.IsEnabled = false;
                    butWakeConfig.IsEnabled = false;
                    break;
                case Status.ST_Running:
                case Status.ST_None:
                case Status.ST_Error:
                    butArm.IsEnabled = false;
                    butDisarm.IsEnabled = false;
                    butStart.IsEnabled = false;
                    butConfigSensors.IsEnabled = false;
                    butWakeConfig.IsEnabled = false;
                    break;
                case Status.ST_Setting:
                    //TabRecord.IsEnabled = true;
                    butArm.IsEnabled = true;
                    butDisarm.IsEnabled = false;
                    butStart.IsEnabled = false;
                    butConfigSensors.IsEnabled = true;
                    butWakeConfig.IsEnabled = true;
                    break;
            }

        }
    }
}
