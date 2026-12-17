using CommonServiceLocator;
using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;


namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for MeasurementSetup.xaml
    /// </summary>
    public partial class MeasurementSetup : UserControl, IStateUINotification
    {
        MainViewModel MainVM = null;
        Molecu MolecuInst = null;
        public MeasurementSetup()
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

        private void UserControl_Initialized(object sender, EventArgs e)
        {
            RefreshFilter();

        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshFilter();
        }

        private void EnableUIElements()
        {
            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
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
            if (MainVM.MCDC.AppState == Status.ST_Active)
            {
                butWakeConfig.IsEnabled = true;
            }
        }

        private void shwlist_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void butWakeConfig_Click(object sender, RoutedEventArgs e)
        {
            // always force record mode
            MolecuInst.TestConfiguration.TestType = TestMode.TT_RECORD;
            MolecuInst.ActivateSensors();

            if (MainVM.MCDC.AppState == Status.ST_Busy)
            {
                butWakeConfig.IsEnabled = false;
            }

        }
    }
}
