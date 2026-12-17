using MolecuAPINetStd.db;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Timers;
using static MolecuAPINetStd.AppStateMachine;

namespace MolecuAPINetStd
{

    
    public enum Status { ST_None = 0, ST_Busy = 1, ST_Active = 2, ST_Downloading = 3, ST_Setting = 4, ST_Armed = 5, ST_Running = 6, ST_Error = 7, ST_RealTime=8 }
    public enum SensorStatus { ST_None = 0, ST_Busy = 1, ST_Active = 2, ST_Configured = 3, ST_Error = 4 }
    public enum InitMasterMode { IMMPostPing = 1, IMMNoPostPing = 0 }
    public enum ExportGraphType { GT_RECORD = 2, GT_REALTIME = 1, GT_FFT = 3}
    public enum TestMode { TT_RECORD = 1, TT_REALTIME = 2, TT_PTRH = 3}
    public enum ErrorCodesMaster
    {
        Success = 0,
        CommandError = -1,
        NotConnected = -2,
        ConfigurationError = -3
    }
    public class MolecuErrorCodes
    {
        private static readonly Dictionary<ErrorCodesMaster, string> errorMessages = new Dictionary<ErrorCodesMaster, string>()
        {
            { ErrorCodesMaster.Success, "Operation completed successfully." },
            { ErrorCodesMaster.CommandError, "Error executing command." },
            { ErrorCodesMaster.NotConnected, "Device is not connected" },
            { ErrorCodesMaster.ConfigurationError, "Failed to load MolecuLib configuration (DataFiles\\*_COMMANDS.txt or cfg\\*.txt not found in the working directory)." }
        };

        public static string GetErrorMessage(int errorCode)
        {
            return errorMessages.ContainsKey((ErrorCodesMaster)errorCode) ? errorMessages[(ErrorCodesMaster)errorCode] : "Unknown error occurred.";
        }
    }

    public class Molecu : IOperationRunnerContext
    {
        public MolecuSensors Sensors = new MolecuSensors();
        public CommStatus CommunicationStatus = new CommStatus(null);

        private static String _errString = "Idle";
        private static int _errCode;

        private static Status _appState = Status.ST_None;
        private static Status _previousAppState = Status.ST_None;

        private static AppStateMachine ASM = new AppStateMachine();
        public MolecuTestConfiguration TestConfiguration = new MolecuTestConfiguration(null);
        
        private SensorDataRepository sensorDataRepository = SensorDataRepository.Instance;

        public static bool AutoRoute = false;

        const String MolecuLibVersion = "MolecuLib V1.08";

        private int _recording_elapsed;
        public int RecordingElapsed
        {
            get => _recording_elapsed;
            set => _recording_elapsed = value;
        }

        public static String getVersion()
        {
            return MolecuLibVersion;
        }
        // Usage

        public int GetRTLastIndexPostFilter(int sensorId)
        {
            return MkDllWrapper.GetRTLastIndexPostFilter(sensorId);
        }

