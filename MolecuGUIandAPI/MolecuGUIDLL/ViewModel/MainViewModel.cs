using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using MolekuGUIDLL.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MolekuGUIDLL.ViewModel
{
    /// <summary>
    /// This class contains properties that the main View can data bind to.
    /// <para>
    /// Use the <strong>mvvminpc</strong> snippet to add bindable properties to this ViewModel.
    /// </para>
    /// <para>
    /// You can also use Blend to data bind with the tool's support.
    /// </para>
    /// <para>
    /// See http://www.galasoft.ch/mvvm
    /// </para>
    /// </summary>
    /// 
    public class MainViewModel : ViewModelBase
    {

        private ObservableCollection<string> logMessageList;
        private ObservableCollection<SensorHW> sensorHWList;
        private ObservableCollection<RecordingsEntity> recordingsList;
        //private ObservableCollection<Sandbox> sandboxMode;



        private MeasurementData measurementDataObj;

        // not used
        private SensorHW selectedSensorHW;
        //private ObservableCollection<SensorHW> sensorHWListEnabled;
        //
        public Molecu MCDC = new Molecu();

        public string AppVersion
        {
            get
            {
                var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return version != null ? $"v{version.Major}.{version.Minor}.{version.Build}" : "v?";
            }
        }
        
        
        /// <summary>
        /// Initializes a new instance of the MainViewModel class.
        /// </summary>
        public MainViewModel()
        {
            if (IsInDesignMode)
            {
                // Code runs in Blend --> create design time data.
            }
            else
            {
                // Code runs "for real"
                Init();
                
            }            
        }

        Status _molecuStatus = Status.ST_None;
        public Status MolecuStatus
        {
            get
            {
                _molecuStatus = MCDC.AppState;
                return _molecuStatus;
            }

            set
            {
                Set<Status>(() => this.MolecuStatus, ref _molecuStatus, value);
                RaisePropertyChanged("MolecuStatus");
            }
        }

        int _recording_elapsed = 0;
        public int RecordingElapsed
        {
            get => _recording_elapsed;
            set
            {
                Set<int>(() => this.RecordingElapsed, ref _recording_elapsed, value);
                RaisePropertyChanged("RecordingElapsed");
            }
        }

        private CommStatusValues _commUsartStatus = CommStatusValues.COMM_Disconnected;
        private CommStatusValues _commUdpStatus = CommStatusValues.COMM_Disconnected;

        string _molecuErrorMessage = "Idle";
        public String MolecuErrorMessage
        {
            get => _molecuErrorMessage;
            set
            {
                Set<String>(() => this.MolecuErrorMessage, ref _molecuErrorMessage, value);
                RaisePropertyChanged("MolecuErrorMessage");
            }
        }

        public CommStatusValues CommUsartStatus
        {
            get => _commUsartStatus;
            set
            {
                Set<CommStatusValues>(() => this.CommUsartStatus, ref _commUsartStatus, value);
                RaisePropertyChanged("CommUsartStatus");
            }
        }
        

        public CommStatusValues CommUdpStatus
        {
            get => _commUdpStatus;
            set
            {
                Set<CommStatusValues>(() => this.CommUdpStatus, ref _commUdpStatus, value);
                RaisePropertyChanged("CommUdpStatus");
            }
        }

        public ObservableCollection<string> LogMessageList
        {
            get
            {
                return logMessageList;
            }

        }

        public ObservableCollection<SensorHW> SensorHWList
        {
            get
            {
                return sensorHWList;
            }

            set
            {
                sensorHWList = value;
                RaisePropertyChanged("SensorHWList");
            }
        }



        public ObservableCollection<RecordingsEntity> RecordingsList
        {
            get
            {
                return recordingsList;
            }

            set
            {
                recordingsList = value;
                RaisePropertyChanged("RecordingsList");
            }
        }



        /*
                public ObservableCollection<SensorHW> SensorHWListEnabled
                {
                    get
                    {
                        return sensorHWListEnabled;
                    }

                    set
                    {
                        sensorHWListEnabled = value;
                        RaisePropertyChanged("SensorHWListEnabled");
                    }
                }
        */
        public SensorHW SelectedSensorHW
        {
            get
            {
                return selectedSensorHW;
            }
            set
            {
                selectedSensorHW = value;
                RaisePropertyChanged("SelectedSensorHW");
            }
        }


        public MeasurementData MeasurementDataObj
        {
            get
            {
                return measurementDataObj;
            }
            set
            {
                measurementDataObj = value;
                RaisePropertyChanged("MeasurementDataObj");
            }
        }

        bool Init()
        {
            measurementDataObj = new MeasurementData { SelectedRecLen = 20, SelectedSampleRate = 2048};
            sensorHWList = new ObservableCollection<SensorHW>();
            recordingsList = new ObservableCollection<RecordingsEntity>();

            Molecu.AutoRoute = true;
            // Auto-detect FTDI device (VID_0403&PID_6015) or use settings default
            int comPort = FtdiDeviceDetector.GetAutoDetectedComPort(Properties.Settings.Default.COMPort);
            MCDC.Init(comPort, false);
            MCDC.RecordsDBRefresh();
            
            measurementDataObj._MCDC = MCDC;
            measurementDataObj.SelectedSampleRate = 4096;
            measurementDataObj.SelectedRecLen = 10;


            int i = 0;
            foreach (MolecuSensor s in MCDC.Sensors){


                sensorHWList.Add(new SensorHW
                {
                    _MCDC = MCDC,
                    Id = i,
                    Sensitivity = s.Sensitivity,
                    RefChannel = s.SensorID,
                    Frequency = s.Frequency,
                    BatteryLevel = s.housekeepingMemory.BatteryLevel,
                    MemoryRemaining = s.housekeepingMemory.MemoryRemaining,
                    BatteryVoltage = s.housekeepingMemory.BatteryVoltage,
                    Temperature = s.housekeepingMemory.Temperature,

                    //                    Orientation = s.Orientation,
                    //                    Label = s.Label,
                    //                    Node = s.Node, //+ s.Frequency.ToString(),
                    //                    Type = s.Type,

                    SensorID = s.SensorID,
                    IsEnabled = s.Enabled,
                    SX = s.housekeepingMemory.SX,
                    SY = s.housekeepingMemory.SY,
                    SZ = s.housekeepingMemory.SZ,
                    FlashSize = s.housekeepingMemory.FlashSize
                });
                i++;
            }

            logMessageList = new ObservableCollection<string>();
            logMessageList.Add("MVVM Initialized");

            return true;
        }

        private ObservableCollection<DropdownItem> _sensorTypesCollection = new ObservableCollection<DropdownItem>()
        {
            new DropdownItem { Value = 1, Content = "BK15" },
            new DropdownItem { Value = 2, Content = "BK17" }
        };

        public ObservableCollection<DropdownItem> SensorTypesCollection
        {
            get { return _sensorTypesCollection; }
            set {
                _sensorTypesCollection = value;
                RaisePropertyChanged("SensorTypesCollection");
            }
        }

        public class DropdownItem
        {
            public int Value { get; set; }
            public string Content { get; set; }
        }

        public int _wizType;

        public int WizType
        {
            get => _wizType;
            set
            {
                Set<int>(() => this.WizType, ref _wizType, value);
                this.RaisePropertyChanged(() => WizType);
            }
        }

        private RecordingsEntity selectedEntry;

        public RecordingsEntity SelectedEntry { 
            get => selectedEntry; 
            set => Set(ref selectedEntry, value); 
        }

        public ObservableCollection<KeyValuePair<int, string>> sensorsList = new ObservableCollection<KeyValuePair<int, string>>()
        {
            new KeyValuePair<int, string> (3, "3 s"),
            new KeyValuePair<int, string> (5, "5 s"),
        };

       

        public ObservableCollection<KeyValuePair<int, string>> SensorsList
        {
            get => sensorsList;
            set
            {
                sensorsList = value;
                RaisePropertyChanged("SensorsList");
            }
        }

        public ObservableCollection<KeyValuePair<bool, string>> developermode = new ObservableCollection<KeyValuePair<bool, string>>()
        {
            new KeyValuePair<bool, string> (true, "on"),
            new KeyValuePair<bool, string> (false, "off"),
        };

        public ObservableCollection<KeyValuePair<bool, string>> developer
        {
            get => developermode;
            set
            {
                developermode = value;
                RaisePropertyChanged("developermode");
            }
        }


        int selectedDownloadSensor;
        public int SelectedDownloadSensor
        {
            get
            {
                return selectedDownloadSensor;
            }

            set
            {
                Set<int>(() => this.SelectedDownloadSensor, ref selectedDownloadSensor, value);
                RaisePropertyChanged("SelectedDownloadSensor");
            }
        }

        int selectedRefreshRate = 1000;

        public ObservableCollection<KeyValuePair<int, string>> refreshRatesList = new ObservableCollection<KeyValuePair<int, string>>()
        {
            new KeyValuePair<int, string> (200, "0.2 s"),
            new KeyValuePair<int, string> (500, "0.5 s"),
            new KeyValuePair<int, string> (1000, "1 s"),
            new KeyValuePair<int, string> (2000, "2 s"),
            new KeyValuePair<int, string> (4000, "4 s"),
            new KeyValuePair<int, string> (8000, "8 s"),
        };
        

        public ObservableCollection<KeyValuePair<int, string>> RefreshRatesList
        {
            get => refreshRatesList;
            set
            {
                refreshRatesList = value;
                RaisePropertyChanged("RefreshRatesList");
            }
        }

        public int SelectedRefreshRate
        {
            get
            {
                selectedRefreshRate = Properties.Settings.Default.VisualRefresh;
                return selectedRefreshRate;
            }

            set
            {
                Properties.Settings.Default.VisualRefresh = value;
                Properties.Settings.Default.Save();

                Set<int>(() => this.SelectedRefreshRate, ref selectedRefreshRate, value);
                RaisePropertyChanged("SelectedRefreshRate");
            }
        }


    }



}