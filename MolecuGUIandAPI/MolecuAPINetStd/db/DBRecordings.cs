using LiteDB;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

//using System.Data.SQLite;

namespace MolecuAPINetStd.db
{
    public class ChannelPersistentInfo
    {
        public int id;
        public int sid;  // index 
        internal long sensorID;   // SensorID

        internal float batteryLevel;
        internal float temperature;
        internal float batteryVoltage;

        internal int battRechargeCount;
        internal string serialNumber;
        internal int sx, sy, sz;

        internal float memoryRemaining;

        internal bool enabled;

        //not actually used in hte process. Just for user reference
        internal String node;
        internal String orientation;
        internal String label;
        internal String type;

        public int Id
        {
            get { return id; }
            set { id = value; }
        }

        // Getter and Setter for sid
        public int Sid
        {
            get { return sid; }
            set { sid = value;}
        }

        // Getter and Setter for sensorID
        public long SensorID
        {
            get { return sensorID; }
            set { sensorID = value; }
        }
        // Getter and Setter for batteryLevel
        public float BatteryLevel
        {
            get { return batteryLevel; }
            set { batteryLevel = value; }
        }

        // Getter and Setter for temperature
        public float Temperature
        {
            get { return temperature; }
            set { temperature = value; }
        }

        // Getter and Setter for batteryVoltage
        public float BatteryVoltage
        {
            get { return batteryVoltage; }
            set { batteryVoltage = value; }
        }

        // Getter and Setter for battRechargeCount
        public int BattRechargeCount
        {
            get { return battRechargeCount; }
            set { battRechargeCount = value; }
        }

        // Getter and Setter for serialNumber
        public string SerialNumber
        {
            get { return serialNumber; }
            set { serialNumber = value; }
        }

        // Getter and Setter for sx
        public int Sx
        {
            get { return sx; }
            set { sx = value; }
        }

        // Getter and Setter for sy
        public int Sy
        {
            get { return sy; }
            set { sy = value; }
        }

        // Getter and Setter for sz
        public int Sz
        {
            get { return sz; }
            set { sz = value; }
        }

        // Getter and Setter for memoryRemaining
        public float MemoryRemaining
        {
            get { return memoryRemaining; }
            set { memoryRemaining = value; }
        }

        // Getter and Setter for enabled
        public bool Enabled
        {
            get { return enabled; }
            set { enabled = value; }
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

        // Getter and Setter for label
        public string Label
        {
            get { return label; }
            set { label = value; }
        }

        // Getter and Setter for type
        public string Type
        {
            get { return type; }
            set { type = value; }
        }

        public override string ToString()
        {
            return $"ChannelPersistentInfo: \n" +
                   $"  sid: {Sid}\n" +
                   $"  sensorID: {sensorID}\n" +
                   $"  batteryLevel: {batteryLevel}\n" +
                   $"  temperature: {temperature}\n" +
                   $"  batteryVoltage: {batteryVoltage}\n" +
                   $"  battRechargeCount: {battRechargeCount}\n" +
                   $"  serialNumber: {serialNumber}\n" +
                   $"  sx: {sx}\n" +
                   $"  sy: {sy}\n" +
                   $"  sz: {sz}\n" +
                   $"  memoryRemaining: {memoryRemaining}\n" +
                   $"  enabled: {enabled}\n" +
                   $"  node: {node}\n" +
                   $"  orientation: {orientation}\n" +
                   $"  label: {label}\n" +
                   $"  type: {type}";
        }
    }


    public class RecSensorInfo
    {
        private int sensorId;
        private int sensitivity;
        private int testNumber;
        private int fftTestNumber;

        private string orientation;
        private string node;
        private string type;
        private string label;

        private int frequency;
        // Success -> Present on the sensor
        // Erased -> Erased from sensor
        private string status;        

        public RecSensorInfo(int sensorId, int sensitivity, int frequency, int testNumber, int fftTestNumber, string orientation, string status, string node, string type, string label)
        {
            this.sensorId = sensorId;
            this.sensitivity = sensitivity;
            this.testNumber = testNumber;
            this.fftTestNumber = fftTestNumber;
            this.orientation = orientation;
            this.frequency = frequency;
            this.status = status;

            this.node = node;
            this.type = type;
            this.label = label;
        }

