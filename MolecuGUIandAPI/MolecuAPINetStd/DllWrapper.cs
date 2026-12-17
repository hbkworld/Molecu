using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace MolecuAPINetStd
{
    class MkDllWrapper
    {
        public delegate void callback_func(string str);
        //public static void logFunc(string log, int time);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InstallCallbacks(int a, callback_func call);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Test_identity(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Test_serialport(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InitDeviceComm(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int CloseDeviceComm(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Ping(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int PingAll(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetTestCountAll(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ConfigureSensor(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ConfigureSensorRF(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetTestInfo(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GlbGetTestNumber(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GlbSetTestNumber(int sensorId, int testNumber);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GlbTestCount(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetRecordedTestsCount(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Arm(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ArmEx(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DisArm(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Download(int a);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DownloadAuto(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Measure(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InitRack(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ResetRack(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int WakeUp(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int InitSensors(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int TestStats(int a, ref datatest dt);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetTestStats(int a, ref datatest dt);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int TestConfiguration(int a, ref testConfigPtr ti);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetTestConfiguration(int a, ref testConfigPtr ti);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SensorStats(int a, ref deviceS dt);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SensorStatsByIdx(int a, ref deviceS dt);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DevSensorCount();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DevRackCount();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ReadConfiguration();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetUsartStatus();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetUdpStatus();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetSensorStatsByIdx(int sensorIdIdx, ref deviceS dt);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetSensorStats(int sensorIdRef, ref deviceS dt);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SetSensorAppStateTemplateEx(int sensorState, int mode);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern void SetSensorAppStateTemplateByIdxEx(int index, int sensorState, int mode);

        [DllImport("kernel32.dll")]
        public static extern bool SetStdHandle(int stdHandle, IntPtr handle);

        [DllImport("kernel32.dll")]
        public static extern bool AllocConsole();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        extern public static IntPtr GetRecordBuffer(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        extern public static void ResetRecordBuffer(int reserved);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        extern public static IntPtr GetRecordFFTBuffer(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        extern public static int LoadListToBuffer(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        extern public static int EndSession();

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern void GenerateListStatistics(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern void ExecuteCorrection(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int WriteDataToDisk(int samplingfq, int mode);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int ReadDataFromDisk(int recinfoId, int mode);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetMemory(int a);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetHouseKeepingInfo(int a);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int HousekeepingAndMemory(int sensorId, ref housekeeping hk);
        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SetHousekeepingAndMemory(int sensorId, ref housekeeping hk);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetHKFullInfo(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int EraseSensorData(int sensorId);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int EraseSensorDataAll(int a);

        [DllImport(@"MolekuComNet.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int GetRTLastIndexPostFilter(int sensorId);

        [StructLayout(LayoutKind.Sequential)]
        public struct housekeeping
        {
            // housekeeping
            public uint iBV;
            public int iTE, iNB, iBP, iMP;
            // memory
            public int MA;
            public int MN;
            public int GH, GL;
            public int VL;
            public int VN;
            public int FS;
            public int NA;
            public int SD;
            public int TW;
            public int PS;
            public int LP;
            public int HP;
            public int CM;
            public int CY;
            public int SX;
            public int SY;
            public int SZ;
            public IntPtr SN; // serial number
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct datatest
        {
            public int startaddr;
            public int endaddr;
            public int len;
            public int testnumber;
            public int sensorid;

            public int seg_total_dwld;
            public int seg_ok;
            public int seg_outofrange;
            public int seg_no_checksum;

            public int testtype;
            public int reftestid;

            public byte state;
            public byte correction_step;
            public byte state_time_elapsed;
            public byte udprecv_dirty;           // dirty flag when udp data is received

            public int smplrate;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct testConfigPtr
        {
            public int testNumber;
            public int activeWVSSet;
            public int testDuration;           // seconds
            public int timerVal;               // seconds
            public int testType;
            public int axes;
            public int AX, AY, AZ;

            public float fftoffsetX;
            public float fftoffsetY;

            public float fftgainX;
            public float fftgainY;

            // second set

            public uint devicetype;
            public uint samplingfq;
            public byte autofft;
            //public System.Int64 sensorsensitivity;

            public byte axetype;
            public byte grangehigh;
            public byte grangelow;
            public byte fwtype;
            public byte fwversion;
            public uint delay; // seconds

            public uint retry_count;
            public float answ_wait;

            public int a2d_AS;
            public int a2d_DS;

            public int a2d_CK;
            public int a2d_CL;
            public int a2d_CM;

            public int a2d_G1;
            public int a2d_G2;
            public int a2d_G3;

            public int ZeroLevel;
            public int TXResend;
            int exporttype;

            public IntPtr testName;
            public IntPtr description;
            public IntPtr activeWVSSetName;
            public IntPtr BRstr;
            public IntPtr BSstr;
            public IntPtr BTstr;
            public IntPtr testFileName;

            public int autozero;
        }

        public static string PtrToStringUtf8(IntPtr ptr) // aPtr is null-terminated
        {
            if (ptr == IntPtr.Zero)
                return "";
            int len = 0;
            while (System.Runtime.InteropServices.Marshal.ReadByte(ptr, len) != 0)
                len++;
            if (len == 0)
                return "";
            byte[] array = new byte[len];
            System.Runtime.InteropServices.Marshal.Copy(ptr, array, 0, len);
            return System.Text.Encoding.UTF8.GetString(array);
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct deviceS
        {
            public int sensor_led_ids;
            public int sensor_fq;
            public int sensor_sensitivity;
            public int sensor_active;  //0 inactive , 1 active 
            public int sensor_app_state;
            public int sensor_rid; // value is pos index not id of the rack
            public int sensor_mode;
            public int sensor_last_index;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct deviceR
        {
            public int rack_led_ids;
            public int rack_fq;
            public int rack_mode;
        }

    }
}
