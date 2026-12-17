using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
using OxyPlot;
using OxyPlot.Series;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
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
using System.Windows.Shapes;
using System.Threading;
using CommonServiceLocator;
using OxyPlot.Axes;

namespace MolekuGUIDLL.Controls
{

    public class BufferManager{
        
    }
    /// <summary>
    /// Interaction logic for ChannelDownloadInfo.xaml
    /// </summary>
    public partial class ChannelDownloadInfo : UserControl
    {
        // Need test data and buffer
        public Molecu MolecuInst;
        System.Timers.Timer aTimer = new System.Timers.Timer();
        MainViewModel MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();

        const int PLOT_REFRESH_INTERVAL_REC = 800;
        const int PLOT_REFRESH_INTERVAL_RT = 200;

        int PLOT_REFRESH_INTERVAL_ = PLOT_REFRESH_INTERVAL_REC;

        public int FileSamples = 0;
        public int SamplingRate = 0;

        int SensorId;
        public bool modeDownload = true;
        public bool fft = false;      

        LogarithmicAxis logAxisX = new LogarithmicAxis() { Position = AxisPosition.Bottom, Title = "Log(x) Hz", UseSuperExponentialFormat = false, Base = 10 };
        LogarithmicAxis logAxisY = new LogarithmicAxis() { Position = AxisPosition.Left, Title = "Log(y) m/s^2", UseSuperExponentialFormat = false, Base = 2 };
        
        LinearAxis linearAxisX = new LinearAxis() { Position = AxisPosition.Bottom, Title = "Count", UseSuperExponentialFormat = false };
        LinearAxis linearAxisY = new LinearAxis() { Position = AxisPosition.Left, Title = "m/s^2", UseSuperExponentialFormat = false, AbsoluteMinimum = -30000};

        PlotModel plotModel = new PlotModel();

        LineSeries lineSeriesX = new LineSeries { StrokeThickness = 1 };
        LineSeries lineSeriesY = new LineSeries { StrokeThickness = 1 };
        LineSeries lineSeriesZ = new LineSeries { StrokeThickness = 1 };


        double[] yData;
        int[] xData;
        Int16[] deeparray;
        float[] deeparray_float;
        IntPtr dataBuffer;
        Boolean downloadStarted = false;
        public SensorDownloadData SD = null;
        public bool Loadfromidx = false;

        static private readonly object isBusy = new object();
        System.TimeSpan timeout = TimeSpan.FromMilliseconds(500);