        public String Node
        {
            get { return node; }
            set { node = value; }
        }

        public String Type
        {
            get { return type; }
            set { type = value; }
        }

        public String Label
        {
            get { return label; }
            set { label = value; }
        }

        public int SensorId
        {
            get { return sensorId; }
            set { sensorId = value; }
        }

        public int Sensitivity
        {
            get { return sensitivity; }
            set { sensitivity = value; }
        }

        public int TestNumber
        {
            get { return testNumber; }
            set { testNumber = value; }
        }

        public int FFTTestNumber
        {
            get { return fftTestNumber; }
            set { fftTestNumber = value; }
        }

        public string Orientation
        {
            get { return orientation; }
            set { orientation = value; }
        }

        public string Status
        {
            get { return status; }
            set { status = value; }
        }


        public int Frequency
        {
            get { return frequency; }
            set { frequency = value; }
        }

        public override string ToString()
        {
            return $"Sensor Id: {SensorId:X4}\n" +
                   $"Sensitivity: {Sensitivity}\n" +
                   $"Test Number: {TestNumber}\n" +
                   $"FFT Test Number: {FFTTestNumber}\n" +
                   $"Channel FQ: {Frequency:X4}\n" +
                   $"Orientation: {Orientation}\n" +
                   $"Status: {Status}\n" +
                   $"Node: {Node}\n" +
                   $"Type: {Type}\n" +
                   $"Label: {Label}\n";
        }
    }

    public class RecordSensorData
    {
        private int id;
        private string testName;
        private string testFileName; 
        private string testFileNameFFT;
        private int duration;
        private int samplingRate;
        private DateTime recordingDate;
        // 
        private string recordInfo;

        public List<RecSensorInfo> sensorInfo = new List<RecSensorInfo>();
        public List<RecSensorInfo> SensorInfo
        {
            get { return sensorInfo; }
            set { sensorInfo = value; }
        }
        public string TestFileName
        {
            get { return testFileName; }
            set { testFileName = value; }
        }

        public string TestFileNameFFT
        {
            get { return testFileNameFFT; }
            set { testFileNameFFT = value; }
        }

        public int Id
        {
            get { return id; }
            set { id = value; }
        }

        public string TestName
        {
            get { return testName; }
            set { testName = value; }
        }

        public int Duration
        {
            get { return duration; }
            set { duration = value; }
        }

        public int SamplingRate
        {
            get { return samplingRate; }
            set { samplingRate = value; }
        }

        public DateTime RecordingDate
        {
            get { return recordingDate; }
            set { recordingDate = value; }
        }

        public void AddSensorInfo(RecSensorInfo sensorInfo)
        {
            this.sensorInfo.Add(sensorInfo);
        }

        public string RecordInfo
        {
            get { return recordInfo; }
            set { recordInfo = value; }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Id: {Id}");
            sb.AppendLine($"Test Name: {TestName}");
            sb.AppendLine($"TestFileName: {TestFileName}");
            sb.AppendLine($"TestFileNameFFT: {TestFileNameFFT}");
            sb.AppendLine($"Duration: {Duration}");
            sb.AppendLine($"Sampling Rate: {SamplingRate}");
            sb.AppendLine($"Recording Date: {RecordingDate}");            

            sb.AppendLine("Sensor Info:");
            foreach (RecSensorInfo sensor in sensorInfo)
            {
                sb.AppendLine(sensor.ToString());
            }

            return sb.ToString();
        }
        public string SMembers { 
            get => ToStringMembers(); 
        }

        public string ToStringMembers()
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("Sensor Info:");
            foreach (RecSensorInfo sensor in sensorInfo)
            {
                sb.AppendLine(sensor.ToString());
            }

            return sb.ToString();
        }

        public string ToStringHeader()
        {
            StringBuilder recordInfo = new StringBuilder();

            recordInfo.AppendFormat("ID: {0}, ", id);
            recordInfo.AppendFormat("Test Name: {0}, ", testName);
            recordInfo.AppendFormat("Test File Name: {0}", testFileName);
            recordInfo.AppendFormat("Duration: {0}, ", duration);
            recordInfo.AppendFormat("Sampling Rate: {0}, ", samplingRate);
            recordInfo.AppendFormat("Recording Date: {0} ", recordingDate);
            recordInfo.AppendFormat("Number Of Sensors: {0}", sensorInfo.Count);


            return recordInfo.ToString();
        }
    }



