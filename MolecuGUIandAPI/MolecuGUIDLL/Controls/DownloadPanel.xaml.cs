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
    /// Interaction logic for DownloadPanel.xaml
    /// </summary>
    public partial class DownloadPanel : UserControl,IUINotification
    {
        MainViewModel MainVM = null;
        Molecu MolecuInst = null;
        public DownloadPanel()
        {
            InitializeComponent();
            MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MolecuInst = MainVM.MCDC;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {

            bool designMode = (LicenseManager.UsageMode == LicenseUsageMode.Designtime);
            if (designMode) return;

            RefreshRecordingList();
        }

        private void btnDownloadMeasurement_Click(object sender, RoutedEventArgs e)
        {
            if (MainVM.SelectedEntry == null) return;
            MolecuInst.EndSession();
            // We need the data first, before download, since it is used in channel
            MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id], false);

            DownloadDetails dd = new DownloadDetails(DownloadDetails.DisplayModesType.DD_Download, this);
            dd.Show();

            
            if (MolecuInst.AppState == Status.ST_Busy || (MolecuInst.AppState == Status.ST_Downloading)) return;
        }

        private void btnDownloadMeasurementFFT_Click(object sender, RoutedEventArgs e)
        {
            if (MainVM.SelectedEntry == null) return;
            MolecuInst.EndSession();
            // We need the data first, before download, since it is used in channel
            MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id], true);

            DownloadDetails dd = new DownloadDetails(DownloadDetails.DisplayModesType.DD_DownloadFFT, this);
            dd.Show();

            if (MolecuInst.AppState == Status.ST_Busy || (MolecuInst.AppState == Status.ST_Downloading)) return;
        }

        private void ButtonDeleteRecord_Click(object sender, RoutedEventArgs e)
        {
            // Get the clicked button
            Button button = (Button)sender;

            // Get the corresponding data item
            var dataItem = button.DataContext;
            // Get the Id from the command parameter
            int id = (int)button.CommandParameter;

            String RecordName = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestName;
            //RecordName = MainVM.RecordingsList[id].RecordName;

            // Display a dialog message with options "Yes" and "No"            
            Window parentWindow = Window.GetWindow(this);
            MessageBoxResult result = MessageBox.Show(parentWindow,$"Do you want to delete record Id: {id} Name:{RecordName}?", "Confirmation", MessageBoxButton.YesNo);

            // Check the user's choice
            if (result == MessageBoxResult.Yes)
            {
                // Remove from the object
                MolecuInst.RemoveRecordingEntry(id);
                MolecuInst.RecordsDBRefresh();
                RecordingsEntity recToDelete= null;
                // Also remove from the model
                foreach ( RecordingsEntity rec in MainVM.RecordingsList)
                    if (rec.Id == id) recToDelete = rec;
                    
                if (recToDelete!=null)
                    MainVM.RecordingsList.Remove(recToDelete);

            }
            else if (result == MessageBoxResult.No)
            {

            }
        }

        /**
         * This is fake test. 
         * */
        private void ButtonEraseTestRecord_Click(object sender, RoutedEventArgs e)
        {
            // Get the clicked button
            Button button = (Button)sender;

            // Get the corresponding data item
            var dataItem = button.DataContext;
            // Get the Id from the command parameter
            int id = (int)button.CommandParameter;

            String RecordName = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestName;
            //RecordName = MainVM.RecordingsList[id].RecordName;

            // Display a dialog message with options "Yes" and "No"            
            Window parentWindow = Window.GetWindow(this);
            MessageBoxResult result = MessageBox.Show(parentWindow, $"Do you want to Erase record Id: {id} Name:{RecordName}?", "Confirmation", MessageBoxButton.YesNo);

            // Check the user's choice
            if (result == MessageBoxResult.Yes)
            {
                // Remove from the object
                RecordSensorData rd = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id];
                rd.SensorInfo[0].Status = "Test";
                MolecuInst.UpdateSensorRecordEntry(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);

                RefreshRecordingList();
            }
            else if (result == MessageBoxResult.No)
            {

            }
        }

        private void btnLoadMeasurement_Click(object sender, RoutedEventArgs e)
        {
            if (MainVM.SelectedEntry == null) return;
            MolecuInst.EndSession();
            // We need the data first, before download, since it is used in channel
            // MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);

            if ((MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestFileName == null) ||
                    (MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestFileName.Length <= 0)) return;

            MolecuInst.ImporttDataFromDisk(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id], ExportGraphType.GT_RECORD);

            RecordSensorData currentRecordEntry = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id];

            // prepare the internal sutrucure used for buffer size
            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {
                MolecuSensor Sensor = null;
                Sensor = MolecuInst.Sensors.GetBySensorId(recSensorInfo.SensorId);
                if (Sensor == null) continue;
                Sensor.measurementTestData.Length = currentRecordEntry.SamplingRate*currentRecordEntry.Duration;
            }

            DownloadDetails dd = new DownloadDetails(DownloadDetails.DisplayModesType.DD_FromDisk, this);
            dd.Show();

            //MolecuInst.Download(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);
            if (MolecuInst.AppState == Status.ST_Busy || (MolecuInst.AppState == Status.ST_Downloading)) return;
        }

        private void RefreshRecordingList()
        {
            MolecuInst.RecordsDBRefresh();
            MainVM.RecordingsList.Clear();
            foreach (KeyValuePair<int, RecordSensorData> sd in MolecuInst.MeasurementList)
            {
                StringBuilder recordInfo = new StringBuilder();
                RecordSensorData rec = sd.Value;
                recordInfo.Append(rec.ToStringHeader());
                String recStatus = "";
                String recStatusFFT = "No FFT";
                String recSyncStatus = "On Sensor";

                int fftCount = 0;
                int erasedCount = 0;
                foreach (RecSensorInfo si in rec.sensorInfo)
                {
                    if (si.FFTTestNumber > 0) fftCount++;
                    if (si.Status == "Erased") erasedCount++;
                }

                if (fftCount == rec.sensorInfo.Count) recStatusFFT = "Sensor FFT";
                if ((fftCount > 0) && (fftCount < rec.sensorInfo.Count)) recStatusFFT = "Part Sensor FFT";
                if (erasedCount == rec.sensorInfo.Count) recSyncStatus = "Erased";
                if ((erasedCount > 0) && (erasedCount < rec.sensorInfo.Count)) recSyncStatus = "Part Erased";

                if ( (rec.TestFileName!=null) && (rec.TestFileName.Length > 0))
                    recStatus = "OnDisk";

                if ((rec.TestFileNameFFT != null) && (rec.TestFileNameFFT.Length > 0))
                    recStatusFFT = "OnDisk";

                if (rec.sensorInfo.Count == 0)
                {
                    recStatus = " no data";
                    recStatusFFT = "no data";
                    recSyncStatus = "err";
                }

                MainVM.RecordingsList.Add(new RecordingsEntity(MolecuInst, sd.Key, rec.TestName,
                    rec.TestFileName, rec.TestFileNameFFT,
                    rec.RecordingDate.ToString("MM/dd/yyyy HH:mm:ss"),
                     rec.sensorInfo.Count.ToString(), rec.Duration, 
                    rec.SamplingRate, recStatus, recStatusFFT, recSyncStatus, rec.ToStringMembers()));

            }
        }

        private void UserControl_Initialized(object sender, EventArgs e)
        {

        }

        public void NotifyUpdateMeasurementList()
        {
            RefreshRecordingList();
        }

        private void btnDTI_Click(object sender, RoutedEventArgs e)
        {
            //MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);
            foreach (MolecuSensor sensor in MolecuInst.Sensors)
            {
                if (sensor.Enabled)
                    sensor.GetTestCount();
            }
        }

        private void btnLoadMeasurementFFT_Click(object sender, RoutedEventArgs e)
        {
            if (MainVM.SelectedEntry == null) return;
            MolecuInst.EndSession();
            // We need the data first, before download, since it is used in channel
            // MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);

            if ((MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestFileNameFFT == null) ||
                    (MolecuInst.MeasurementList[MainVM.SelectedEntry.Id].TestFileNameFFT.Length <= 0)) return;

            MolecuInst.ImporttDataFromDisk(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id], ExportGraphType.GT_FFT);

            RecordSensorData currentRecordEntry = MolecuInst.MeasurementList[MainVM.SelectedEntry.Id];

            // prepare the internal sutrucure used for buffer size
            foreach (RecSensorInfo recSensorInfo in currentRecordEntry.SensorInfo)
            {
                MolecuSensor Sensor = null;
                Sensor = MolecuInst.Sensors.GetBySensorId(recSensorInfo.SensorId);
                if (Sensor!=null)
                    Sensor.measurementTestData.Length = currentRecordEntry.SamplingRate * currentRecordEntry.Duration;
            }

            DownloadDetails dd = new DownloadDetails(DownloadDetails.DisplayModesType.DD_FromDiskFFT, this);
            dd.Show();

            //MolecuInst.Download(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id]);
            if (MolecuInst.AppState == Status.ST_Busy || (MolecuInst.AppState == Status.ST_Downloading)) return;
        }

        private void btnDownloadMeasurementCustom_Click(object sender, RoutedEventArgs e)
        {
            if (MainVM.SelectedEntry == null) return;
            MolecuInst.EndSession();
            // We need the data first, before download, since it is used in channel
            MolecuInst.RefreshTestInfo(MolecuInst.MeasurementList[MainVM.SelectedEntry.Id], false);

            DownloadDetailsCustom dd = new DownloadDetailsCustom(DownloadDetailsCustom.DisplayModesType.DD_Download, this);
            dd.Show();


            if (MolecuInst.AppState == Status.ST_Busy || (MolecuInst.AppState == Status.ST_Downloading)) return;
        }
    }
}
