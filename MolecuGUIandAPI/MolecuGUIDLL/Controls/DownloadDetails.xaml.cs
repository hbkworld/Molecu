using CommonServiceLocator;
using MolecuAPINetStd;
using MolecuAPINetStd.db;
using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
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
    public partial class DownloadDetails : Window
    {
        public enum DisplayModesType { DD_FromDisk = 0, DD_Download = 1, DD_DownloadFFT = 2, DD_FromDiskFFT = 3 };

        MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
        Molecu MolecuInst;

        private IUINotification NUI;
        private DisplayModesType DisplayMode;
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        const int DISPLAY_PLOT_HEIGHT = 256;
        const int DISPLAY_PLOT_WIDTH = 900;
        const int DISPLAY_PLOT_GAP = 40;
        const int DISPLAY_TOP_MARGIN = 63;
        const int DISPLAY_TOP_MARGIN_NOBUT = 33;

        const int DEFAULT_WINDOWS_WIDTH = 1200;
        RecordSensorData currentRecordEntry;
        
        Dictionary<int, ChannelDownloadInfo> channelControls = new Dictionary<int, ChannelDownloadInfo>();
        
        public DownloadDetails(DisplayModesType DisplayMode, IUINotification NUI)
        {
            int DisplayTopMargin = DISPLAY_TOP_MARGIN;

            InitializeComponent();

            MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MolecuInst = MainVM.MCDC;
            
            this.DisplayMode = DisplayMode;
            this.NUI = NUI;

            // No recording is selected
            if (MainVM.SelectedEntry == null) return;

            // Adjust some visuals based on the function
            if ((DisplayMode == DisplayModesType.DD_FromDisk) || (DisplayMode == DisplayModesType.DD_FromDiskFFT))
            {
                Title = "Measurement Data";

                if (DisplayMode == DisplayModesType.DD_FromDiskFFT)
                    Title = "FFT Data";

                DisplayTopMargin = DISPLAY_TOP_MARGIN_NOBUT;
            }

            if (DisplayMode == DisplayModesType.DD_DownloadFFT)
                Title = "Download FFT";

            currentRecordEntry = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id];
            int AvailableSensorsCount = 0;
            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {

                MolecuSensor Sensor = null;
                Sensor = MolecuInst.Sensors.GetBySensorId(recSensorInfo.SensorId);
                if ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))
                {                    
                    if (Sensor == null) continue;
                    if ((!Sensor.Enabled) && ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))) continue;
                }

                // Initialize the model with Record sensor Data
                SensorDownloadData sensorRecordModel;
                
                // For FromDisk modes, sensor may be null if the physical sensor is no longer present
                // Use default housekeeping values (0, 0, 0) when sensor is not available
                //int sx = 65, sy = 65, sz = 65;
                if (Sensor == null)
                {
                    MessageBox.Show($"Warning: Sensor with ID {recSensorInfo.SensorId.ToString("X")} not found. Please enable the sensor for displaying the measurement correctly.");
                    break;
                }

                if ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_FromDisk))
                    //sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.TestNumber, sx, sy, sz);

                    sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.TestNumber, Sensor.housekeepingMemory.SX, Sensor.housekeepingMemory.SY, Sensor.housekeepingMemory.SZ);
                else   // if (DisplayMode == DisplayModesType.DD_DownloadFFT)
                    sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.FFTTestNumber, Sensor.housekeepingMemory.SX, Sensor.housekeepingMemory.SY, Sensor.housekeepingMemory.SZ);
                    //sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.FFTTestNumber, sx, sy, sz);

                bool fft = ((DisplayMode == DisplayModesType.DD_DownloadFFT) || (DisplayMode == DisplayModesType.DD_FromDiskFFT)) ? true : false;

                ChannelDownloadInfo cd = new ChannelDownloadInfo(fft);
                cd.Height = DISPLAY_PLOT_HEIGHT;
                //cd.Width = DISPLAY_PLOT_WIDTH;
                cd.DataContext = sensorRecordModel;

                if ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))
                    sensorRecordModel.Status = (int)Sensor.Status;

                if ((DisplayMode == DisplayModesType.DD_FromDisk) || (DisplayMode == DisplayModesType.DD_FromDiskFFT))
                    cd.modeDownload = false;

                cd.MolecuInst = MolecuInst;
                cd.SamplingRate = currentRecordEntry.SamplingRate;

                if (!fft)
                    cd.FileSamples = currentRecordEntry.SamplingRate * currentRecordEntry.Duration;
                else
                    cd.FileSamples = (12291 / 3);   /// catch!!!!
                //TODO: pul the FFT len from the API: 

                cd.InitBuffers();
                cd.InitPlot();

                AvailableSensorsCount++;
                channelControls.Add(recSensorInfo.SensorId,cd);
                stackPanel.Children.Add(cd);

                // Set the margin for the container control
                Thickness newMargin = sw.Margin;
                newMargin.Top = DisplayTopMargin;
                sw.Margin = newMargin;

            }
            
            this.Height = AvailableSensorsCount * DISPLAY_PLOT_HEIGHT + DISPLAY_PLOT_GAP + DisplayTopMargin;
            this.Width = DEFAULT_WINDOWS_WIDTH;

            this.SizeChanged += (s, e) => {
                double availableHeight = (this.ActualHeight - DisplayTopMargin - DISPLAY_PLOT_GAP) / AvailableSensorsCount;
                foreach (var cd in channelControls.Values)
                {
                    cd.Height = Math.Max(150, availableHeight); // Minimum 150px
                }
            };
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            int a = 1;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            
        }

        private void butDownload_Click(object sender, RoutedEventArgs e)
        {
            int entryId = currentRecordEntry.Id;
            string sensors = currentRecordEntry.SMembers;
            string id = "Sensor Id: %s";
            bool fft = (DisplayMode == DisplayModesType.DD_DownloadFFT) ? true : false;


            bool SensorActive = false;

            // check tha sensors are configured
            foreach (MolecuSensor sensor in MolecuInst.Sensors)
            {
                if ((sensor.Enabled) && ((sensor.Status == SensorStatus.ST_Active) || (sensor.Status == SensorStatus.ST_Configured))) SensorActive = true;
            }



            if (SensorActive)
            {
                MolecuInst.StartDownload(currentRecordEntry, fft);
                startRefreshTimers();
            }
            else
            {
                MessageBox.Show("Please make sure the sensor/s is Active!");
            }




        }

        private void startRefreshTimers()
        {
            foreach (KeyValuePair<int,ChannelDownloadInfo> cd in channelControls)
            {
                cd.Value.StartTimer();
            }
        }

        private void butCorrect_Click(object sender, RoutedEventArgs e)
        {
            int entryId = currentRecordEntry.Id;

            // Evaluate current download state / progress

            bool ReadyForCorrection = true;
            
            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {
                MolecuSensor Sensor = null;
                Sensor = MolecuInst.Sensors.GetBySensorId(recSensorInfo.SensorId);
                if (Sensor == null) continue;

                if (Sensor.measurementTestData.SegOk < 0.7 * (Sensor.measurementTestData.EndAddress - Sensor.measurementTestData.StartAddress)){
                    ReadyForCorrection = false;
                }
                
            }
            
            if (!ReadyForCorrection)
            {
                MessageBox.Show("Correction is not recommended before the completion rate is above 70%!");
                return;
            }

            MolecuInst.StartCorrection(currentRecordEntry);
            startRefreshTimers();
        }

        private void butSave_Click(object sender, RoutedEventArgs e)
        {
         //Reasons for not save using the testname? Possible not use generic name for saving records?
            ExportGraphType gtype = ExportGraphType.GT_RECORD;
            if(DisplayMode == DisplayModesType.DD_DownloadFFT)
                gtype = ExportGraphType.GT_FFT;

            // Alert before overwrite
            if ( ((currentRecordEntry.TestFileName != null) && (currentRecordEntry.TestFileName.Length > 0) && (gtype == ExportGraphType.GT_RECORD)) ||
                ((currentRecordEntry.TestFileNameFFT != null) &&(currentRecordEntry.TestFileNameFFT.Length > 0) && (gtype == ExportGraphType.GT_FFT)))
            if (MessageBox.Show("Do you want to overwrite the existing recording?",
                "Confirmation", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                
            }
            else
            {
                return;
            }

            MolecuInst.ExportDataToDisk(currentRecordEntry,gtype);

            if ((DisplayMode == DisplayModesType.DD_Download)||
                    (DisplayMode == DisplayModesType.DD_DownloadFFT))
                NUI.NotifyUpdateMeasurementList();

            string savedFilePath = (gtype == ExportGraphType.GT_FFT) 
                ? currentRecordEntry.TestFileNameFFT 
                : currentRecordEntry.TestFileName;

            baseDir = System.IO.Path.Combine(baseDir, savedFilePath);
            if (MessageBox.Show($"Measurement successfully saved!\nSaved at: {baseDir}\n\nCopy path to clipboard?","Success", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    Clipboard.SetText(baseDir);
                }
            //string baseDir = AppDomain.CurrentDomain.BaseDirectory;


        } 

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            switch (DisplayMode)
            {
                case DisplayModesType.DD_Download:
                case DisplayModesType.DD_DownloadFFT:
                    butCorrect.Visibility = Visibility.Visible;
                    butDownload.Visibility = Visibility.Visible;
                    butSave.Visibility = Visibility.Visible;
                    break;
                case DisplayModesType.DD_FromDisk:
                case DisplayModesType.DD_FromDiskFFT:
                    butCorrect.Visibility = Visibility.Hidden;
                    butDownload.Visibility = Visibility.Hidden;
                    butSave.Visibility = Visibility.Hidden;
                    break;
            }
        }

        private void Window_Closing_1(object sender, System.ComponentModel.CancelEventArgs e)
        {
            ExportGraphType gtype = ExportGraphType.GT_RECORD;
            if (DisplayMode == DisplayModesType.DD_DownloadFFT)
                gtype = ExportGraphType.GT_FFT;

            if (((currentRecordEntry.TestFileName == null) && (gtype == ExportGraphType.GT_RECORD)) || ((currentRecordEntry.TestFileNameFFT == null) && (gtype == ExportGraphType.GT_FFT)))
            {
                if (MessageBox.Show("Do you want to continue without saving?", "Attention", MessageBoxButton.YesNoCancel) == MessageBoxResult.Yes)
                {

                }
                else
                {
                    e.Cancel = true;
                }
            }

        }
    }
}
