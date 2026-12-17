using MolecuAPINetStd.db;
using System;
using System.Collections.Generic;
using System.Text;
using System.Timers;
using static MolecuAPINetStd.MkDllWrapper;

namespace MolecuAPINetStd
{
    public class AppStateMachine
    {
        public Timer aTimer = null;
        bool autocorrect_mode = false;

        // Have available all structures for registering the record
        SensorDataRepository sensorDataRepository = SensorDataRepository.Instance;

        public enum TestStates
        {
            TEST_RETR_EMPTY = 0,			// no test info
            TEST_RETR_TESTINFO = 1,
            TEST_RETR_GETSENT = 2,
            TEST_RETR_CORRECT = 3,			//
            TEST_RETR_FINISHED = 4 			// all test data was retrieved		
            // Master states for correction
        }

        public enum MasterStates
        {
            MASTER_CORRECTING = 0,
            MASTER_IDLE = 1
        }

        public enum AppState
        {
            NoOperation = 0,
            AWakeUp = 1,
            APostWakeUpPing = 2,
            AConfigure = 3,
            AActive = 4,
            AError = 5,
            MStartMeasurement = 6,
            MPostMeasurementPing = 7,
            MGetTestData = 8,
            MMeasureOK = 9,
            MError = 10,
            DDownloadStarted = 11,
            DPostDownload = 12,
            DDownloadOK = 13,
            DError = 14,
            DDownloadInit = 15,
            AConfigureRF = 16,
            MGetTestDataTestInfo = 17,
            DDownloadStartedFFT = 18,
            DWaitForAllOK = 19,
            MPrepareMeasurement = 20,
            DSaved = 21,
            DWaitForAllCorrection = 22
        }

        public enum ErrorCode
        {
            ANoError = 0,
            ASConfig31 = 1,
            ASConfig32 = 2,
            AWakeUpFailed = 3,
            MPostMeasurementError = 4,
            DNoTestCount = 5,
            DNoTestData = 6,
            DCannotSetTN = 7,
            DCannotStartDwld = 8,
            M31 = 9,
            M32 = 10,
            MNoPingBeforeMeasure = 11
        }

        public class SensorAppStates
        {
            public AppState state;
            public int elapsed;
            public int ping_retry_count;
            public ErrorCode errcode;
            public RecSensorInfo recSensorInfo ;
        }

        public class MasterState
        {
            public int state_time_elapsed;
            public int state;
            public DateTime recordDate;
        }
        
        public void Init()
        {
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                AS[i] = new SensorAppStates();
            }
        }

        public SensorAppStates[] AS = new SensorAppStates[GlobalDefs.MAX_SENSORS];

        public MasterState masterState = new MasterState();

        public const float LOOP_RATE = 0.5f; //0.001f /* 1 millisecond */
        public const int ENDTEST_DELAY = 3; //6                /// delay until starting the correction  in seconds
        public const int END_RECOVERY_STAGE_DELAY = 3; //6//3          /// delay until a new evaluation of the recovered data 
        public const int SEGGAP = 1; /// number of segments tolerated as error
        public const int MAX_CORRECTION_STEPS = 10; /// number of max correction steps allowed
        public const int TIME_WAIT_56_TRANSMISSION = 2; //3//14              /// wait for the master to send the current correction set
        public const int PING_RETRY_DELAY = 3; // time to wait between issuing ping commands
        public const int PING_MAX_RETRY_COUNT = 1;

        public const float MEASUREMENT_EXTRA_TIME_FACTOR_NOFFT = 1.0f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_1K = 1.1f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_4K = 1.5f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_10K = 2.2f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_16K = 2.8f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_20K = 4.2f;

        public const float MEASUREMENT_EXTRA_TIME_FACTOR_512 = 1.1f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_1024 = 1.1f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_2048 = 1.2f;
        public const float MEASUREMENT_EXTRA_TIME_FACTOR_4096 = 1.5f;


        public const float MEASUREMENT_EXTRA_TIME_FIXED = 4;
        public const int WAIT_WAKEUP = 6;  // time in seconds to wait for wakeup befor issuing ping commands

        public const int TEST_DOWNLOAD_NOT_STARTED_TIMEOUT = 35;
        public int callcommand_ActivateTimer(MolecuSensors Sensors, ref Status MolecuAppState)
        {

            SensorAppStates tmpAS = null;
            int ret = 0;

            bool waitforall = true;

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                if ((tmpAS.state != AppState.AActive) && (tmpAS.state != AppState.AError) && (tmpAS.state != AppState.NoOperation))
                    waitforall = false;
            }
            