        public bool EaseAllData()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(_previousAppState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(EraseAllDataLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool GetMemory()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this,(successState, errorState, t) =>
            {
                HandleOperationResult(_previousAppState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(GetMemoryLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool StartRealTime()
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_RealTime)
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                // exit on running here since operation continues on timers
                HandleOperationResult(Status.ST_Running, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(LongRunningOperationArmStart, Status.ST_Active, Status.ST_None);

            return true;
        }

        //______ question mode reacord is + arm or not ->  realtime is not armed
        //
        //
        //DO NOT CHANGE TO SETTING MODE IF IN BUSY!!!!!!!!!
        //

        public bool ModeRealTime()
        {
            if (!IsConnected()) return false;

            // ToDO: ST_Setting should be transparrent in this situation
            if ( (AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            TestConfiguration.TestType = TestMode.TT_REALTIME;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(successState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(LongRunningOperationInitRack, Status.ST_RealTime, Status.ST_None);

            return true;
        }

        public bool ModeRecord()
        {
            if (!IsConnected()) return false;

            // ToDO: ST_Setting should be transparrent in this situation
            if ((AppState != Status.ST_RealTime) && (AppState != Status.ST_Setting))
                return false;

            TestConfiguration.TestType = TestMode.TT_RECORD;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {

                HandleOperationResult(Status.ST_Active, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(LongRunningOperationInitFull, Status.ST_Active, Status.ST_None);

            return true;
        }


        public bool GetHouseKeepingInfo()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(_previousAppState, errorState, t);
                return t >= 0;
            });

            _= runner.RunAsync(GetHouseKeepingInfoLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool SyncRecordsDB()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(Status.ST_Active, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(SyncRecordsDBLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool GetMemoryAndHKFull()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(_previousAppState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(GetHKFullLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool DisArm()
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_Armed)
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(successState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(DisarmLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }


        internal int GetMemoryLongOperation(int p)
        {
            int a = 0;
            return MkDllWrapper.GetMemory(a);
        }

        private int GetTestCountAllLongOperation(int p)
        {
            int a = MkDllWrapper.GetTestCountAll(p);
            return a;
        }

        internal int GetHouseKeepingInfoLongOperation(int p)
        {
            int a = 0;
            return MkDllWrapper.GetHouseKeepingInfo(a);
        }
        internal int SyncRecordsDBLongOperation(int p)
        {
            int a = 0;
            // Error management missing here    
            SyncRecordsDBSync();
            return 1;
        }

        internal int GetHKFullLongOperation(int p)
        {
            int a = 0;
            return MkDllWrapper.GetHKFullInfo(a);
        }

        internal int DisarmLongOperation(int p)
        {
            int a = 0;
            return MkDllWrapper.DisArm(a);
        }

        internal int EraseAllDataLongOperation(int p)
        {
            int a = 0;
            return MkDllWrapper.EraseSensorDataAll(a);
        }

        private void HandleOperationResult(Status successState, Status errorState, int t)
        {
            AppState = (t < 0) ? errorState : successState;
        }


        public SortedList<int, RecordSensorData> MeasurementList
        {
            get => sensorDataRepository.getDBMeasurementList();
        }

        public bool RemoveRecordingEntry(int id)
        {
            return sensorDataRepository.DeleteRSDEntry(id);
        }

        public bool UpdateSensorRecordEntry(RecordSensorData recordSensorData)
        { 
            SensorDataRepository sensorDataRepository = SensorDataRepository.InstancePreserve;

            //recordSensorData.TestFileName = TestConfiguration.TestFileName;
            sensorDataRepository.UpdateSensorDataEx(recordSensorData);
        
            return true;
        }

        public void RecordsDBRefresh()
        {
            sensorDataRepository.Refresh();
        }

        public void SyncRecordsDBSync()
        {
            List<int> ListToUpdate = new List<int>();
            // Try to pull all sensorIDs from then sonsor itself
            foreach (KeyValuePair<int, RecordSensorData> sd in MeasurementList)
            {

               // String recStatus = "On Sensor";

                //if ((sd.Value.TestFileName != null) && (sd.Value.TestFileName.Length > 0))
                //    recStatus = "OnDisk";

                RecordSensorData recordEntry = sd.Value;

                // if all of them are erased then skip
                bool allErased = true;

                foreach (RecSensorInfo ri in recordEntry.SensorInfo)
                    if (ri.Status != "Erased") allErased = false;

                // do not try revalidate an erased entry
                if (allErased) continue;

                RefreshTestInfo(MeasurementList[recordEntry.Id],false);
                // Evaluate test info and update the record

                RecordSensorData rd = MeasurementList[recordEntry.Id];

                // prepare the internal sutrucure used for buffer size
                foreach (RecSensorInfo recSensorInfo in recordEntry.SensorInfo)
                {
                    MolecuSensor Sensor = null;
                    Sensor = Sensors.GetBySensorId(recSensorInfo.SensorId);

                    Console.WriteLine(String.Format("SID:{0}, OnSensorData {1} vs RecorEntryData {2} ", Sensor.SensorID, Sensor.measurementTestData.TestNumber, recSensorInfo.TestNumber));
                    String RecStatus = "Valid";
                    if ((Sensor.measurementTestData.TestNumber != recSensorInfo.TestNumber) &&
                        (Sensor.measurementTestData.TestNumber != -1))
                    {
                        RecStatus = "Erased";
                    }

                    // Only update Non - erased statuses
                    if (recSensorInfo.Status != "Erased")
                        recSensorInfo.Status = RecStatus;
                }
                int Id = recordEntry.Id;
                ListToUpdate.Add(Id);
            }

            foreach (int recId in ListToUpdate)
                UpdateSensorRecordEntry(MeasurementList[recId]);
            
        }

        /**
         * We need to implement both explicit and normal memebers due to access. Setter should be accesible from the interface but getter can be public
         */

        public String ErrString
        {
            get => _errString;
            internal set => _errString = value;
        }

        String IOperationRunnerContext.ErrString
        {
            get => _errString;
            set => _errString = value;
        }

        int IOperationRunnerContext.ErrCode
        {
            get => _errCode;
            set => _errCode = value;
        }

        public int ErrCode
        {
            get => _errCode;
            internal set => _errCode = value;
        }

        /// <summary>
        /// True if the native configuration (command templates, test sets, HW config) was loaded by Init().
        /// Device communication must not be started otherwise: the native command builder crashes on empty templates.
        /// </summary>
        public bool ConfigurationLoaded { get; private set; }

        public Status AppState
        {
            get => _appState;
            internal set => _appState = value;
        }

        Status IOperationRunnerContext.AppState
        {
            get => _appState;            
            set => _appState = value;
        }


        CommStatus IOperationRunnerContext.CommunicationStatus
        {
            get
            {
                // evaluate and move states

                if ((CommunicationStatus.UDPStat == CommStatusValues.COMM_Disconnected) ||
                   (CommunicationStatus.USARStat == CommStatusValues.COMM_Disconnected))
                {
                    ErrCode = (int)ErrorCodesMaster.NotConnected;
                    ErrString = MolecuErrorCodes.GetErrorMessage(ErrCode);

                    // Also set the States based on communication status
                    AppState = Status.ST_None;
                    SetSensorsStatus(SensorStatus.ST_None);
                }

                return CommunicationStatus;
            }
        }

        Status IOperationRunnerContext.PreviousAppState
        {
            get => _previousAppState;
            set => _previousAppState = value;
        }

        private Timer aTimer = new Timer();
        private Timer mTimer = new Timer();
        private Timer dTimer = new Timer();
        private Timer rtTimer = new Timer();

        public int ExportDataToDisk(RecordSensorData recordSensorData, ExportGraphType gtype)
        {
            // we need to upadte the current 
            SensorDataRepository sensorDataRepository = SensorDataRepository.Instance;
/*
Mode values: 
#define M_REALTIME					1
#define M_RECORD					2
#define M_FFT						3
*/
            int ret = MkDllWrapper.WriteDataToDisk(recordSensorData.SamplingRate, (int) gtype);
            if (ret > 0)
            {
                if (gtype == ExportGraphType.GT_RECORD)
                {
                    recordSensorData.TestFileName = TestConfiguration.TestFileName;
                    sensorDataRepository.UpdateSensorData(recordSensorData);
                }

                if (gtype == ExportGraphType.GT_FFT)
                {
                    recordSensorData.TestFileNameFFT = TestConfiguration.TestFileName;
                    sensorDataRepository.UpdateSensorDataFFT(recordSensorData);
                }
                
            }

            return ret;
        }

        public int WriteFileDataToDisk(ExportGraphType gtype, int SamplingRate)
        {
            int ret = MkDllWrapper.WriteDataToDisk(SamplingRate, (int)gtype);
            return ret;
        }

        public int ImporttDataFromDisk(RecordSensorData recordSensorData, ExportGraphType gtype)
        {
            // load the filename to the actual TESTInfo struct
            if (gtype == ExportGraphType.GT_RECORD)
                TestConfiguration.TestFileName = recordSensorData.TestFileName;

            if (gtype == ExportGraphType.GT_FFT)
                TestConfiguration.TestFileName = recordSensorData.TestFileNameFFT;

            return MkDllWrapper.ReadDataFromDisk(recordSensorData.SamplingRate * recordSensorData.Duration, (int) gtype);
        }

        public void SaveChannelData()
        {
            // Loading persistent channel info
            SortedList<int, ChannelPersistentInfo> spd = sensorDataRepository.getDBChannelPersistentDataList();

            ChannelPersistentInfo cp;
            foreach (MolecuSensor sensor in Sensors)
            {
                // if record not already persisted create entry at startup
                if (spd.TryGetValue(sensor.Index, out cp))
                {
                    //cp = new ChannelPersistentInfo();
                    cp.BatteryLevel = sensor.housekeepingMemory.BatteryLevel;
                    cp.BatteryVoltage = sensor.housekeepingMemory.BatteryVoltage;
                    cp.battRechargeCount = sensor.housekeepingMemory.BatteryRechargeCount;
                    cp.Enabled = sensor.Enabled;
                    cp.MemoryRemaining = sensor.housekeepingMemory.MemoryRemaining;
                    cp.SerialNumber = sensor.housekeepingMemory.SerialNumber;
                    //cp.Id = sensor.Index;
                    cp.Sx = sensor.housekeepingMemory.SX;
                    cp.Sy = sensor.housekeepingMemory.SY;
                    cp.Sz = sensor.housekeepingMemory.SZ;
                    cp.Temperature = sensor.housekeepingMemory.Temperature;

                    cp.Label = sensor.Label;
                    cp.Node = sensor.Node;
                    cp.Orientation = sensor.Orientation;
                    cp.Type = sensor.Type;

                    cp.SensorID = sensor.SensorID;

                    sensorDataRepository.UpdateChannleData(cp);

                }
                else
                {
                    cp = new ChannelPersistentInfo();
                    cp.BatteryLevel = sensor.housekeepingMemory.BatteryLevel;
                    cp.BatteryVoltage = sensor.housekeepingMemory.BatteryVoltage;
                    cp.battRechargeCount = sensor.housekeepingMemory.BatteryRechargeCount;
                    cp.Enabled = sensor.Enabled;
                    cp.Label = sensor.Label;
                    cp.MemoryRemaining = sensor.housekeepingMemory.MemoryRemaining;
                    cp.Node = sensor.Node;
                    cp.Orientation = sensor.Orientation;
                    cp.SerialNumber = sensor.housekeepingMemory.SerialNumber;
                    cp.Sid = sensor.Index;
                    cp.Sx = sensor.housekeepingMemory.SX;
                    cp.Sy = sensor.housekeepingMemory.SY;
                    cp.Sz = sensor.housekeepingMemory.SZ;
                    cp.Temperature = sensor.housekeepingMemory.Temperature;
                    cp.Type = sensor.Type;
                    cp.SensorID = sensor.SensorID;

                    sensorDataRepository.InsertChannelData(cp);
                }
            }
            sensorDataRepository.Refresh();

        }

        public void Init(int port, bool autoconnect)
        {
            
            int ret = MkDllWrapper.ReadConfiguration();
            ConfigurationLoaded = ret > 0;
            ErrCode = (int)(ConfigurationLoaded ? ErrorCodesMaster.Success : ErrorCodesMaster.ConfigurationError);
            _errString = MolecuErrorCodes.GetErrorMessage(ErrCode);
            
            ASM.Init();
            this.CommunicationStatus.ctx = this;
            sensorDataRepository.Refresh();
            // Loading persistent channel info
            SortedList<int, ChannelPersistentInfo> spd = sensorDataRepository.getDBChannelPersistentDataList();
            TestConfiguration.SetMolecuInstance(this);
            ChannelPersistentInfo cp;
            foreach (MolecuSensor sensor in Sensors)
            {
                // if record not already persisted create entry at startup
                if (spd.TryGetValue(sensor.Index,out cp))
                {
                    sensor.housekeepingMemory.BatteryLevel = cp.BatteryLevel;
                    sensor.housekeepingMemory.BatteryVoltage = cp.BatteryVoltage;
                    sensor.housekeepingMemory.BatteryRechargeCount = cp.battRechargeCount;
                    sensor.Enabled = cp.Enabled;
                    sensor.housekeepingMemory.MemoryRemaining = cp.MemoryRemaining;

                    sensor.Label = cp.Label;
                    sensor.Node = cp.Node;
                    sensor.Type = cp.Type;
                    sensor.Orientation = cp.Orientation;
                    sensor.housekeepingMemory.SerialNumber = cp.SerialNumber;
                    ///sensor.id = cp.Sid;
                    sensor.housekeepingMemory.SX = cp.Sx;
                    sensor.housekeepingMemory.SY = cp.Sy;
                    sensor.housekeepingMemory.SZ = cp.Sz;
                    sensor.housekeepingMemory.Temperature = cp.Temperature;

                    if (sensor.SensorID != (int)cp.SensorID)
                    {
                        cp.SensorID = sensor.SensorID;
                        sensor.Enabled = true;
                    }
                }
                else
                {
                    sensor.Enabled = true;
                    cp = new ChannelPersistentInfo();
                    cp.BatteryLevel = sensor.housekeepingMemory.BatteryLevel;
                    cp.BatteryVoltage = sensor.housekeepingMemory.BatteryVoltage;
                    cp.battRechargeCount = sensor.housekeepingMemory.BatteryRechargeCount;
                    cp.Enabled = sensor.Enabled;
                    cp.Label = sensor.Label;
                    cp.MemoryRemaining = sensor.housekeepingMemory.MemoryRemaining;
                    cp.Node = sensor.Node;
                    cp.Orientation = sensor.Orientation;
                    cp.SerialNumber = sensor.housekeepingMemory.SerialNumber;
                    cp.Sid = sensor.Index;
                    cp.Sx = sensor.housekeepingMemory.SX;
                    cp.Sy = sensor.housekeepingMemory.SY;
                    cp.Sz = sensor.housekeepingMemory.SZ;
                    cp.Temperature = sensor.housekeepingMemory.Temperature;
                    cp.Type = sensor.Type;
                    cp.SensorID = sensor.SensorID;
                    
                    sensorDataRepository.InsertChannelData(cp);
                }
            }            

            mTimer.Enabled = false;
            mTimer.Elapsed += new ElapsedEventHandler(OnMeasureTimedEvent);

            aTimer.Enabled = false;
            aTimer.Elapsed += new ElapsedEventHandler(OnActivateTimedEvent);

            dTimer.Enabled = false;
            dTimer.Elapsed += new ElapsedEventHandler(OnDownloadTimedEvent);

            rtTimer.Enabled = false;
            rtTimer.Elapsed += new ElapsedEventHandler(OnMeasureRTTimedEvent);

            if (autoconnect)
                InitDevice(port);
            
        }
        public void EndSession()
        {
            MkDllWrapper.EndSession();
        }

        /// <summary>
        /// Initializes device communication. Returns the native InitDeviceComm result code,
        /// or ErrorCodesMaster.ConfigurationError if Init() could not load the configuration.
        /// </summary>
        public int InitDevice(int comPort)
        {
            if (!ConfigurationLoaded)
            {
                ErrCode = (int)ErrorCodesMaster.ConfigurationError;
                _errString = MolecuErrorCodes.GetErrorMessage(ErrCode);
                return ErrCode;
            }
            return MkDllWrapper.InitDeviceComm(comPort);
        }

        public void CloseDevice()
        {
            int a = MkDllWrapper.CloseDeviceComm(0);
        }

        public bool ResetRackEx(InitMasterMode mode)
        {
            if (!IsConnected()) return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationResetRack(mode);
            return true;
        }


        public IntPtr GetRecordBuffer(int sensorId)
        {
            return MkDllWrapper.GetRecordBuffer(sensorId);
        }

        public IntPtr GetRecordFFTBuffer(int sensorId)
        {
            return MkDllWrapper.GetRecordFFTBuffer(sensorId);
        }

        /**
         * This should not be used see ActivateSensors
         */
        public bool WakeUp()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationWakeUp();

            return true;
        }

        public bool RefreshTestInfo(RecordSensorData recordSensorData, bool fft)
        {
            int ret;
            if (!IsConnected()) return false;

            _previousAppState = _appState;
            
            AppState = Status.ST_Busy;
            // Make preparation
            foreach (RecSensorInfo recSensorInfo in recordSensorData.SensorInfo)
            {
                if ((ret = MkDllWrapper.ConfigureSensorRF(recSensorInfo.SensorId)) != 1)
                {
                    _errCode = (int)ErrorCodesMaster.CommandError;
                    _errString = MolecuErrorCodes.GetErrorMessage(_errCode);
                    continue;
                }

                int testNumber = fft ? recSensorInfo.FFTTestNumber : recSensorInfo.TestNumber;

                if ((ret = MkDllWrapper.GlbSetTestNumber(recSensorInfo.SensorId, testNumber)) != 1)
                {
                    _errCode = (int)ErrorCodesMaster.CommandError;
                    _errString = MolecuErrorCodes.GetErrorMessage(_errCode);
                    continue;
                }

                if ((ret = MkDllWrapper.GetTestInfo(recSensorInfo.SensorId)) != 1)
                {
                    _errCode = (int)ErrorCodesMaster.CommandError;
                    _errString = MolecuErrorCodes.GetErrorMessage(_errCode);
                    continue;
                }

            }

            AppState = _previousAppState;
            return true;
        }


        public bool Arm()
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_Active)
                return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationArm();
            return true;
        }


        // This is used for realtime

        private bool Download(RecordSensorData recordSensorData, bool fft)
        {
            _previousAppState = _appState;         
            AppState = Status.ST_Downloading;
            MkDllWrapper.SetSensorAppStateTemplateEx((int)SensorStatus.ST_Busy, 1);
            AsyncOperationDownload(recordSensorData, fft);

            return true;
        }

        public bool StartDownload(RecordSensorData recordSensorData, bool fft)
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_Active)
                return false;

            RecordingElapsed = 0;

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                // if sensor not in proper state abort measurement
                if (Sensors[i].Status != SensorStatus.ST_Configured)
                {
                    ASM.SetNoOp(i);
                    continue;
                }
                else
                {
                    bool found = false;
                    foreach (RecSensorInfo recSensorInfo in recordSensorData.SensorInfo)
                    {
                        if (recSensorInfo.SensorId == Sensors[i].SensorID) found = true;
                    }
                    if (!found) ASM.SetNoOp(i);
                }
            }

            foreach (RecSensorInfo recSensorInfo in recordSensorData.SensorInfo)
            {
                MolecuSensor sensor = Sensors.GetBySensorId(recSensorInfo.SensorId);
                if ((sensor == null) || (!sensor.Enabled)) continue;

                // This is not working
                Sensors.GetBySensorId(recSensorInfo.SensorId).Status = SensorStatus.ST_Busy;
                int id = Sensors.GetBySensorId(recSensorInfo.SensorId).id;
                ASM.StateGetTest(recSensorInfo.SensorId);
                ASM.masterState.state = (int)MasterStates.MASTER_IDLE;
                ASM.masterState.state_time_elapsed = 0;
                ASM.AppStateDownloadFFT(Sensors.GetBySensorId(recSensorInfo.SensorId).id);
            }
            MkDllWrapper.SetSensorAppStateTemplateEx((int)SensorStatus.ST_Busy, 1);

            ASM.aTimer = dTimer;

            dTimer.AutoReset = true;
            dTimer.Interval = 1000; // take care this is counter
            dTimer.Enabled = false;
            AppState = Status.ST_Busy;
            
            Download(recordSensorData, fft);
            //System.Threading.Thread.Sleep(10000);

            dTimer.Enabled = true;

            return true;
        }


        public bool StartCorrection(RecordSensorData recordSensorData)
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_Active)
                return false;

            RecordingElapsed = 0;

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                // if sensor not in proper state abort measurement
                if (Sensors[i].Status != SensorStatus.ST_Configured)
                {
                    ASM.SetNoOp(i);
                    continue;
                }
            }


            foreach (RecSensorInfo recSensorInfo in recordSensorData.SensorInfo)
            {
                MolecuSensor sensor = Sensors.GetBySensorId(recSensorInfo.SensorId);
                if ((sensor == null) || (!sensor.Enabled)) continue;

                // this is not working!!!!
                Sensors.GetBySensorId(recSensorInfo.SensorId).Status = SensorStatus.ST_Busy;
                int id = Sensors.GetBySensorId(recSensorInfo.SensorId).id;
                ASM.StateCorrectTest(recSensorInfo.SensorId);
                ASM.masterState.state = (int)MasterStates.MASTER_IDLE;
                ASM.masterState.state_time_elapsed = 0;
                ASM.AppStateDownloadFFT(Sensors.GetBySensorId(recSensorInfo.SensorId).id);
            }

            MkDllWrapper.SetSensorAppStateTemplateEx((int)SensorStatus.ST_Busy, 1);
            ASM.aTimer = dTimer;

            dTimer.AutoReset = true;
            dTimer.Interval = 1000; // take care this si counter
            dTimer.Enabled = false;

            AppState = Status.ST_Downloading;
            dTimer.Enabled = true;

            return true;
        }

        /**
         *  Should not be used. Use only the long operation.
         * */
        public bool Measure()
        {
            if (!IsConnected()) return false;

            if (AppState != Status.ST_Armed)
                return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationMeasure();

            return true;

        }


        public bool GetTestCountAll()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            var runner = new OperationRunner(this, (successState, errorState, t) =>
            {
                HandleOperationResult(_previousAppState, errorState, t);
                return t >= 0;
            });

            _ = runner.RunAsync(GetTestCountAllLongOperation, Status.ST_Active, Status.ST_None);

            return true;
        }

        public bool PingAll()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationPingAll();

            return true;
        }

        public bool InitSensors()
        {
            if (!IsConnected()) return false;

            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            _previousAppState = _appState;
            AppState = Status.ST_Busy;
            AsyncOperationInitSensors();

            return true;
        }

        /* this is triggering automatic states commutations
         * Master
         * Sensors :
         *  Active -> Configured
         */
        public void ExecAutomaticRoutings()
        {
            int ret = 0;
            Console.WriteLine("AUTORouting Process");
            switch (AppState)
            {
                // additional state commutations
                case Status.ST_Active:
                    for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                    {
                        // evaluate only active sensors
                        if (!Sensors[i].Enabled) continue;

                        switch (Sensors[i].Status)
                        {
                            case SensorStatus.ST_Active:
                                Console.WriteLine("AUTO Routing Config for " + Sensors[i].SensorID);
                                MkDllWrapper.ConfigureSensor(Sensors[i].SensorID);
                                break;
                        }
         
                    }

                    break;

                // do nothing
                default:
                    break;
            }
        }


        private int LongRunningOperationResetRack(int mode)
        {
            int a = MkDllWrapper.ResetRack(mode);
            return a;
        }

        private int LongRunningOperationWakeUp(int p)
        {
            int a = MkDllWrapper.WakeUp(p);
            return a;
        }

        private int LongRunningOperationArm(int p)
        {
            int a = MkDllWrapper.ArmEx(p);
            return a;
        }


        /*
         * Only used for moving in realtime 
         */          
        private int LongRunningOperationArmStart(int p)
        {
            MkDllWrapper.ResetRecordBuffer(0);
            int a = MkDllWrapper.Arm(p);
            // wait a bit here , we are on a running thread
            AppState = Status.ST_Armed;
            System.Threading.Thread.Sleep(4000);

            if (a >= 0)
            {                
                // using the same state machine as for record
                bool ret = StartMeasurementRealTime();
                if (!ret) return -1;
            }

            return a;
        }


        private int LongRunningOperationDownload(RecordSensorData recordSensorData, bool fft)
        {

            // Make preparation
            foreach (RecSensorInfo recSensorInfo in recordSensorData.SensorInfo)
            {
                MolecuSensor sensor = Sensors.GetBySensorId(recSensorInfo.SensorId);
                if ((sensor==null) || (!sensor.Enabled)) continue;
                int testNumber = fft ? recSensorInfo.FFTTestNumber : recSensorInfo.TestNumber;
                MkDllWrapper.GlbSetTestNumber(recSensorInfo.SensorId, testNumber);
            }

            int ret = 0;
            ret = MkDllWrapper.DownloadAuto(0);

            return ret;
        }

        private int LongRunningOperationMeasure(int p)
        {
            int a = MkDllWrapper.Measure(p);
            return a;
        }

        private int LongRunningOperationPingAll(int p)
        {
            int a = MkDllWrapper.PingAll(p);
            return a;
        }

        private int LongRunningOperationInitSensors(int p)
        {
            int a = MkDllWrapper.InitSensors(p);
            return a;
        }

        private int LongRunningOperationInitFull(int p)
        {
            int a = MkDllWrapper.ResetRack((int)InitMasterMode.IMMNoPostPing);
            if (a < 0) return a;

            a = MkDllWrapper.InitSensors(p);
            return a;
        }

        private int LongRunningOperationInitRack(int p)
        {
            int a = MkDllWrapper.InitRack((int)InitMasterMode.IMMNoPostPing);
            if (a < 0) return a;

            a = MkDllWrapper.InitSensors(p);
            return a;
        }

        public async void AsyncOperationResetRack(InitMasterMode mode)
        {            
            int t = await Task.Run(() => LongRunningOperationResetRack((int) mode));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int) ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = Status.ST_Active;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);
            }

