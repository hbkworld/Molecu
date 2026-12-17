using CommonServiceLocator;
using MolecuAPINetStd;
using MolecuAPINetStd.db;
using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.Generic;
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
    /// Interaction logic for DownloadDetailsCustom.xaml
    /// </summary>
    public partial class DownloadDetailsCustom : Window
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
        RecordSensorData currentRecordEntry;

        ChannelDownloadInfo cdx = null;

        Dictionary<int, ChannelDownloadInfo> channelControls = new Dictionary<int, ChannelDownloadInfo>();
        
        public DownloadDetailsCustom(DisplayModesType DisplayMode, IUINotification NUI)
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

            // Upload the view model Sensor List with Recording sensors ID
            MainVM.SensorsList.Clear();

            SensorDownloadData sensorRecordModelX = null;

            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {
                MainVM.sensorsList.Add(new KeyValuePair<int, string>(recSensorInfo.SensorId, String.Format("{0:X4}", recSensorInfo.SensorId)));
                
                MainVM.SelectedDownloadSensor = recSensorInfo.SensorId;
                

                MolecuSensor Sensor = null;
                if ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))
                {
                    Sensor = MolecuInst.Sensors.GetBySensorId(recSensorInfo.SensorId);
                    if (Sensor == null) continue;
                    if ((!Sensor.Enabled) && ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))) continue;
                }

                // Initialize the model with Record sensor Data
                SensorDownloadData sensorRecordModel;
                
                if (DisplayMode == DisplayModesType.DD_Download)
                    sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.TestNumber, false);
                else   // if (DisplayMode == DisplayModesType.DD_DownloadFFT)
                    sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.FFTTestNumber);

                sensorRecordModelX = sensorRecordModel;

                bool fft = ((DisplayMode == DisplayModesType.DD_DownloadFFT) || (DisplayMode == DisplayModesType.DD_FromDiskFFT)) ? true : false;
                /*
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
                //TODO: pul the FFT len from the API

                cd.InitBuffers();
                cd.InitPlot();
                
                AvailableSensorsCount++;
                channelControls.Add(recSensorInfo.SensorId,cd);
                stackPanel.Children.Add(cd);

                // Set the margin for the container control
                Thickness newMargin = sw.Margin;
                newMargin.Top = DisplayTopMargin;
                sw.Margin = newMargin;
                */
            }
            

            // ------------------------------only one -
            bool fftx = ((DisplayMode == DisplayModesType.DD_DownloadFFT) || (DisplayMode == DisplayModesType.DD_FromDiskFFT)) ? true : false;
            cdx = new ChannelDownloadInfo(fftx);
            cdx.Height = DISPLAY_PLOT_HEIGHT;

            cdx.DataContext = sensorRecordModelX;

            if ((DisplayMode == DisplayModesType.DD_Download) || (DisplayMode == DisplayModesType.DD_DownloadFFT))
                sensorRecordModelX.Status = (int)MolecuInst.Sensors.GetBySensorId(MainVM.SelectedDownloadSensor).Status;

            if ((DisplayMode == DisplayModesType.DD_FromDisk) || (DisplayMode == DisplayModesType.DD_FromDiskFFT))
                cdx.modeDownload = false;

            cdx.MolecuInst = MolecuInst;
            cdx.SamplingRate = currentRecordEntry.SamplingRate;

            if (!fftx)
                cdx.FileSamples = currentRecordEntry.SamplingRate * currentRecordEntry.Duration;
            else
                cdx.FileSamples = (12291 / 3);   /// catch!!!!
            //TODO: pul the FFT len from the API

            cdx.InitBuffers();
            cdx.InitPlot();

            AvailableSensorsCount++;
            // no good adding it by sid ref
            channelControls.Add(2*MainVM.SelectedDownloadSensor , cdx);

            stackPanel.Children.Add(cdx);
            // ----------------------------------------

            this.Height = AvailableSensorsCount * DISPLAY_PLOT_HEIGHT + DISPLAY_PLOT_GAP + DisplayTopMargin;
            this.Width = DEFAULT_WINDOWS_WIDTH;

        }

        private bool SwitchToSensor(int SensorId)
        {
            if (cdx == null) return false;
            cdx.StopTheTimer();
            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {
                if (recSensorInfo.SensorId == SensorId)
                {

                    SensorDownloadData sensorRecordModel;

                    if (DisplayMode == DisplayModesType.DD_Download)
                        sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.TestNumber);
                    else   // if (DisplayMode == DisplayModesType.DD_DownloadFFT)
                        sensorRecordModel = new SensorDownloadData(recSensorInfo.SensorId, recSensorInfo.Sensitivity, recSensorInfo.FFTTestNumber);

                    bool fft = ((DisplayMode == DisplayModesType.DD_DownloadFFT) || (DisplayMode == DisplayModesType.DD_FromDiskFFT)) ? true : false;
                    bool ret = cdx.ActivateSensor(currentRecordEntry.SamplingRate, currentRecordEntry.Duration, sensorRecordModel);

                    return ret;
              /*
                    cdx.SamplingRate = currentRecordEntry.SamplingRate;

                    if (!fft)
                        cdx.FileSamples = currentRecordEntry.SamplingRate * currentRecordEntry.Duration;
                    else
                        cdx.FileSamples = (12291 / 3);   /// catch!!!!

                    cdx.DataContext = sensorRecordModel;

                    cdx.InitBuffers();
                    cdx.InitPlot();
                    cdx.StartTimer();
              */
                }
            }
            return false;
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
            bool fft = (DisplayMode == DisplayModesType.DD_DownloadFFT) ? true : false;

            MolecuInst.StartDownload(currentRecordEntry, fft);
            startRefreshTimers();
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

        private void sensorList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sensorList.Items.Count <= 0) return;

            int i = (int) sensorList.SelectedValue;
            bool ret = SwitchToSensor(MainVM.SelectedDownloadSensor);

        }
    }
}