            if (waitforall)
            {
                int a = MkDllWrapper.InitSensors(0);
                MolecuAppState = Status.ST_Active;
                aTimer.Interval = 1000 * 3600;
            }

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                switch (tmpAS.state)
                {
                    case AppState.AWakeUp:
                        tmpAS.elapsed++;
                        if (tmpAS.elapsed > WAIT_WAKEUP)
                        {
                            tmpAS.state = AppState.APostWakeUpPing;
                            tmpAS.elapsed = 0;
                        }

                        break;

                    case AppState.APostWakeUpPing:
                        tmpAS.elapsed++;
                        if (tmpAS.elapsed > PING_RETRY_DELAY)
                        {

                            // ping 
                            Console.WriteLine("WakeUpPostPing");
                            ret = MkDllWrapper.Ping(Sensors[i].SensorID);

                            if (ret != 1)
                            {
                                // wait here 
                                tmpAS.ping_retry_count++;

                                if (tmpAS.ping_retry_count > PING_MAX_RETRY_COUNT)
                                {
                                    Sensors[i].Status = SensorStatus.ST_Error;
                                    tmpAS.state = AppState.AError;
                                    tmpAS.errcode = ErrorCode.AWakeUpFailed;
                                    tmpAS.elapsed = 0;
                                }
                                break;
                            }

                            tmpAS.elapsed = 0;

                            /// sensor is up and awake
                            if (ret == 1)
                            {
                                //SetSensorAppState(panel, i, LED_A_OK);
                                Sensors[i].Status = SensorStatus.ST_Active;
                                tmpAS.state = AppState.AConfigure;
                                tmpAS.elapsed = 0;
                            }
                        }
                        break;

                    case AppState.AConfigure:
                        //ret = MkDllWrapper.ConfigureSensor(Sensors[i].SensorID);                        
                        //System.Threading.Thread.Sleep(GlobalDefs.NEXT_CMD_WAIT_TIME_AUTO);

                        if (ret != 1)
                        {
                            Sensors[i].Status = SensorStatus.ST_Error;
                            tmpAS.state = AppState.AError;
                            tmpAS.errcode = ErrorCode.ASConfig32;
                            tmpAS.elapsed = 0;
                            continue;
                        }

                        if (ret == 1)
                        {
                            Sensors[i].Status = SensorStatus.ST_Configured;
                            tmpAS.state = AppState.AActive;
                            tmpAS.elapsed = 0;
                            tmpAS.errcode = ErrorCode.ANoError;
                        }

                        break;
                    // here is the end of line	
                    case AppState.AActive:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i,(int)SensorStatus.ST_Configured, 1);
                        break;