            if (AutoRoute)
                ExecAutomaticRoutings();
        }

        public async void AsyncOperationWakeUp()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationWakeUp(p));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = Status.ST_Active;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);

            }
        }

        public async void AsyncOperationArm()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationArm(p));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = Status.ST_Armed;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);

            }
        }

        public async void AsyncOperationDownload(RecordSensorData recordSensorData, bool fft)
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationDownload(recordSensorData, fft));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);
            }
        }

        public async void AsyncOperationMeasure()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationMeasure(p));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = Status.ST_Active;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);

            }
        }

        public async void AsyncOperationPingAll()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationPingAll(p));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = _previousAppState;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);
            }

            if (AutoRoute)
                ExecAutomaticRoutings();
        }

        public async void AsyncOperationInitSensors()
        {
            short p = 101;
            int t = await Task.Run(() => LongRunningOperationInitSensors(p));

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
            }
            else
            {
                AppState = Status.ST_Active; // _previousAppState;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);

            }
        }

        /* ToDO: Make async call;
         *
         */
        public bool ActivateSensors()
        {
            if (!IsConnected()) return false;

            // We need the master active for this
            if ((AppState != Status.ST_Active) && (AppState != Status.ST_Setting))
                return false;

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;
                ASM.AppStateActivate(i);
            }

            ASM.aTimer = aTimer;                        
            aTimer.Interval = 1000; // take care this si counter
            aTimer.AutoReset = true;
            aTimer.Enabled = false;
            AppState = Status.ST_Busy;
            
            int t = MkDllWrapper.WakeUp(0);
            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
                return false;
            }
            else
            {
                AppState = Status.ST_Busy;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);

            }

            aTimer.Enabled = true;

            return true;
        }

        private void OnActivateTimedEvent(object source, ElapsedEventArgs e)
        {
            aTimer.Enabled = false;
            ASM.callcommand_ActivateTimer(Sensors, ref _appState);
            aTimer.Enabled = true;
        }

        /**
         * To DO maybe make this also async fully
         */
        public bool StartMeasurement()
        {
            if (!IsConnected()) return false;

            // Do not allow but in ST_ACTIVE
            if (AppState != Status.ST_Armed) return false;

            RecordingElapsed = 0;            
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                // if sensor not in proper state abort measurement
                if (Sensors[i].Status != SensorStatus.ST_Configured)
                {
                    ASM.SetNoOp(i);
                    continue;
                }

                ASM.AppStateMeasure(i);
            }
            //RecordingElapsed++;

            ASM.aTimer = mTimer;
            mTimer.AutoReset = true;
            mTimer.Interval = 1000; // take care this si counter
            mTimer.Enabled = false;
            AppState = Status.ST_Busy;
            int t = MkDllWrapper.Measure(0);

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
                return false;
            }
            else
            {
                AppState = Status.ST_Running;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);
                MkDllWrapper.SetSensorAppStateTemplateEx((int)SensorStatus.ST_Busy, 1);
            }

            mTimer.Enabled = true;
            // This is to compensate some of the time spent sending commands to sensors
            RecordingElapsed++;
            return true;
        }

        /**
         * To DO maybe make this also async fully
         */
        public bool StartMeasurementRealTime()
        {
            if (!IsConnected()) return false;

            // Do not allow but in ST_ACTIVE
            if (AppState != Status.ST_Armed) return false;

            RecordingElapsed = 0;
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                // if sensor not in proper state abort measurement
                if (Sensors[i].Status != SensorStatus.ST_Configured)
                {
                    ASM.SetNoOp(i);
                    continue;
                }

                ASM.AppStateMeasure(i);
            }
            //RecordingElapsed++;

            ASM.aTimer = rtTimer;
            rtTimer.AutoReset = true;
            rtTimer.Interval = 1000; // take care this si counter
            rtTimer.Enabled = false;
            AppState = Status.ST_Busy;
            int t = MkDllWrapper.Measure(0);

            if (t < 0)
            {
                AppState = Status.ST_None;
                // need to get more info for error
                ErrCode = (int)ErrorCodesMaster.CommandError;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.CommandError);
                return false;
            }
            else
            {
                AppState = Status.ST_Running;
                ErrCode = (int)ErrorCodesMaster.Success;
                _errString = MolecuErrorCodes.GetErrorMessage((int)ErrorCodesMaster.Success);
                MkDllWrapper.SetSensorAppStateTemplateEx((int)SensorStatus.ST_Busy, 1);
            }

            rtTimer.Enabled = true;
            // This is to compensate some of the time spent sending commands to sensors
            RecordingElapsed++;
            return true;
        }

        private void OnMeasureTimedEvent(object source, ElapsedEventArgs e)
        {
            mTimer.Enabled = false;
            ASM.callcommand_MeasurementTimer(Sensors, TestConfiguration, ref _appState, ref _recording_elapsed);
            mTimer.Enabled = true;
        }

        private void OnMeasureRTTimedEvent(object source, ElapsedEventArgs e)
        {
            rtTimer.Enabled = false;
            ASM.callcommand_MeasurementRTTimer(Sensors, TestConfiguration, ref _appState, ref _recording_elapsed);
            rtTimer.Enabled = true;
        }

        private void OnDownloadTimedEvent(object source, ElapsedEventArgs e)
        {
            dTimer.Enabled = false;
            ASM.callcommand_DownloadTimer(Sensors, ref _appState);
            dTimer.Enabled = true;
        }

        private bool IsConnected()
        {
            if ((CommunicationStatus.UDPStat == CommStatusValues.COMM_Disconnected) ||
                (CommunicationStatus.USARStat == CommStatusValues.COMM_Disconnected))
            {
                ErrCode = (int)ErrorCodesMaster.NotConnected;
                ErrString = MolecuErrorCodes.GetErrorMessage(ErrCode);

                // Also set the States based on communication status
                AppState = Status.ST_None;
                SetSensorsStatus(SensorStatus.ST_None);

                return false;
            }
            return true;
        }

        /**
         * Do not use this but within API
         */
        private bool SetSensorsStatus(SensorStatus state)
        {
            foreach (MolecuSensor sensor in Sensors)
            {
                sensor.Status = state;
            }
            return true;
        }
    }

   
    public class MolecuSensors:IEnumerable<MolecuSensor>
    {
        private Dictionary<int, MolecuSensor> _dictionary;
        private MkDllWrapper.deviceS ds = new MkDllWrapper.deviceS();
                
        public MolecuSensors()
        {
            _dictionary = new Dictionary<int, MolecuSensor>();
        }

        public void Add(int key, MolecuSensor value)
        {
            _dictionary.Add(key, value);
        }

        public bool Remove(int key)
        {
            return _dictionary.Remove(key);
        }

        public bool TryGetValue(int key, out MolecuSensor value)
        {
            GetSKey(key);
            return _dictionary.TryGetValue(key, out value); ;
        }

        private void FillMcData()
        {
            int sc = MkDllWrapper.DevSensorCount();
            int rc = MkDllWrapper.DevRackCount();
            for (int i = 0; i < sc; i++)
            {
                GetSKey(i);
            }
        }

        public IEnumerator<MolecuSensor> GetEnumerator()
        {
            FillMcData();
            return Values.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            FillMcData();
            return ((IEnumerable)Values).GetEnumerator();
        }

        private void GetSKey(int key)
        {
            int a = MkDllWrapper.SensorStatsByIdx(key, ref ds);
            MolecuSensor ms;
            if (!_dictionary.TryGetValue(key, out ms))
            {
                ms = new MolecuSensor();
                _dictionary.Add(key, ms);
            }
            ms.id = key;
            ms.sensor_led_ids = ds.sensor_led_ids;
            ms.sensor_fq = ds.sensor_fq;
            ms.sensor_sensitivity = ds.sensor_sensitivity;
            ms.sensor_rid = ds.sensor_rid;
            ms.sensor_active = ds.sensor_active;
            ms.sensor_app_state = ds.sensor_app_state;
        }

        private void SetSKey(int key, MolecuSensor ms)
        {
            //MolecuSensor mso;
            //if (!_dictionary.TryGetValue(key, out mso))
            //{
                //ms = new MolecuSensor();
            //    _dictionary.Add(key, mso);
            //}

            ds.sensor_led_ids = ms.SensorID;
            ds.sensor_fq = ms.Frequency;
            ds.sensor_sensitivity = ms.Sensitivity;
            ds.sensor_rid = ms.RackId;
            ds.sensor_active = ms.Enabled ? 1 : 0;
            //ds.sensor_app_state = (int) ms.Status;
            int a = MkDllWrapper.SetSensorStatsByIdx(key, ref ds);
        }

        public MolecuSensor GetBySensorId(int sensorId)
        {
            foreach (KeyValuePair<int, MolecuSensor> skv in _dictionary)
            {
                if (skv.Value.SensorID == sensorId) return skv.Value;
            }
            return null;
        }

        public MolecuSensor this[int key]
        {
            get
            {
                GetSKey(key);
                return _dictionary[key];
            }

            set
            {
                SetSKey(key, value);
                _dictionary[key] = value;
            }
        }

        public IEnumerable<int> Keys => _dictionary.Keys;

        public IEnumerable<MolecuSensor> Values => _dictionary.Values;

        public int Count => _dictionary.Count;
    }


    public class MolecuSensor
    {
        internal int id;
        internal int sensor_led_ids;
        internal int sensor_fq;
        internal int sensor_sensitivity;
        internal int sensor_active;  //o inactive , 1 active 
        internal int sensor_app_state;
        internal int sensor_rid; // value is pos index not id of the rack

        internal int recordings_count;

        private string label = "upd l";
        private string node = "upd n";
        private string orientation = "upd o";
        private string type = "upd t";

        public MeasurementTestData measurementTestData = new MeasurementTestData();
        public HousekeepingMemory housekeepingMemory = new HousekeepingMemory();

        public bool GetTestCount()
        {
            // prevent sensotr is not initialized
            if ((Status != SensorStatus.ST_Active) && (Status != SensorStatus.ST_Configured))
                return false;

            int ret = MkDllWrapper.GetRecordedTestsCount(sensor_led_ids);

            if (ret > 0) return true;

            return false;
        }

        private void SetSKey(int sensorId)
        {
            MkDllWrapper.deviceS ds = new MkDllWrapper.deviceS();
            ds.sensor_led_ids = sensor_led_ids;
            ds.sensor_fq = sensor_fq;
            ds.sensor_rid = sensor_rid;
            ds.sensor_active = sensor_active;
            ds.sensor_sensitivity = sensor_sensitivity;

            measurementTestData._sid = sensor_led_ids;
            housekeepingMemory._sid = sensor_led_ids;

            //ds.sensor_app_state = sensor_app_state;
            int a = MkDllWrapper.SetSensorStats(sensorId, ref ds);
        }

        public int RecordingsCount
        {
            get
            {
                //GetTestCount();
                int recordings_count = MkDllWrapper.GlbTestCount(SensorID);
                return recordings_count;
            }
        }
        public int Index
        {
            get => id;
        }

        // Getter and Setter for label
        public string Label
        {
            get { return label; }
            set { label = value; }
        }

        // Getter and Setter for node
        public string Node
        {
            get { return node; }
            set { node = value; }
        }

        // Getter and Setter for orientation
        public string Orientation
        {
            get { return orientation; }
            set { orientation = value; }
        }

        // Getter and Setter for type
        public string Type
        {
            get { return type; }
            set { type = value; }
        }


        public int SensorID
        {
            get => sensor_led_ids;
            set
            {
                sensor_led_ids = value;
            }
        }

        public int Frequency
        {
            get => sensor_fq;
            set => sensor_fq = value;
        }

        public int Sensitivity
        {
            get => sensor_sensitivity;
            set => sensor_sensitivity = value;
        }

        public bool Enabled
        {
            get => (sensor_active == 1) ? true : false;
            set
            {
                sensor_active = value ? 1 : 0;
                SetSKey(sensor_led_ids);
            }
        }
        public int RackId
        {
            get => sensor_rid;
            set => sensor_rid = value;
        }

        public SensorStatus Status
        {
            get => (SensorStatus) sensor_app_state;
            set => sensor_app_state = (int) value;
        }
    }

    public class MeasurementTestData
    {
        private int startAddress;
        private int endAddress;
        private int length;
        private int testNumber;
        private int sensorID;
        private int segTotalDownload;
        private int segOk;
        private int segOutOfRange;
        private int segNoChecksum;
        private int testType;
        private int refTestID;
        private byte state;
        private int samplingRate;
        internal int _sid;

        MkDllWrapper.datatest dt = new MkDllWrapper.datatest();
        
        public int StartAddress
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                startAddress = dt.startaddr;
                return startAddress; 
            }
            set { startAddress = value; }
        }

        public int EndAddress
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                endAddress = dt.endaddr;
                return endAddress; 
            }
            set { endAddress = value; }
        }

        public int Length
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                length = dt.len;
                return length;
            }
            set { length = value; }
        }

        public int TestNumber
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                testNumber = dt.testnumber;
                return testNumber; 
            }
            set { testNumber = value; }
        }

        public int SensorID
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                sensorID = dt.sensorid;
                return sensorID; 
            }
            set { sensorID = value; }
        }

        public int SegTotalDownload
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                segTotalDownload = dt.seg_total_dwld;
                return segTotalDownload;
            }
            set { segTotalDownload = value; }
        }

        public int SegOk
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                segOk = dt.seg_ok;
                return segOk;
            }
            set { segOk = value; }
        }

        public int SegOutOfRange
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                segOutOfRange = dt.seg_outofrange;
                return segOutOfRange; 
            }
            set { segOutOfRange = value; }
        }

        public int SegNoChecksum
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                segNoChecksum = dt.seg_no_checksum;
                return segNoChecksum;
            }
            set { segNoChecksum = value; }
        }

        public int TestType
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                testType = dt.testtype;
                return testType; 
            }
            set { testType = value; }
        }

        public int RefTestID
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                refTestID = dt.reftestid;
                return refTestID; 
            }
            set { refTestID = value; }
        }

        public byte State
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                state = dt.state;
                return state;
            }
            set { state = value; }
        }

        public int SamplingRate
        {
            get {
                int a = MkDllWrapper.TestStats(_sid, ref dt);
                samplingRate = dt.smplrate;
                return samplingRate;
            }
            set { samplingRate = value; }
        }

    }

    public class HousekeepingMemory
    {
        private float _batteryLevel;
        private float _temperature;
        private float _batteryVoltage;

        private int _battRechargeCount;
        private string _serialNumber;
        private int _sx,_sy,_sz;
        private int _flashSize; 

        private float _memoryRemaining;

        internal int _sid;

        MkDllWrapper.housekeeping hk = new MkDllWrapper.housekeeping();

        public float BatteryLevel
        {
            // get => MkDllWrapper.HousekeepingAndMemory(_sid, ref hk).iBP;
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _batteryLevel = hk.iBP;
                return _batteryLevel;
            }
            set
            {
                _batteryLevel = value;
                hk.iBP = (int) _batteryLevel;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
                
            }
        }

        public float Temperature
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _temperature = hk.iTE * 0.125f; // Assuming iTE represents the temperature value
                return _temperature;
            }
            set
            {
                _temperature = value;
                hk.iTE = (int) (_temperature / 0.125f);
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public float BatteryVoltage
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _batteryVoltage = hk.iBV * 2.44f;
                return _batteryVoltage;
            }
            set
            {
                _batteryVoltage = value;
                hk.iBV = (uint) ((float)((float)(_batteryVoltage) / 2.44f));
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public int BatteryRechargeCount
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _battRechargeCount = hk.iNB;
                return _battRechargeCount;
            }
            set
            {
                _battRechargeCount = value;
                hk.iNB = _battRechargeCount;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public string SerialNumber
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _serialNumber = Marshal.PtrToStringAnsi(hk.SN);
                return _serialNumber;
            }
            set
            {
                //IntPtr serialNumberPtr = Marshal.StringToHGlobalAnsi(_serialNumber);
                //hk->SN = (char*)serialNumberPtr;
                //Marshal.FreeHGlobal(serialNumberPtr);
                _serialNumber = value;
            }
        }

        public int SX
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _sx = hk.SX; // Assuming SX represents the value of _sx
                return _sx;
            }
            set
            {
                _sx = value;
                hk.SX = _sx;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public int SY
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _sy = hk.SY; // Assuming SY represents the value of _sy
                return _sy;
            }
            set
            {
                _sy = value;
                hk.SY = _sy;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public int SZ
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _sz = hk.SZ; // Assuming SZ represents the value of _sz
                return _sz;
            }
            set
            {
                _sz = value;
                hk.SZ = _sz;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }
        public float MemoryRemaining
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _memoryRemaining = (float)hk.iMP;
                return _memoryRemaining;
            }
            set
            {
                _memoryRemaining = value;
                hk.iMP = (int)_memoryRemaining;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }

        public int FlashSize
        {
            get
            {
                int a = MkDllWrapper.HousekeepingAndMemory(_sid, ref hk);
                _flashSize = (int) hk.FS;
                return _flashSize;
            }
            set
            {
                _flashSize = value;
                hk.FS = (int)_flashSize;
                int a = MkDllWrapper.SetHousekeepingAndMemory(_sid, ref hk);
            }
        }


    }

    public class MolecuTestConfiguration
    {
        private String _testName;
        private String _testFileName;
        private int _duration; // duration in seconds
        private int _ZeroLevel;
        private int _testType;
        private uint _samplingFrequency;
        private bool _autoFFT;
        private Molecu _molecuInst;
        private float _fftGainY;
        private bool _autoZero;

        private int _CK;
        private int _CL;

        public MolecuTestConfiguration(Molecu molecuInst)
        {
            _molecuInst = molecuInst;
        }


        public int CK
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _CK = ti.a2d_CK;
                return _CK;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.a2d_CK = value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _CK = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public int CL
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _CL = ti.a2d_CL;
                return _CL;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.a2d_CL = value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _CL = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }


        public String TestName
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                //String testName = MkDllWrapper.PtrToStringUtf8(ti.testName);
                //String activeSet = MkDllWrapper.PtrToStringUtf8(ti.activeWVSSetName);
                //String brstr = MkDllWrapper.PtrToStringUtf8(ti.BRstr);
                //String desc = MkDllWrapper.PtrToStringUtf8(ti.BRstr);
                _testName = Marshal.PtrToStringAnsi(ti.testName);
                return _testName;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.testName = Marshal.StringToHGlobalAnsi(value);
                MkDllWrapper.SetTestConfiguration(p, ref ti);
                _testName = value;
            }
        }

        public String TestFileName
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _testFileName = Marshal.PtrToStringAnsi(ti.testFileName);
                return _testFileName;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.testFileName = Marshal.StringToHGlobalAnsi(value);
                MkDllWrapper.SetTestConfiguration(p, ref ti);
                _testFileName = value;
            }
        }

        public uint SamplingFrequency
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _samplingFrequency = ti.samplingfq;
                return _samplingFrequency;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                // Always set timer val when FQ is changed
                ti.samplingfq = value;
                ti.timerVal = 48000000 / (int)value;

                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _samplingFrequency = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public int Duration
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _duration = ti.testDuration;
                return _duration;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.testDuration = value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _duration = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public float FFTGainY
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _fftGainY = ti.fftgainY;
                return _fftGainY;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.fftgainY = value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _fftGainY = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }


        public int ZeroLevel
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _ZeroLevel = ti.ZeroLevel;
                return _ZeroLevel;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.ZeroLevel = value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _ZeroLevel = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public TestMode TestType
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);
                _testType = ti.testType;
                return (TestMode) _testType;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.testType = (int) value;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _testType = (int) value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public bool AutoFFT
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                _autoFFT = ti.autofft == 1 ? true : false;                
                return _autoFFT;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.autofft = value ? (byte) 1 : (byte) 0;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _autoFFT = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }

        public bool AutoZero
        {
            get
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                _autoZero = ti.autozero == 1 ? true : false;
                return _autoZero;
            }

            set
            {
                int p = 0;
                MkDllWrapper.testConfigPtr ti = new MkDllWrapper.testConfigPtr();
                int a = MkDllWrapper.TestConfiguration(p, ref ti);

                ti.autozero = value ? (byte)1 : (byte)0;
                MkDllWrapper.SetTestConfiguration(p, ref ti);

                _autoZero = value;
                _molecuInst.AppState = Status.ST_Setting;
            }
        }


        internal void SetMolecuInstance(Molecu molecu)
        {
            _molecuInst = molecu;
        }
    }

    public enum CommStatusValues { COMM_Connected = 1, COMM_Disconnected = -1 };

    public class CommStatus
    {
        internal IOperationRunnerContext ctx;

        public CommStatus(IOperationRunnerContext ctx)
        {
            this.ctx = ctx;
        }

        public CommStatusValues UDPStat
        {
            get
            {
                CommStatusValues _csv = (CommStatusValues)MkDllWrapper.GetUdpStatus();
                if (_csv == CommStatusValues.COMM_Disconnected) ctx.AppState = Status.ST_None;
                return _csv;
            }

            set { }
        }
        public CommStatusValues USARStat
        {
            get
            {
                CommStatusValues _csv = (CommStatusValues)MkDllWrapper.GetUsartStatus();
                if (_csv == CommStatusValues.COMM_Disconnected) ctx.AppState = Status.ST_None;
                return _csv;
            }

            set { }
        }

        public int usartErrCode;
        public int udpErrCode;

    }

    public class MolekuDllCallTest
    {
        public int test(int i)
        {
            int a = MkDllWrapper.Test_identity(i);
            return a + 2;
        }
    }
}
