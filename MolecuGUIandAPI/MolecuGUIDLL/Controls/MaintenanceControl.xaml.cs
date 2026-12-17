using CommonServiceLocator;
using MolecuAPINetStd;
using MolecuAPINetStd.db;
using MolekuGUIDLL.ViewModel;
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

namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for MaintenanceControl.xaml
    /// </summary>
    public partial class MaintenanceControl : UserControl
    {
        MainViewModel MainVM = null;
        Molecu MolecuInst = null;

        public MaintenanceControl()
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
            bool designMode = (LicenseManager.UsageMode == LicenseUsageMode.Designtime);
            if (designMode) return;

            CollectionViewSource viewSource = (CollectionViewSource)this.FindResource("SensorHWCollectionView");
            viewSource.View.Refresh();
        }

        private void butRefresh_Click(object sender, RoutedEventArgs e)
        {
            foreach (MolecuSensor sensor in MolecuInst.Sensors)
            {
                if (sensor.Enabled) sensor.GetTestCount();
            }

            shwlist.Items.Refresh();
            MolecuInst.SyncRecordsDB();

        }

        private void UserControl_Initialized(object sender, EventArgs e)
        {
            int a = 0;

        }

        private void Grid_Loaded(object sender, RoutedEventArgs e)
        {
            int a = 0;
        }

        private async void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            //RefreshRecCounter();
/*
//            Task.Run(() =>
//            {
                Dispatcher.InvokeAsync(async () =>
                {
                    RefreshFilter();
                });
            //          });
*/
            await Task.Run(() =>
            {
                /*
                foreach (MolecuSensor sensor in MolecuInst.Sensors)
                {
                    sensor.GetTestCount();
                }
                */
                //MolecuInst.GetTestCountAll();
            });

            _ = Dispatcher.InvokeAsync(() =>
            {
                //System.Threading.Thread.Sleep(10000);
                RefreshFilter();
            });
        }

        private async void RefreshRecCounterSync()
        {

        }
        async void RefreshCounter2()
        {

            await Task.Run(() =>
            {
                foreach (MolecuSensor sensor in MolecuInst.Sensors)
                {
                    sensor.GetTestCount();
                }
            });

            MolecuInst.GetTestCountAll();
            _ = Dispatcher.InvokeAsync(() =>
            {
                RefreshFilter();
          });
          }


        private void RefreshRecCounter()
        {
            
            try {
                Task.Run(() =>
                {
                    // MolecuInst.PingAll();
                    /*                    
                    Dispatcher.Invoke(() =>
                    {
                        shwlist.Items.Refresh();
                    });
                    */
                    Dispatcher.InvokeAsync(async () =>
                    {
                        // this should be better managed!!!! await and update ui but then we need to move in API
                        shwlist.Items.Refresh();
                    });

                    /*
                    Dispatcher.Invoke(() =>
                    {
                        // this should be better managed!!!! await and update ui but then we need to move in API
                        MolecuInst.PingAll();
                        //shwlist.Items.Refresh();
                    });
                    */
                    /*
                    while (MolecuInst.AppState != Status.ST_Active)
                    {
                        Task.Delay(200);
                    }
                    */

                });
            }catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}");
            }

/*
            Dispatcher.InvokeAsync(async () =>
            {
                // this should be better managed!!!! await and update ui but then we need to move in API
                shwlist.Items.Refresh();
            });
*/            
            int a = 1;
            a++;
        }

        private void butErase_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Are you sure you want to erase all data?", "Confirm Erase", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
                MolecuInst.EaseAllData();
            
        }

        private async void butRecordCount_Click(object sender, RoutedEventArgs e)
        {
            RefreshCounter2();
        }

        private void butReadHK_Click(object sender, RoutedEventArgs e)
        {
            MolecuInst.GetMemoryAndHKFull();
        }
    }
}