        public ChannelDownloadInfo(bool _fft)
        {
            fft = _fft;
            InitializeComponent();
        }

        

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {

        }
        bool StopTimer = false;
        private void OnTimedEvent(object source, ElapsedEventArgs e)
        {
            bool lockTaken = false;
            try
            {
                IntPtr dataBuffer;
                if (fft)
                    dataBuffer = MolecuInst.GetRecordFFTBuffer(SensorId);
                else
                    dataBuffer = MolecuInst.GetRecordBuffer(SensorId);

                MolecuSensor sensor = MolecuInst.Sensors.GetBySensorId(SensorId);

                // ToDO: Add protection here if Lenght on sensor different from that of the measurement
                //int samples = sensor.measurementTestData.Length;
                int samples = FileSamples;

                // Update sensor Status led 
                // this myght fail
                if (sensor == null) return;
                SD.Status = (int)sensor.Status;

                // disable timer until plot invalidation happens
                aTimer.Enabled = false;
                aTimer.Interval = 100000;


                if ((sensor.Status == SensorStatus.ST_Busy) && (SD.UpdateVisual))
                {
                    new Thread(() =>
                        {
                            Thread.CurrentThread.IsBackground = true;
                            try
                            {
                                Monitor.TryEnter(isBusy, timeout, ref lockTaken);
                                if (lockTaken)
                                {
                                    //Console.WriteLine(">>>>>>>>>>>>>>>>>TAKEN");
                                    // very heavy for realtime
                                    if (!Loadfromidx)
                                    {
                                        xData = Enumerable.Range(0, samples).ToArray();
                                        if (!fft)
                                        {
                                            Marshal.Copy(dataBuffer, deeparray, 0, samples * 3);
                                        }
                                        else
                                        {
                                            Marshal.Copy(dataBuffer, deeparray_float, 0, samples * 3);
                                        }
                                    }

                                    if (SD.UpdateVisual)
                                    {                                        
                                        plotView.InvalidatePlot();
                                        plotView.ResetAllAxes();
                                        // Rescale(linearAxisY);
                                    }
                                }
                                else
                                {
                                    //Console.WriteLine(">>>>>>BUSY<<<<<<<<<");
                                }
                            }
                            finally
                            {
                                if (lockTaken)
                                {
                                    Monitor.Exit(isBusy);
                                    //Console.WriteLine(">>>>>>>>>>>>>>>FREED");
                                }
                            }

                            if (StopTimer) return;

                            // reenable timer
                            aTimer.Enabled = true;

                            aTimer.Interval = GET_PLOT_REFRESH_INTERVAL();
                        }).Start();
                }
                else
                {
                    if (StopTimer) return;

                    // reenable timer
                    aTimer.Enabled = true;
                    aTimer.Interval = GET_PLOT_REFRESH_INTERVAL();
                }

                if ((MolecuInst.AppState != Status.ST_Downloading) && (MolecuInst.AppState != Status.ST_Running) )
                {
                    plotView.InvalidatePlot();
                    //plotView.ResetAllAxes();
                    if (downloadStarted)
                    {
                        SD.Status = (int)sensor.Status;
                        SD.SegOk = (int)sensor.measurementTestData.SegOk;
                        SD.SegTotal = (int)sensor.measurementTestData.EndAddress - sensor.measurementTestData.StartAddress + 1;
                        // stop the timer
                        if ((sensor.Status == SensorStatus.ST_Active) ||
                            (sensor.Status == SensorStatus.ST_Configured) || (sensor.Status == SensorStatus.ST_Error))
                            StopTimer = true;
                        return;
                    }
                }
                else
                {
                    SD.Status = (int)sensor.Status;
                    SD.SegOk = (int)sensor.measurementTestData.SegOk;
                    SD.SegTotal = (int)sensor.measurementTestData.EndAddress - sensor.measurementTestData.StartAddress + 1;
                    downloadStarted = true;
                }

            }
            catch(Exception ex)
            {
                // this is raised on exit , need to stop the timer first
            }
        }

        int GET_PLOT_REFRESH_INTERVAL()
        {
            if (Loadfromidx) return PLOT_REFRESH_INTERVAL_RT;
            else return MainVM.SelectedRefreshRate;
        }

        public void StartTimer()
        {
            StopTimer = false;
            downloadStarted = false;
            aTimer.Enabled = true;
            aTimer.Interval = GET_PLOT_REFRESH_INTERVAL();
        }

        public void StopTheTimer()
        {
            // disable timer until plot invalidation happens
            aTimer.Enabled = false;
            aTimer.Interval = 100000;
        }
        

        public void InitPlot()
        {
            StopTimer = true;

            SensorId = SD.SensorID;
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent);

            //if (Loadfromidx) PLOT_REFRESH_INTERVAL = PLOT_REFRESH_INTERVAL_RT;
            //aTimer.Interval = PLOT_REFRESH_INTERVAL;

            aTimer.Interval = GET_PLOT_REFRESH_INTERVAL();

            // Will not start timer
            aTimer.Enabled = false;
        }

        public void InitBuffers()
        {
            SD = (SensorDownloadData)this.DataContext;
            SensorId = SD.SensorID;

            
            //    mapMolecuBuffer();
        }

        private void butLoadRecording_Click(object sender, RoutedEventArgs e)
        {
            
            IntPtr dataBuffer;
            if (fft)
                dataBuffer = MolecuInst.GetRecordFFTBuffer(SensorId);
            else
                dataBuffer = MolecuInst.GetRecordBuffer(SensorId);

            MolecuSensor sensor = MolecuInst.Sensors.GetBySensorId(SensorId);
            //int samples = sensor.measurementTestData.Length;
            int samples = FileSamples;
            //if (Loadfromidx) samples = MolecuInst.GetRTLastIndexPostFilter(SensorId);
            if (!Loadfromidx)
            if (!fft)
            {
                Marshal.Copy(dataBuffer, deeparray, 0, samples * 3);
            }
            else
            {
                Marshal.Copy(dataBuffer, deeparray_float, 0, samples*3);
            }

            //plotView.ResetAllAxes();
//            plotView.InvalidatePlot();
            plotView.ResetAllAxes();
            
            //Rescale(linearAxisY);
            //Rescale(linearAxisY);

        }