                    case AppState.AError:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Configured, 1);
                        break;

                }
            }

            return 0;
        }


        public int callcommand_MeasurementTimer(MolecuSensors Sensors, MolecuTestConfiguration TestConfiguration, ref Status MolecuAppState, ref int RecordingElapsed)
        {

            SensorAppStates tmpAS = null;            
            int ret = 0;

            bool waitforall = true;
            bool track_reco = false;
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                if ((tmpAS.state != AppState.MMeasureOK) && (tmpAS.state != AppState.MError) && (tmpAS.state != AppState.NoOperation))
                    waitforall = false;
            }

            if (waitforall)
            {
                if (MolecuAppState != Status.ST_Active)
                {
                    RecordSensorData sd = new RecordSensorData();
                    sd.RecordingDate = masterState.recordDate;
                    sd.TestName = TestConfiguration.TestName;
                    sd.SamplingRate = (int) TestConfiguration.SamplingFrequency;
                    sd.Duration = TestConfiguration.Duration;
                    sd.TestFileName = ""; // initialize empty                    
                    
                    for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                    {
                        // evaluate only active sensors
                        if (!Sensors[i].Enabled) continue;
                        tmpAS = AS[i];
                        if (tmpAS.recSensorInfo !=null)
                            sd.sensorInfo.Add(tmpAS.recSensorInfo);
                    }
                    sensorDataRepository.InsertSensorData(sd);
                }

                MolecuAppState = Status.ST_Active;
                aTimer.Interval = 1000 * 3600;
            }

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                switch (tmpAS.state)
                {
                    case AppState.MStartMeasurement://   APP_M_START_MEASUREMENT:

                        float MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_NOFFT;//MEASUREMENT_EXTRA_TIME_FACTOR_20K;
                        
                        if (TestConfiguration.AutoFFT)
                        switch (TestConfiguration.SamplingFrequency)
                        {
                            case 20000:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_20K;// MEASUREMENT_EXTRA_TIME_FACTOR_20K;						
                                break;
                            case 10000:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_10K;
                                break;
                            case 4000:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_4K;
                                break;
                            case 1000:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_1K;
                                break;
                            case 512:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_512;
                                break;
                            case 1024:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_1024;
                                break;
                            case 2048:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_2048;
                                break;
                            case 4096:
                                MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_4096;
                                break;
                            }
                        tmpAS.elapsed++;
                        if (!track_reco)
                        {
                            if (RecordingElapsed < TestConfiguration.Duration)
                            {
                                RecordingElapsed++;
                                track_reco = true;
                            }
                        }

                        if (tmpAS.elapsed > TestConfiguration.Duration * MEASUREMENT_EXTRA_TIME_FACTOR__ + MEASUREMENT_EXTRA_TIME_FIXED)
                        {
                            tmpAS.state = AppState.MPostMeasurementPing; // APP_M_POST_MEASUREMENT_PING;
                            tmpAS.elapsed = 0;
                        }

                        break;
                    // here is the end of line	
                    case AppState.MPostMeasurementPing: // APP_M_POST_MEASUREMENT_PING:
                        tmpAS.elapsed++;
                        if (tmpAS.elapsed > PING_RETRY_DELAY)
                        {
                            // ping 
                            ret = MkDllWrapper.Ping(Sensors[i].SensorID);
                            if (ret != 1)
                            {

                                // wait here 
                                tmpAS.ping_retry_count++;

                                if (tmpAS.ping_retry_count > PING_MAX_RETRY_COUNT)
                                {

                                    int tc = Sensors[i].RecordingsCount ;
                                    // new addition 
                                    if (TestConfiguration.AutoFFT)
                                        tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc, tc + 1, Sensors[i].Orientation, "Warning", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);
                                    else
                                        tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc, -1, Sensors[i].Orientation, "Warning", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);

                                    Sensors[i].Status = SensorStatus.ST_Error;
                                    tmpAS.state = AppState.MError;// APP_M_ERROR;
                                    tmpAS.errcode = ErrorCode.MPostMeasurementError;// ERR_M_POSTMEASUREMENT_ERR;
                                    tmpAS.elapsed = 0;

                                    Sensors[i].Status = SensorStatus.ST_Error;
                                    break;

                                }
                                break;
                            }

                            tmpAS.elapsed = 0;

                            /// sensor is up and awake
                            if (ret == 1)
                            {
                                Sensors[i].Status = SensorStatus.ST_Active;
                                tmpAS.state = AppState.MGetTestData;// APP_M_GETTESTDATA;
                                tmpAS.elapsed = 0;
                            }
                        }
                        break;

                    case AppState.MGetTestData: // APP_M_GETTESTDATA:
                        tmpAS.state = AppState.MGetTestDataTestInfo; // APP_M_GETTESTDATA_TESTINFO;
                        tmpAS.elapsed = 0;

                        //
                        // int test_to_download = getTestsCount(i) - 2;
                        // set the correct download test 
                        // setTestNumber(i, test_to_download); // the main test				

                        System.Threading.Thread.Sleep(GlobalDefs.NEXT_CMD_WAIT_TIME_AUTO);
                        break;

                    case AppState.MGetTestDataTestInfo:
                        // I call it twice because sometimes it fails !!!!!
                        ret = MkDllWrapper.GetRecordedTestsCount(Sensors[i].SensorID);
                        ret = MkDllWrapper.GetRecordedTestsCount(Sensors[i].SensorID);


                        if (ret != 1)
                        {
                            //SetSensorAppState(panel, i, LED_APP_ERROR);
                            Sensors[i].Status = SensorStatus.ST_Error;


                            int tc = Sensors[i].RecordingsCount -  1;
                            // new addition 
                            if (TestConfiguration.AutoFFT)
                                tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc  -1, tc, Sensors[i].Orientation, "Warning", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);
                            else
                                tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc, -1, Sensors[i].Orientation, "Warning", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);

                            tmpAS.state = AppState.MError;// APP_M_ERROR;
                            tmpAS.errcode = ErrorCode.MPostMeasurementError;// ERR_M_POSTMEASUREMENT_ERR;
                            tmpAS.elapsed = 0;
                            break;
                        }

                        System.Threading.Thread.Sleep(GlobalDefs.NEXT_CMD_WAIT_TIME_TESTCOUNT);

                        if (ret == 1)
                        {
                            int tc = MkDllWrapper.GlbTestCount(Sensors[i].SensorID) - 1;
                            if (TestConfiguration.AutoFFT)
                                tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc - 1, tc, Sensors[i].Orientation, "Success", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);
                            else
                                tmpAS.recSensorInfo = new RecSensorInfo(Sensors[i].SensorID, Sensors[i].Sensitivity, Sensors[i].Frequency, tc , -1, Sensors[i].Orientation, "Success", Sensors[i].Node, Sensors[i].Type, Sensors[i].Label);

                            Sensors[i].Status = SensorStatus.ST_Configured;
                            tmpAS.state = AppState.MMeasureOK;
                            tmpAS.elapsed = 0;
                            tmpAS.errcode = ErrorCode.ANoError;
                        }
                        break;

                    case AppState.MMeasureOK: // APP_M_MEASURE_OK:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Configured, 1);
                        break;

                    case AppState.MError: // APP_M_ERROR:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Error, 1);
                        break;

                }
            }

            //SetCtrlAttribute(panel, timercontrol_M, ATTR_ENABLED, 1);
            return 0;
        }


        public int callcommand_MeasurementRTTimer(MolecuSensors Sensors, MolecuTestConfiguration TestConfiguration, ref Status MolecuAppState, ref int RecordingElapsed)
        {

            SensorAppStates tmpAS = null;
            int ret = 0;

            bool waitforall = true;
            bool track_reco = false;
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                if ((tmpAS.state != AppState.MMeasureOK) && (tmpAS.state != AppState.MError) && (tmpAS.state != AppState.NoOperation))
                    waitforall = false;
            }

            if (waitforall)
            {
                if (MolecuAppState != Status.ST_Active)
                {
                    for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                    {
                        // evaluate only active sensors
                        if (!Sensors[i].Enabled) continue;
                        tmpAS = AS[i];

                    }
                }

                MolecuAppState = Status.ST_RealTime;
                aTimer.Interval = 1000 * 3600;
            }

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];

                switch (tmpAS.state)
                {
                    case AppState.MStartMeasurement://   APP_M_START_MEASUREMENT:

                        float MEASUREMENT_EXTRA_TIME_FACTOR__ = MEASUREMENT_EXTRA_TIME_FACTOR_NOFFT;//MEASUREMENT_EXTRA_TIME_FACTOR_20K;

                        tmpAS.elapsed++;
                        if (!track_reco)
                        {
                            if (RecordingElapsed < TestConfiguration.Duration)
                            {
                                RecordingElapsed++;
                                track_reco = true;
                            }
                        }

                        if (tmpAS.elapsed > TestConfiguration.Duration * MEASUREMENT_EXTRA_TIME_FACTOR__ + MEASUREMENT_EXTRA_TIME_FIXED)
                        {
                            tmpAS.state = AppState.MPostMeasurementPing; // APP_M_POST_MEASUREMENT_PING;
                            tmpAS.elapsed = 0;
                        }

                        break;
                    // here is the end of line	
                    case AppState.MPostMeasurementPing: // APP_M_POST_MEASUREMENT_PING:
                        tmpAS.elapsed++;
                        if (tmpAS.elapsed > PING_RETRY_DELAY)
                        {
                            // ping 
                            ret = MkDllWrapper.Ping(Sensors[i].SensorID);
                            if (ret != 1)
                            {

                                // wait here 
                                tmpAS.ping_retry_count++;

                                if (tmpAS.ping_retry_count > PING_MAX_RETRY_COUNT)
                                {
                                    Sensors[i].Status = SensorStatus.ST_Error;
                                    tmpAS.state = AppState.MError;// APP_M_ERROR;
                                    tmpAS.errcode = ErrorCode.MPostMeasurementError;// ERR_M_POSTMEASUREMENT_ERR;
                                    tmpAS.elapsed = 0;
                                }
                                break;
                            }

                            tmpAS.elapsed = 0;

                            /// sensor is up and awake
                            if (ret == 1)
                            {
                                Sensors[i].Status = SensorStatus.ST_Active;
                                tmpAS.state = AppState.MGetTestData;// APP_M_GETTESTDATA;
                                tmpAS.elapsed = 0;
                            }
                        }
                        break;

                    case AppState.MGetTestData: 
                        tmpAS.state = AppState.MGetTestDataTestInfo;
                        tmpAS.elapsed = 0;

                        System.Threading.Thread.Sleep(GlobalDefs.NEXT_CMD_WAIT_TIME_AUTO);
                        break;

                    case AppState.MGetTestDataTestInfo:
                        Sensors[i].Status = SensorStatus.ST_Configured;
                        tmpAS.state = AppState.MMeasureOK;
                        tmpAS.elapsed = 0;
                        tmpAS.errcode = ErrorCode.ANoError;
                        break;

                    case AppState.MMeasureOK: // APP_M_MEASURE_OK:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Configured, 1);

                        // should set back all properties
                        break;

                    case AppState.MError: // APP_M_ERROR:
                        MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Error, 1);
                        break;

                }
            }

            //SetCtrlAttribute(panel, timercontrol_M, ATTR_ENABLED, 1);
            return 0;
        }
















        int stage_waitforall = 1;
        ///
        /// This is actually monitoryn the other timer
        public int callcommand_DownloadTimer(MolecuSensors Sensors, ref Status MolecuAppState)
        {
            SensorAppStates tmpAS = null;
            MkDllWrapper.datatest tmpDT = new MkDllWrapper.datatest();

            int ret = 0;

            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                // evaluate only active sensors
                if (!Sensors[i].Enabled) continue;

                tmpAS = AS[i];
                int a = MkDllWrapper.TestStats(Sensors[i].SensorID, ref tmpDT);

                //int tid = getTestNumber(i);
                //if (tid < 0) continue;

                switch (tmpAS.state)
                {
                    case AppState.DDownloadStarted:
                        if (tmpDT.state == (int)TestStates.TEST_RETR_FINISHED)
                        {
                            tmpAS.state = AppState.DPostDownload;
                            tmpAS.elapsed = 0;
                        }
                        break;

                    case AppState.DDownloadStartedFFT:
                        if (Sensors[i].Status == SensorStatus.ST_Error)
                        {
                            tmpAS.state = AppState.NoOperation;
                            MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                            MkDllWrapper.TestStats(Sensors[i].SensorID, ref tmpDT);
                            break;
                        }

                        if (tmpDT.state == (int)TestStates.TEST_RETR_FINISHED)
                        {
                            /*
                            clean_lists(panel, serialboxhandle);
                            generate_statistics(panel, serialboxhandle);

                            // Fill the table
                            UpdateTestInfoTable(panel, testtablehandle);
                            */
                            //SetSensorAppState(panel, i, LED_A_PROGRESS);
                            Sensors[i].Status = SensorStatus.ST_Configured;
                            tmpAS.state = AppState.DPostDownload;
                            tmpAS.elapsed = 0;
                        }

                        if (tmpDT.state == (int)TestStates.TEST_RETR_GETSENT)
                        {
                            // do not count until some data is received
                            if (tmpDT.udprecv_dirty == 0)
                            {
                                if (tmpAS.elapsed > TEST_DOWNLOAD_NOT_STARTED_TIMEOUT)
                                {
                                    // move it from here
                                    if (autocorrect_mode)
                                        tmpDT.state = (int)TestStates.TEST_RETR_CORRECT;
                                    else
                                        tmpDT.state = (int)TestStates.TEST_RETR_FINISHED;
                                }
                                a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                                tmpAS.elapsed++;
                                break;
                            }

                            MkDllWrapper.GenerateListStatistics(Sensors[i].SensorID);
                            MkDllWrapper.TestStats(Sensors[i].SensorID, ref tmpDT);

                            // increment state time			
                            if (((tmpDT.state == (int)TestStates.TEST_RETR_GETSENT) && (tmpDT.state_time_elapsed < ENDTEST_DELAY)) ||
                                  ((tmpDT.state == (int)TestStates.TEST_RETR_CORRECT) && (tmpDT.state_time_elapsed < END_RECOVERY_STAGE_DELAY)))
                            {
                                tmpDT.state_time_elapsed++;
                                a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                                // sprintf(logmsg, "Skip :%d for SensorID : %04X TestID:%d", tmpDT->state_time_elapsed, tmpDT->sensorid, tid);
                                // LogMessageX(panel, uitextpanel, logmsg);                                
                                break;
                            }

                            //tmpDT.correction_step++;
                            if (autocorrect_mode)
                            {
                                tmpDT.state = (int)TestStates.TEST_RETR_CORRECT;
                                tmpAS.state = AppState.DWaitForAllCorrection;
                            }
                            else
                                tmpDT.state = (int)TestStates.TEST_RETR_FINISHED;

                            tmpDT.state_time_elapsed = 0;

                            
                            a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                                                        
                            // sprintf(logmsg, "Start correction %d TestID:%d SensorID : %04X", tmpDT->correction_step, tid, tmpDT->sensorid);
                            // LogMessageX(panel, uitextpanel, logmsg);
                        }
                        
                        if (tmpDT.state == (int)TestStates.TEST_RETR_CORRECT)
                        {
 
                            MkDllWrapper.GenerateListStatistics(Sensors[i].SensorID);
                            MkDllWrapper.TestStats(Sensors[i].SensorID, ref tmpDT);

                            // increment state time
                            if (((tmpDT.state == (int)TestStates.TEST_RETR_GETSENT) && (tmpDT.state_time_elapsed < ENDTEST_DELAY)) ||
                                  ((tmpDT.state == (int)TestStates.TEST_RETR_CORRECT) && (tmpDT.state_time_elapsed < END_RECOVERY_STAGE_DELAY)))
                            {

                                tmpDT.state_time_elapsed++;
                                a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                                //sprintf(logmsg, "Skip :%d for SensorID : %04X TestID:%d", tmpDT->state_time_elapsed, tmpDT->sensorid, tid);
                                //LogMessageX(panel, uitextpanel, logmsg);                            
                                break;
                            }

                            int total_to_dwld = tmpDT.endaddr - tmpDT.startaddr + 1;

                            if ((total_to_dwld < tmpDT.seg_ok + SEGGAP) || (tmpDT.correction_step > MAX_CORRECTION_STEPS))
                            {
                                tmpDT.state = (int)TestStates.TEST_RETR_FINISHED;
                                a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                                //sprintf(logmsg, "Correction finished for SensorID : %04X TestID:%d at step :%d", tmpDT->sensorid, tid, tmpDT->correction_step);
                                //LogMessageX(panel, uitextpanel, logmsg);
                                break;
                            }

                            // Trigger test reparring ,build segment list, send in thread 56 commands                                                        
                            ExecuteCorrection(Sensors[i].SensorID);

                            tmpDT.correction_step++;
                            tmpDT.state = (int)TestStates.TEST_RETR_CORRECT;
                            tmpDT.state_time_elapsed = 0; 
                            a = MkDllWrapper.SetTestStats(Sensors[i].SensorID, ref tmpDT);
                            MkDllWrapper.TestStats(Sensors[i].SensorID, ref tmpDT);
                            // sprintf(logmsg, "Correction step %d TestID:%d SensorID : %04X", tmpDT->correction_step, tid, tmpDT->sensorid);
                            // LogMessageX(panel, uitextpanel, logmsg);

                        }

                        break;

                    // we can make some download evaluation here - used before correction starting
                    case AppState.DPostDownload:
                        GenerateListStatistics(Sensors[i].SensorID);
                        //tmpAS.state = AppState.DWaitForAllOK;  // will use this if we want to start fft
                        tmpAS.state = AppState.DDownloadOK;
                        tmpAS.elapsed = 0;
                        break;

                    case AppState.DWaitForAllCorrection:
                        stage_waitforall = 1;
                        for (int j = 0; j < GlobalDefs.MAX_SENSORS; j++)
                        {
                            if (!Sensors[j].Enabled) continue;
                            tmpAS = AS[j];
                            // Should only evaluate the ones in D States 
                            if ((tmpAS.state != AppState.DWaitForAllCorrection) && (tmpAS.state != AppState.DError) && (tmpAS.state != AppState.DSaved) && (tmpAS.state != AppState.NoOperation) && (tmpAS.state != AppState.AActive))
                                stage_waitforall = 0;
                        }

                        if (stage_waitforall == 1)
                        {
                            for (int j = 0; j < GlobalDefs.MAX_SENSORS; j++)
                            {
                                if (!Sensors[j].Enabled) continue;
                                tmpAS = AS[j];
                                // move all in correction
                                if (tmpAS.state == AppState.DWaitForAllCorrection){
                                    tmpAS.state = AppState.DDownloadStartedFFT;
                                }
                            }
                        }
                        break;

                    // used after first download correction -> this should start next (fft)
                    case AppState.DWaitForAllOK:
                        break;

                    case AppState.DDownloadOK:
                        break;
                    case AppState.DSaved:
                        break;
                    case AppState.DError:
                        break;


                }

            }

            /// SYNC all after test downloaded
            int waitforall = 1;
            int go_fft = 0;

            //for (int i = unitStartId; i <= unitEndId; i++)
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                if (!Sensors[i].Enabled) continue;
                tmpAS = AS[i];

                if ((tmpAS.state != AppState.DWaitForAllOK) && (tmpAS.state != AppState.DError) && (tmpAS.state != AppState.NoOperation) && (tmpAS.state != AppState.AActive))
                    waitforall = 0;

                if (tmpAS.state == AppState.DWaitForAllOK)
                    go_fft = 1;
                
            }

            /// SYNC All after all tests finished
            int waitforall_save = 1;
            int go_save = 0;

            //for (int i = unitStartId; i <= unitEndId; i++)
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                if (!Sensors[i].Enabled) continue;
                tmpAS = AS[i];

                if ((tmpAS.state != AppState.DDownloadOK) && (tmpAS.state != AppState.DError) && (tmpAS.state != AppState.NoOperation))
                    waitforall_save = 0;

                if (tmpAS.state == AppState.DDownloadOK)
                    go_save = 1;

            }


            if ((waitforall_save == 1) && (go_save == 1))
            {
/*
                //for (int i = unitStartId; i <= unitEndId; i++)
                for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                {
                    //if (isSensorSelected(i) == 0) continue;
                    //tmpAS = &AS[i];

                    if (!Sensors[i].Enabled) continue;
                    tmpAS = AS[i];

                    if (tmpAS.state == AppState.DError) continue;

                    SetSensorAppState(panel, i, LED_D_PREFINISH);
                }

                ///MINVER   
                //SaveAllTestData();
                //for (int i = unitStartId; i <= unitEndId; i++)
                for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                {
                    if (!Sensors[i].Enabled) continue;
                    tmpAS = AS[i];

                    if (tmpAS.state == AppState.DError) continue;

                    SetSensorAppState(panel, i, LED_A_OK);
                }
*/
                /// Start the timer	
                //for (int i = unitStartId; i <= unitEndId; i++)
                for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
                {
                    if (!Sensors[i].Enabled) continue;
                    tmpAS = AS[i];

                    if (tmpAS.state == AppState.DError) continue;

                    if (tmpAS.state == AppState.DDownloadOK)
                        tmpAS.state = AppState.DSaved;
                    MkDllWrapper.SetSensorAppStateTemplateByIdxEx(i, (int)SensorStatus.ST_Configured, 1);
                }
                MolecuAppState = Status.ST_Active;
                aTimer.Interval = 1000 * 3600;

            }


            // at least one	in WAITFORALL and the others in ERROR
            // If it is the case go for FFT but disabled for now
            //