    public class SensorDataRepository
    {
        private const string DatabaseFileName = "sensordataLiteDB_v05.db";
        private readonly LiteDatabase _database;

        private static SensorDataRepository instance;
        
        private static readonly object lockObject = new object();

        private readonly SortedList<int, RecordSensorData> DBMeasurementsList = new SortedList<int, RecordSensorData>();
        private readonly SortedList<int, ChannelPersistentInfo> DBChannelList = new SortedList<int, ChannelPersistentInfo>();

        private static object syncObject = new object();

        public SortedList<int, RecordSensorData> getDBMeasurementList()
        {
            return DBMeasurementsList;
        }

        public SortedList<int, ChannelPersistentInfo> getDBChannelPersistentDataList()
        {
            return DBChannelList;
        }

        public SensorDataRepository()
        {
            string databasePath = "";
            try
            {
                // Get the path to the database file
                databasePath = Path.Combine(Directory.GetCurrentDirectory(), DatabaseFileName);
            }
            catch (Exception ex) { }

            // Initialize the LiteDB database
            try
            {
                _database = new LiteDatabase(databasePath);
            }
            catch (Exception ex) { }

            if (_database == null) return;
            InitializeDatabase();
        }

        public static SensorDataRepository Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (lockObject)
                    {
                        if (instance == null)
                        {
                            instance = new SensorDataRepository();
                        }
                    }
                }