        void zeroBuffer()
        {
            plotModel.Axes.Clear();
            plotModel.Series.Clear();

            lineSeriesX.ItemsSource = null;
            lineSeriesY.ItemsSource = null;
            lineSeriesZ.ItemsSource = null;

        }

        // Maximum number of data points rendered per channel. Min-max decimation keeps both
        // the minimum and maximum within each bucket, so peaks and troughs are preserved.
        const int MaxRenderPoints = 4000;

        /// <summary>
        /// Reduces <paramref name="samples"/> data points to at most <see cref="MaxRenderPoints"/>
        /// using min-max decimation: each bucket contributes its minimum and maximum value so
        /// signal peaks are never lost.
        /// </summary>
        IEnumerable<DataPoint> DecimateChannel(int samples, Func<int, double> xSel, Func<int, double> ySel)
        {
            if (samples <= MaxRenderPoints)
            {
                for (int i = 0; i < samples; i++)
                    yield return new DataPoint(xSel(i), ySel(i));
                yield break;
            }

            int buckets = MaxRenderPoints / 2;
            int stride = samples / buckets;

            for (int b = 0; b < buckets; b++)
            {
                int start = b * stride;
                int end = (b == buckets - 1) ? samples : start + stride;

                int minIdx = start, maxIdx = start;
                double minVal = ySel(start), maxVal = ySel(start);

                for (int i = start + 1; i < end; i++)
                {
                    double v = ySel(i);
                    if (v < minVal) { minVal = v; minIdx = i; }
                    if (v > maxVal) { maxVal = v; maxIdx = i; }
                }

                if (minIdx <= maxIdx)
                {
                    yield return new DataPoint(xSel(minIdx), minVal);
                    if (minIdx != maxIdx)
                        yield return new DataPoint(xSel(maxIdx), maxVal);
                }
                else
                {
                    yield return new DataPoint(xSel(maxIdx), maxVal);
                    yield return new DataPoint(xSel(minIdx), minVal);
                }
            }
        }