/*
            if ((waitforall == 1) && (go_fft == 1))
            {
                tmpAS.state = AppState.DDownloadInit;
                //

                for (int i = unitStartId; i <= unitEndId; i++)
                {
                    if (!Sensors[i].Enabled) continue;
                    tmpAS = AS[i];

                    if (tmpAS.state == AppState.DError) continue;

                    SetSensorAppState(panel, i, LED_A_PROGRESS2);

                    int test_to_download = getTestsCount(i) - 2; // 1 for real test first and second fft
                                                                 // set the correct download test 
                    setTestNumber(i, test_to_download); // the main test			
                }

                /// CMD 31	
                // 31 for number of retry
                Delay(NEXT_CMD_WAIT_TIME);
                appstate_command_sensor(panel, serialboxhandle, CMD_WVS_SET_MODE, NEXT_CMD_WAIT_TIME_AUTO, APP_M_ERROR, ERR_M_31, VALFALSE);

                // send 32 before 52
                Delay(NEXT_CMD_WAIT_TIME_AUTO);
                appstate_command_sensor(panel, serialboxhandle, CMD_WVS_SET_WVS_RF_SETTINGS, NEXT_CMD_WAIT_TIME_AUTO, APP_M_ERROR, ERR_M_32, VALFALSE);

                Delay(NEXT_CMD_WAIT_TIME_AUTO);
                appstate_command_sensor(panel, serialboxhandle, CMD_WVS_GET_TEST_INFO, NEXT_CMD_WAIT_TIME_AUTO, APP_D_ERROR, ERR_D_NO_TESTDATA, VALFALSE);

                clean_lists(panel, serialboxhandle);
                generate_statistics(panel, serialboxhandle);

                UpdateTestInfoTable(panel, testtablehandle);

                Delay(NEXT_CMD_WAIT_TIME_AUTO);
                Delay(NEXT_CMD_WAIT_TIME_AUTO);

                //		appstate_command_sensor( panel, serialboxhandle, CMD_SET_WVS_TN, NEXT_CMD_WAIT_TIME_AUTO, APP_D_ERROR, ERR_D_CANNOT_SET_TN, VALFALSE);	
                //		UpdateTestInfoTable(panel, testtablehandle); 


                Delay(NEXT_CMD_WAIT_TIME_AUTO);
                appstate_command_sensor(panel, serialboxhandle, CMD_GET_WVS_RECORDED_DATAS, NEXT_CMD_WAIT_TIME_AUTO_74, APP_D_ERROR, ERR_D_CANNOT_START_DWLD, VALFALSE);

                /// Start the timer	
                for (int i = unitStartId; i <= unitEndId; i++)
                {
                    if (isSensorSelected(i) == 0) continue;

                    tmpAS = &AS[i];
                    if (tmpAS->state == APP_D_ERROR) continue;

                    //	Delay(NEXT_CMD_WAIT_TIME_AUTO);

                    StateGetTest(panel, i);
                    AppStateDownloadFFT(panel, i);
                }

            }


            //ResetTimer (panel, timercontrol);
            SetCtrlAttribute(panel, timercontrol_D, ATTR_ENABLED, 1);
*/
            return 0;
        }

        public int StateGetAllTests(MolecuSensors Sensors)
        {
            for (int i = 0; i < GlobalDefs.MAX_SENSORS; i++)
            {
                if (!Sensors[i].Enabled) continue;
                StateGetTest(Sensors[i].SensorID);
            }

            return 1;
        }


        public int StateGetTest(int sensorid)
        {
            
            MkDllWrapper.datatest tmpDT = new MkDllWrapper.datatest();
            int a = MkDllWrapper.TestStats(sensorid, ref tmpDT);

            // init the correction step
            tmpDT.correction_step = 0;
            // set the proper state
            tmpDT.state = (int)TestStates.TEST_RETR_GETSENT;
            // reset timer
            tmpDT.state_time_elapsed = 0;
            // reset dirty recv udp flag
            tmpDT.udprecv_dirty = 0;

            a = MkDllWrapper.SetTestStats(sensorid, ref tmpDT);

            return 1;
        }

        public int StateCorrectTest(int sensorid)
        {

            MkDllWrapper.datatest tmpDT = new MkDllWrapper.datatest();
            int a = MkDllWrapper.TestStats(sensorid, ref tmpDT);

            // init the correction step
            tmpDT.correction_step = 0;
            // set the proper state
            tmpDT.state = (int)TestStates.TEST_RETR_CORRECT;
            // reset timer
            tmpDT.state_time_elapsed = 0;
            // reset dirty recv udp flag
            tmpDT.udprecv_dirty = 0;

            a = MkDllWrapper.SetTestStats(sensorid, ref tmpDT);

            return 1;
        }


        public int AppStateDownload(int sensorid)
        {
            SensorAppStates tmpAS = null;
            tmpAS = AS[sensorid];
            tmpAS.state = AppState.DDownloadStarted;
            tmpAS.elapsed = 0;
            tmpAS.ping_retry_count = 0;
            return 1;
        }

        public int AppStateDownloadFFT(int sensorid)
        {
            SensorAppStates tmpAS = null;

            tmpAS = AS[sensorid];
            tmpAS.state = AppState.DDownloadStartedFFT;
            tmpAS.elapsed = 0;
            tmpAS.ping_retry_count = 0;

            return 1;
        }

        public int AppStateActivate(int sensorid)
        {
            SensorAppStates tmpAS = null;

            tmpAS = AS[sensorid];
            tmpAS.state = AppState.AWakeUp;
            tmpAS.elapsed = 0;
            tmpAS.ping_retry_count = 0;

            return 1;
        }

        public int AppStateMeasure(int sensorid)
        {
            SensorAppStates tmpAS = null;
            
            tmpAS = AS[sensorid];
            tmpAS.state = AppState.MStartMeasurement;
            tmpAS.elapsed = 0;
            tmpAS.ping_retry_count = 0;
            tmpAS.recSensorInfo = null;
            masterState.recordDate =  DateTime.Now;

            return 1;
        }

        public int SetNoOp(int sensorid)
        {
            SensorAppStates tmpAS = null;

            tmpAS = AS[sensorid];
            tmpAS.state = AppState.NoOperation;
            tmpAS.elapsed = 0;
            tmpAS.ping_retry_count = 0;

            return 1;
        }



    }
}