                // Make sure we have reloaded the date
                instance.Refresh();
                return instance;
            }
        }

        public static SensorDataRepository InstancePreserve
        {
            get
            {
                if (instance == null)
                {
                    lock (lockObject)
                    {
                        if (instance == null)
                        {
                            instance = new SensorDataRepository();
                        }
                    }
                }

                // Make sure we have reloaded the date
                return instance;
            }
        }

        public void InitializeDatabase()
        {
            if (_database == null) return;
            // Get the RecordSensorData collection
            var sensorDataCollection = _database.GetCollection<RecordSensorData>();
            var channelDataCollection = _database.GetCollection<ChannelPersistentInfo>();

            // Create indexes (if required)
            sensorDataCollection.EnsureIndex(x => x.Id);
            channelDataCollection.EnsureIndex(x => x.Id);

            // No need to explicitly create the collection or schema in LiteDB

            // Note: LiteDB uses automatic schema creation, so you don't need to create the table explicitly

            // No need to create the RecordSensorData table
        }

        public void InsertSensorData(RecordSensorData sensorData)
        {
            if (_database == null) return;
            lock (syncObject)
            {
                // Get the RecordSensorData collection
                var sensorDataCollection = _database.GetCollection<RecordSensorData>();

                //var json = JsonConvert.SerializeObject(sensorData.sensorInfo);

                //String sensorInfoJson = JsonConvert.SerializeObject(sensorData.sensorInfo);
                BsonValue bsonValue = JsonConvert.SerializeObject(sensorData.sensorInfo);
                // Convert the JSON string to a BsonValue
                //var bsonValue = new BsonValue(sensorInfoJson);

                // Set the BsonValue to the recordInfo field
                sensorData.RecordInfo = bsonValue;

                // Insert the sensor data
                sensorDataCollection.Insert(sensorData);
            }

        }

        public void InsertChannelData(ChannelPersistentInfo channelData)
        {
            if (_database == null) return;
            lock (syncObject)
            {
                // Get the ChannelPersistent collection
                var channelDataCollection = _database.GetCollection<ChannelPersistentInfo>();

                // Insert the sensor data
                channelDataCollection.Insert(channelData);
            }
        }


        /*
         * This only updates new TestFileName
         */
        public void UpdateSensorData(RecordSensorData updatedSensorData)
        {
            if (_database == null) return;

            lock (syncObject)
            {
                // Get the RecordSensorData collection
                var sensorDataCollection = _database.GetCollection<RecordSensorData>();

                // Find the existing record to update
                var existingSensorData = sensorDataCollection.FindOne(x => x.Id == updatedSensorData.Id);

                if (existingSensorData != null)
                {
                    // Update the fields of the existing record with the new values

                    existingSensorData.TestFileName = updatedSensorData.TestFileName;

                    foreach (RecSensorInfo rec in existingSensorData.SensorInfo)
                        rec.Status = "Saved";

                    //Reserialize with updated record sensor status
                    existingSensorData.RecordInfo = JsonConvert.SerializeObject(existingSensorData.SensorInfo);

                    //existingSensorData.RecordInfo = JsonConvert.SerializeObject(updatedSensorData.sensorInfo);
                    //existingSensorData.Timestamp = DateTime.Now; // Update the timestamp with the current date and time

                    // Update the record in the collection
                    sensorDataCollection.Update(existingSensorData);
                }
            }
        }

        /*
 * This only updates new TestFileName
 */
        public void UpdateSensorDataFFT(RecordSensorData updatedSensorData)
        {
            if (_database == null) return;

            lock (syncObject)
            {
                // Get the RecordSensorData collection
                var sensorDataCollection = _database.GetCollection<RecordSensorData>();

                // Find the existing record to update
                var existingSensorData = sensorDataCollection.FindOne(x => x.Id == updatedSensorData.Id);

                if (existingSensorData != null)
                {
                    // Update the fields of the existing record with the new values

                    existingSensorData.TestFileNameFFT = updatedSensorData.TestFileNameFFT;


                    //existingSensorData.RecordInfo = JsonConvert.SerializeObject(updatedSensorData.sensorInfo);
                    //existingSensorData.Timestamp = DateTime.Now; // Update the timestamp with the current date and time

                    // Update the record in the collection
                    sensorDataCollection.Update(existingSensorData);
                }
            }
        }

        /*
         * This only updates new Status of a test
         */
        public void UpdateSensorDataEx(RecordSensorData updatedSensorData)
        {
            if (_database == null) return;

            lock (syncObject)
            {
                // Get the RecordSensorData collection
                var sensorDataCollection = _database.GetCollection<RecordSensorData>();

                // Find the existing record to update
                var existingSensorData = sensorDataCollection.FindOne(x => x.Id == updatedSensorData.Id);

                if (existingSensorData != null)
                {
                    // Update the fields of the existing record with the new values

                    // existingSensorData.TestFileName = updatedSensorData.TestFileName;

                    existingSensorData.RecordInfo = JsonConvert.SerializeObject(updatedSensorData.SensorInfo);
                    //existingSensorData.Timestamp = DateTime.Now; // Update the timestamp with the current date and time

                    // Update the record in the collection
                    //BsonValue bsonValue = JsonConvert.SerializeObject(sensorData.sensorInfo);
                    //sensorData.RecordInfo = bsonValue;

                    sensorDataCollection.Update(existingSensorData);
                }
            }
        }


        /*
         * This only updates new TestFileName
         */
        public void UpdateChannleData(ChannelPersistentInfo updatedChannelData)
        {
            if (_database == null) return;
            lock (syncObject)
            {
                // Get the RecordSensorData collection
                var sensorDataCollection = _database.GetCollection<ChannelPersistentInfo>();

                // Find the existing record to update
               // var existingSensorData = sensorDataCollection.FindOne(x => x.SensorID == updatedChannelData.SensorID);
                var existingSensorData = sensorDataCollection.FindOne(x => x.Sid == updatedChannelData.Sid);

                if (existingSensorData != null)
                {
                    // Update the fields of the existing record with the new values
                    // existingSensorData.TestFileName = updatedChannelData.TestFileName;                
                    existingSensorData.batteryLevel = updatedChannelData.BatteryLevel;
                    existingSensorData.temperature = updatedChannelData.Temperature;
                    existingSensorData.batteryVoltage = updatedChannelData.BatteryVoltage;
                    existingSensorData.battRechargeCount = updatedChannelData.BattRechargeCount;
                    existingSensorData.serialNumber = updatedChannelData.SerialNumber;
                    existingSensorData.sx = updatedChannelData.Sx;
                    existingSensorData.sy = updatedChannelData.Sy;
                    existingSensorData.sz = updatedChannelData.Sz;
                    existingSensorData.memoryRemaining = updatedChannelData.MemoryRemaining;
                    existingSensorData.enabled = updatedChannelData.Enabled;
                    existingSensorData.node = updatedChannelData.Node;
                    existingSensorData.orientation = updatedChannelData.Orientation;
                    existingSensorData.label = updatedChannelData.Label;
                    existingSensorData.type = updatedChannelData.Type;
                    // existingSensorData.id = updatedChannelData.id;
                    existingSensorData.sensorID = updatedChannelData.SensorID;

                    // Update the record in the collection
                    bool ret = sensorDataCollection.Update(existingSensorData);

                    int a = 1;
                }
            }
        }

        public List<RecordSensorData> GetSensorDataByTestName(string testName)
        {
            if (_database == null) return null;
            List<RecordSensorData> matchingData = new List<RecordSensorData>();

            var sensorDataCollection = _database.GetCollection<RecordSensorData>();
            var query = Query.EQ("TestName", testName);
            var results = sensorDataCollection.Find(query);

            foreach (var result in results)
            {
                matchingData.Add(result);
            }

            return matchingData;
        }

        public List<string> GetAllSensorData()
        {
            if (_database == null) return null;

            var sensorDataCollection = _database.GetCollection<RecordSensorData>();            
            var sensorDataList = sensorDataCollection.FindAll();

            List<string> results = new List<string>();

            foreach (var sensorData in sensorDataList)
            {
                string info = $"{sensorData.TestName} - {sensorData.Duration}";
                results.Add(info);
            }

            return results;
        }

        public void Refresh()
        {
            if (_database == null) return;
            lock (syncObject)
            {
                var sensorDataCollection = _database.GetCollection<RecordSensorData>();
                var sensorDataList = sensorDataCollection.FindAll();
                //var sensorDataList = sensorDataCollection.Include(x => x.sensorInfo).FindAll();
                DBMeasurementsList.Clear();
                foreach (var sensorData in sensorDataList)
                {
                    try
                    {
                        sensorData.sensorInfo = JsonConvert.DeserializeObject<List<RecSensorInfo>>(sensorData.RecordInfo);
                    }catch(Exception Ex)
                    {
                        sensorData.sensorInfo = new List<RecSensorInfo>();
                    }
                    DBMeasurementsList.Add(sensorData.Id, sensorData);
                }

                var channelDataCollection = _database.GetCollection<ChannelPersistentInfo>();
                var channelDataList = channelDataCollection.FindAll();

                DBChannelList.Clear();
                foreach (var channelData in channelDataList)
                {
                    DBChannelList.Add(channelData.Sid, channelData);
                }
            }
            // DBChannelList = channelDataList.ToDictionary(channelData => channelData.Sid, channelData => channelData);
            return ;
        }

        public List<string> GetAllSensorData2()
        {
            if (_database == null) return null;

            ILiteCollection<RecordSensorData> sensorDataCollection = _database.GetCollection<RecordSensorData>();
            IEnumerable<RecordSensorData> sensorDataList = sensorDataCollection.FindAll();

            List<string> results = sensorDataList.Select(sensorData => $"{sensorData.TestName} - {sensorData.RecordingDate}").ToList();

            return results;
        }

        public bool DeleteRSDEntry(int id)
        {
            if (_database == null) return false;
            var sensorDataCollection = _database.GetCollection<RecordSensorData>();

            if (sensorDataCollection.Exists(Query.EQ("_id", id))){
                var result = sensorDataCollection.Delete(id);

                if (result)
                {
                    // Record deleted successfully
                    return DBMeasurementsList.Remove(id);
                }
                else
                {
                    // Failed to delete the record
                    // Handle the error or display a message as needed
                    return false;
                }                
            }
            return false;
        }

        public bool DeleteCPDEntry(int id)
        {
            if (_database == null) return false;
            var channelDataCollection = _database.GetCollection<ChannelPersistentInfo>();

            if (channelDataCollection.Exists(Query.EQ("_id", id)))
            {
                var result = channelDataCollection.Delete(id);

                if (result)
                {
                    // Record deleted successfully
                    return DBChannelList.Remove(id);
                }
                else
                {
                    // Failed to delete the record
                    // Handle the error or display a message as needed
                    return false;
                }
            }
            return false;
        }


    }

}
