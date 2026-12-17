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
using System.Windows.Shapes;

namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for DownloadDetails.xaml
    /// </summary>
    public partial class MonitorControl : UserControl, IStateUINotification
    {
        public enum DisplayModesType { DD_FromDisk = 0, DD_Download = 1, DD_DownloadFFT = 2, DD_FromDiskFFT = 3 };

        MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
        Molecu MolecuInst;

        private IUINotification NUI;
        private DisplayModesType DisplayMode;
            
        const int DISPLAY_PLOT_HEIGHT = 230;
        const int DISPLAY_PLOT_WIDTH = 900;
        const int DISPLAY_PLOT_GAP = 40;
        const int DISPLAY_TOP_MARGIN = 63;
        const int DISPLAY_TOP_MARGIN_NOBUT = 33;

        const int DEFAULT_WINDOWS_WIDTH = 1200;

        int MONITOR_DURATION = 20;
        const int MONITOR_SAMPLING_FREQUENCY = 512;

        // use this for back-up parameters
        bool autofft;
        uint fq;
        int duration;


        Dictionary<int, ChannelDownloadInfo> channelControls = new Dictionary<int, ChannelDownloadInfo>();
        private void FilterEnabledItems(object sender, FilterEventArgs e)
        {
            if (e.Item is SensorHW sensor)
            {
                e.Accepted = sensor.IsEnabled;
            }
        }

        public void RefreshFilter()
        {
            CollectionViewSource viewSource = (CollectionViewSource)this.FindResource("SensorHWCollectionView");
            if ((viewSource != null) && (viewSource.View != null))
                viewSource.View.Refresh();
        }

        public MonitorControl()
        {


            MONITOR_DURATION = Properties.Settings.Default.RTDuration;

            InitializeComponent();

            //InitMonitorControls();

        }

        private void InitMonitorControls()
        {
            int DisplayTopMargin = DISPLAY_TOP_MARGIN;
            MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MolecuInst = MainVM.MCDC;

            this.DisplayMode = DisplayModesType.DD_Download;

            if ((DisplayMode == DisplayModesType.DD_FromDisk) || (DisplayMode == DisplayModesType.DD_FromDiskFFT))
                DisplayTopMargin = DISPLAY_TOP_MARGIN_NOBUT;

            bool designMode = (LicenseManager.UsageMode == LicenseUsageMode.Designtime);
            if (designMode) return;

            int AvailableSensorsCount = 0;
            channelControls.Clear();
            stackPanel.Children.Clear();

            foreach (MolecuSensor Sensor in MolecuInst.Sensors)
            {
                // Skip uninitialized sensors first (moved to top)
                if (Sensor.SensorID == 0) continue;
                
                // Skip sensors that don't meet the display mode requirements
                if ((!Sensor.Enabled) && ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))) continue;
                
                // Additional validation: ensure sensor has valid status
                if (Sensor.Status == SensorStatus.ST_None || Sensor.Status == SensorStatus.ST_Error) continue;

                // Initialize the model with Record sensor Data
                SensorDownloadData sensorRecordModel;

                ChannelDownloadInfo cd = new ChannelDownloadInfo(false);
                cd.Height = DISPLAY_PLOT_HEIGHT;

                sensorRecordModel = new SensorDownloadData(Sensor.SensorID, Sensor.Sensitivity, 0, Sensor.housekeepingMemory.SX, Sensor.housekeepingMemory.SY, Sensor.housekeepingMemory.SZ);
                sensorRecordModel.UpdateVisual = true;
                cd.DataContext = sensorRecordModel;
                sensorRecordModel.Status = (int)Sensor.Status;

                cd.modeDownload = true;

                cd.MolecuInst = MolecuInst;
                cd.FileSamples = MONITOR_SAMPLING_FREQUENCY * MONITOR_DURATION;
                cd.Loadfromidx = true;
                cd.InitBuffers();
                cd.InitPlot();
                //cd.mapMolecuBuffer();

                AvailableSensorsCount++;
                channelControls.Add(Sensor.SensorID, cd);
                stackPanel.Children.Add(cd);
            }

            //this.Height = AvailableSensorsCount * DISPLAY_PLOT_HEIGHT + DISPLAY_PLOT_GAP + DisplayTopMargin;
            //this.Width = DEFAULT_WINDOWS_WIDTH;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            int a = 1;
        }

        private void startRefreshTimers()
        {
            foreach (KeyValuePair<int,ChannelDownloadInfo> cd in channelControls)
            {
                cd.Value.StartTimer();
            }
        }

        private void butStart_Click(object sender, RoutedEventArgs e)
        {

            /*
            // this is required when changing modes
            MainVM.MeasurementDataObj.FFT = false;
            MainVM.MeasurementDataObj.SelectedSampleRate = 512;
            MainVM.MeasurementDataObj.RecLen = 15;//
            */
                        
            MolecuInst.StartRealTime();
            startRefreshTimers();
        }


        private void EnableUI()
        {
            switch (DisplayMode)
            {
                case DisplayModesType.DD_Download:
                case DisplayModesType.DD_DownloadFFT:
                    
                    break;
                case DisplayModesType.DD_FromDisk:
                case DisplayModesType.DD_FromDiskFFT:
                    
                    break;
            }


            MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            switch (MainVM.MCDC.AppState)
            {
                case Status.ST_RealTime:
                    butRecMode.IsEnabled = true;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = true;
                    break;
                case Status.ST_Active:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = true;
                    butStart.IsEnabled = false;
                    break;
                case Status.ST_Armed:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = false;
                    break;
                case Status.ST_Busy:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = false;
                    break;
                case Status.ST_Downloading:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = false;
                    break;
                case Status.ST_Running:
                case Status.ST_None:
                case Status.ST_Error:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = false;
                    break;
                case Status.ST_Setting:
                    butRecMode.IsEnabled = false;
                    butRTMode.IsEnabled = false;
                    butStart.IsEnabled = false;
                    break;
            }

        }
        public void MasterStateChanged()
        {
            EnableUI();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {            
            EnableUI();
            RefreshFilter();
            InitMonitorControls();
        }

        private void butRTMode_Click(object sender, RoutedEventArgs e)
        {
            bool okToRT = false;
            
            // check tha sensors are configured
            foreach (MolecuSensor sensor in MolecuInst.Sensors)
            {
                if ((sensor.Enabled) && (sensor.Status == SensorStatus.ST_Configured)) okToRT = true;
            }

            if (!okToRT)
            {
                MessageBox.Show("Please make sure at least one sensor is Active!");
                return;
            }

            // conserve old values;
            autofft = MolecuInst.TestConfiguration.AutoFFT;
            fq = MolecuInst.TestConfiguration.SamplingFrequency;
            duration = MolecuInst.TestConfiguration.Duration;

            // need this before realtime mode
            MolecuInst.TestConfiguration.AutoFFT = false;
            MolecuInst.TestConfiguration.SamplingFrequency = MONITOR_SAMPLING_FREQUENCY;
            MolecuInst.TestConfiguration.Duration = MONITOR_DURATION; // current duration is 20 seconds, but this can be changed by the user in the settings
            MolecuInst.TestConfiguration.TestType = TestMode.TT_REALTIME;

            MolecuInst.ModeRealTime();
        }

        private void butRecMode_Click(object sender, RoutedEventArgs e)
        {
            ExportGraphType gtype = ExportGraphType.GT_REALTIME;

            MolecuInst.WriteFileDataToDisk( gtype, MONITOR_SAMPLING_FREQUENCY);

            // need this before switching mode
            MolecuInst.TestConfiguration.AutoFFT = autofft;
            MolecuInst.TestConfiguration.SamplingFrequency = fq;
            MolecuInst.TestConfiguration.Duration = duration;
            MolecuInst.TestConfiguration.TestType = TestMode.TT_RECORD;

            MolecuInst.ModeRecord();
        }

        private void shwlist_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