        void mapMolecuBuffer()
        {
           // int SensorId = ((SensorDownloadData)this.DataContext).SensorID;

            if (fft)
                dataBuffer = MolecuInst.GetRecordFFTBuffer(SensorId);
            else
                dataBuffer = MolecuInst.GetRecordBuffer(SensorId);

            int samples = FileSamples;
            //if (Loadfromidx) samples = MolecuInst.GetRTLastIndexPostFilter(SensorId);
            if (!Loadfromidx)
            {
                xData = Enumerable.Range(0, samples).ToArray();
                if (!fft)
                {
                    deeparray = new short[samples * 3];
                    Marshal.Copy(dataBuffer, deeparray, 0, samples * 3);
                }
                else
                {
                    deeparray_float = new float[samples * 3];
                    Marshal.Copy(dataBuffer, deeparray_float, 0, samples * 3);
                }

                if (modeDownload)
                {
                    if (fft)
                    {
                        double fftScale = SamplingRate / (8.0 * 1024);
                        double gainX = MolecuInst.TestConfiguration.FFTGainY * 9.81f / (float)SD.SX;
                        double gainY = MolecuInst.TestConfiguration.FFTGainY * 9.81f / (float)SD.SY;
                        double gainZ = MolecuInst.TestConfiguration.FFTGainY * 9.81f / (float)SD.SZ;
                        lineSeriesX.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i] * gainX);
                        lineSeriesY.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i + 1] * gainY);
                        lineSeriesZ.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i + 2] * gainZ);
                    }
                    else
                    {
                        //display in G - no double conversion
                        int zero = MolecuInst.TestConfiguration.ZeroLevel;
                        double scaleX = 9.81f / (float)SD.SX;
                        double scaleY = 9.81f / (float)SD.SY;
                        double scaleZ = 9.81f / (float)SD.SZ;
                        lineSeriesX.ItemsSource = DecimateChannel(samples, i => i, i => ((ushort)deeparray[3 * i] - zero) * scaleX);
                        lineSeriesY.ItemsSource = DecimateChannel(samples, i => i, i => ((ushort)deeparray[3 * i + 1] - zero) * scaleY);
                        lineSeriesZ.ItemsSource = DecimateChannel(samples, i => i, i => ((ushort)deeparray[3 * i + 2] - zero) * scaleZ);
                    }
                }
                else
                {
                    if (fft)
                    {
                        double fftScale = SamplingRate / (8.0 * 1024);
                        lineSeriesX.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i]);
                        lineSeriesY.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i + 1]);
                        lineSeriesZ.ItemsSource = DecimateChannel(samples, i => i * fftScale, i => deeparray_float[3 * i + 2]);
                    }
                    else
                    {
                        double scaleX = 9.81f / (float)SD.SX;
                        double scaleY = 9.81f / (float)SD.SY;
                        double scaleZ = 9.81f / (float)SD.SZ;
                        lineSeriesX.ItemsSource = DecimateChannel(samples, i => i, i => deeparray[3 * i] * scaleX);
                        lineSeriesY.ItemsSource = DecimateChannel(samples, i => i, i => deeparray[3 * i + 1] * scaleY);
                        lineSeriesZ.ItemsSource = DecimateChannel(samples, i => i, i => deeparray[3 * i + 2] * scaleZ);
                    }
                }
            }
            else
            {
                // Good mapping with lazy Enumerator
                lineSeriesX.ItemsSource = new UnmanagedDataSource(dataBuffer, samples, 0, SD.SX, SD.SY, SD.SZ);
                lineSeriesY.ItemsSource = new UnmanagedDataSource(dataBuffer, samples, 1, SD.SX, SD.SY, SD.SZ);
                lineSeriesZ.ItemsSource = new UnmanagedDataSource(dataBuffer, samples, 2, SD.SX, SD.SY, SD.SZ);
            }

            linearAxisY.AxisChanged += HandleAxisChanged;
            //logAxisY.AxisChanged += HandleAxisChangedLog;

            // Set consistent plot colors for all panels
            plotModel.Background = OxyColor.FromRgb(255, 255, 255);  // White background
            plotModel.TextColor = OxyColors.Black;  // White text (for cursor/tracker)
            plotModel.PlotAreaBorderColor = OxyColors.Black;  // Black border

            plotModel.Axes.Clear();
            if (fft)
            {
                plotModel.Axes.Add(logAxisX);
                plotModel.Axes.Add(logAxisY);
                //plotModel.Axes.Add(linearAxisY);

                lineSeriesX.Color = OxyColor.FromRgb(255, 0, 0);
                lineSeriesY.Color = OxyColor.FromRgb(0, 0, 255);
                lineSeriesZ.Color = OxyColor.FromRgb(0, 0, 0);
            }
            else
            {
                plotModel.Axes.Add(linearAxisX);
                plotModel.Axes.Add(linearAxisY);

                lineSeriesX.Color = OxyColor.FromRgb(255, 0, 0);
                lineSeriesY.Color = OxyColor.FromRgb(0, 0, 255);
                lineSeriesZ.Color = OxyColor.FromRgb(0, 0, 0);
            }


            plotModel.Series.Clear();

            plotModel.Series.Add(lineSeriesX);
            plotModel.Series.Add(lineSeriesY);
            plotModel.Series.Add(lineSeriesZ);
            
           
            plotView.Model = plotModel;

            //Rescale(linearAxisY);
            //plotView.InvalidatePlot();
        }

        void Rescale(LinearAxis axis)
        {
            System.Collections.Generic.IList<double> majorValues;
            System.Collections.Generic.IList<double> labmajorValues;
            System.Collections.Generic.IList<double> minorValues;
            double actualMajorStep;

            if (axis.ActualMajorStep == 0) return;

            axis.GetTickValues(out majorValues, out labmajorValues, out minorValues);
            actualMajorStep = axis.ActualMajorStep;

            if (majorValues.Count < 4)
                axis.MajorStep = actualMajorStep / 2;
            else
                if (majorValues.Count > 8)
                axis.MajorStep = actualMajorStep * (majorValues.Count / 2);
        }


        void HandleAxisChangedLog(object sender, AxisChangedEventArgs e)
        {
            System.Collections.Generic.IList<double> majorValues;
            System.Collections.Generic.IList<double> labmajorValues;
            System.Collections.Generic.IList<double> minorValues;

            double actualMajorStep;
            var axis = sender as LogarithmicAxis;

            switch (e.ChangeType)
            {
                case AxisChangeTypes.Reset:
                    axis.GetTickValues(out majorValues, out labmajorValues, out minorValues);
                    actualMajorStep = axis.ActualMajorStep;
                    
                    if (majorValues.Count < 4)
                        axis.MajorStep = actualMajorStep / 100.0f;
                    else
                        if (majorValues.Count > 8)
                            axis.MajorStep = actualMajorStep * 100.0f;

                    break;
                case AxisChangeTypes.Zoom:
                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = 1.0;
                    var xAxisMin = axis.ActualMinimum;
                    var xAxisMax = axis.ActualMaximum;
                    actualMajorStep = axis.ActualMajorStep;

                    axis.GetTickValues(out majorValues, out labmajorValues, out minorValues);
                    //double diff = minorValues[2] - minorValues[1];

                    double actminorStep = axis.ActualMinorStep;
                    
                    if (majorValues.Count < 4)
                        axis.MajorStep = actualMajorStep / 10.0f;
                    else
                        if (majorValues.Count > 8)
                            axis.MajorStep = actualMajorStep * 10.0f;
                    

                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = (xAxisMax - xAxisMin) / 5.0;// / 2.0f;//
                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = newStep;// / 2.0f;//


                    break;
            }
        }



        void HandleAxisChanged(object sender, AxisChangedEventArgs e)
        {
            System.Collections.Generic.IList<double> majorValues;
            System.Collections.Generic.IList<double> labmajorValues;
            System.Collections.Generic.IList<double> minorValues;

            double actualMajorStep;
            var axis = sender as LinearAxis;

            switch (e.ChangeType)
            {
                
                case AxisChangeTypes.Reset:
                    //Rescale(axis);
                    /*
                    axis.GetTickValues(out majorValues, out labmajorValues, out minorValues);
                    actualMajorStep = axis.ActualMajorStep;

                    if (majorValues.Count < 4)
                        axis.MajorStep = actualMajorStep / 2;
                                        else
                        if (majorValues.Count > 8)
                            axis.MajorStep = actualMajorStep * (majorValues.Count / 4);
                    */

                    break;
                case AxisChangeTypes.Pan:
                case AxisChangeTypes.Zoom:
                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = 1.0;
                    var xAxisMin = axis.ActualMinimum;
                    var xAxisMax = axis.ActualMaximum;
                    actualMajorStep = axis.ActualMajorStep;

                    axis.GetTickValues(out majorValues, out labmajorValues, out minorValues);
                   // double diff = minorValues[2] - minorValues[1];
                                        
                    double actminorStep = axis.ActualMinorStep;

                    if (majorValues.Count < 4)
                        axis.MajorStep = actualMajorStep/2;
                    else
                        if (majorValues.Count > 8)
                            axis.MajorStep = actualMajorStep * 2;


                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = (xAxisMax - xAxisMin) / 5.0;// / 2.0f;//
                    //((OxyPlot.Axes.LinearAxis)sender).MajorStep = newStep;// / 2.0f;//


                    break;
            }
        }

        private void UserControl_ContextMenuClosing(object sender, ContextMenuEventArgs e)
        {
            aTimer.Enabled = false;
            plotView.DataContext = null;
            plotView.Model = null;
        }
        public bool ActivateSensor(int _samplingRate, int _duration, SensorDownloadData _sensorRecordModel)
        {
            bool lockTaken = false;
            try
            {
                Monitor.TryEnter(isBusy, timeout, ref lockTaken);
                if (lockTaken)
                {

                    SamplingRate = _samplingRate;

                    if (!fft)
                        FileSamples = _samplingRate * _duration;
                    else
                        FileSamples = (12291 / 3);   /// catch!!!!

                    DataContext = _sensorRecordModel;

                    InitBuffers();
                    InitPlot();
                    StartTimer();

                }
                else
                {
                    return false;
                }
            }
            finally
            {
                if (lockTaken)
                {
                    Monitor.Exit(isBusy);
                }
            }

            return true;
        }

        private void ckbEnable_Checked(object sender, RoutedEventArgs e)
        {
            //StartTimer();
            mapMolecuBuffer();
            SD.UpdateVisual = true;
        }

        private void ckbEnable_Unchecked(object sender, RoutedEventArgs e)
        {
            bool StopTimerOld = StopTimer;
            StopTimer = true;
            SD.UpdateVisual = false;
            // should wait here until timer stop
            //StopTheTimer();
            bool lockTaken = false;
            try
            {
                Monitor.TryEnter(isBusy, timeout, ref lockTaken);
                if (lockTaken)
                {
                    zeroBuffer();
                }
            }
            finally
            {
                if (lockTaken)
                {
                    Monitor.Exit(isBusy);
                }
            }

            StopTimer = StopTimerOld;
        }
    }


}
