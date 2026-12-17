using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace MolekuGUIDLL.ViewModel
{

    public class SensorHW : ObservableObject
    {
        int id;
        double sensitivity;
        int sx, sy, sz; // sensor sensitivity
        int flashSize; // flash size
        long sensorID;
        String type;
        long refChannel;
        private int frequency;
        float batteryLevel;
        float memoryRemaining;
        float batteryVoltage;
        float temperature;

        int recordingsCount;

        String node;
        String orientation;
        String label;
        private int status;
        private bool _isEnabled;
        public Molecu _MCDC;

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                Set<bool>(() => this.IsEnabled, ref _isEnabled, value);
                Console.WriteLine("Val: id : " + id + " sensorID:" + sensorID);

                if ((_MCDC!=null)&&(_MCDC.Sensors[id] != null))
                {
                    _MCDC.Sensors[id].Enabled = value;
                    Console.WriteLine("Val: id : " + id + " Set");
                }

                this.RaisePropertyChanged(() => IsEnabled);
            }
        }

        public int Id
        {
            get => id;
            set => Set<int>(() => this.Id, ref id, value);            
        }

        public int DisplayId
        {
            get => id + 1;
        }
        public double Sensitivity
        {
            get => sensitivity;
            set => Set<double>(() => this.Sensitivity, ref sensitivity, value);
        }

        public int SX
        {
            get => sx;
            set => Set<int>(() => this.SX, ref sx, value);
        }

        public int SY
        {
            get => sy;
            set => Set<int>(() => this.SY, ref sy, value);
        }

        public int SZ
        {
            get => sz;
            set => Set<int>(() => this.SZ, ref sz, value);
        }
        public int FlashSize
        {
            get => flashSize;
            set => Set<int>(() => this.FlashSize, ref flashSize, value);
        }

        public int RecordingsCount
        {
            get
            {
                recordingsCount = _MCDC.Sensors[id].RecordingsCount;
                return recordingsCount;
            }

            set => Set<int>(() => this.RecordingsCount, ref recordingsCount, value);
        }

        public String Type
        {
            get
            {
                type = _MCDC.Sensors[id].Type;
                return type;
            }

            set
            {
                Set<String>(() => this.Type, ref type, value);
                _MCDC.Sensors[id].Type = value;
                this.RaisePropertyChanged(() => Type);
            }
        }

        public String Node
        {
            get
            {
                node = _MCDC.Sensors[id].Node;
                return node;
            }

            set
            {
                Set<String>(() => this.Node, ref node, value);
                _MCDC.Sensors[id].Node = value;
                this.RaisePropertyChanged(() => Node);
            }
        }

        public String Orientation
        {
            get
            {
                orientation = _MCDC.Sensors[id].Orientation;
                return orientation;
            }
            set
            {
                Set<String>(() => this.Orientation, ref orientation, value);
                _MCDC.Sensors[id].Orientation = value;
                this.RaisePropertyChanged(() => Orientation);
            }
        }

        public long RefChannel
        {
            get => refChannel;
            set => Set<long>(() => this.RefChannel, ref refChannel, value);
        }

        public float BatteryLevel
        {
            get => batteryLevel = _MCDC.Sensors[id].housekeepingMemory.BatteryLevel;            
            set => Set<float>(() => this.BatteryLevel, ref batteryLevel, value);
        }

        public float MemoryRemaining
        {
            get => memoryRemaining = _MCDC.Sensors[id].housekeepingMemory.MemoryRemaining;
            set => Set<float>(() => this.MemoryRemaining, ref memoryRemaining, value);
        }

        public float BatteryVoltage
        {
            get => batteryVoltage = _MCDC.Sensors[id].housekeepingMemory.BatteryVoltage;
            set => Set<float>(() => this.BatteryVoltage, ref batteryVoltage, value);
        }

        public float Temperature
        {
            get => temperature = _MCDC.Sensors[id].housekeepingMemory.Temperature;
            set => Set<float>(() => this.Temperature, ref temperature, value);
        }

        public long SensorID
        {
            get => sensorID;
            set => Set<long>(() => this.SensorID, ref sensorID, value);
        }

        public String SensorIDStr
        {
            get => sensorID.ToString("X4");
        }

        public String Label
        {
            get
            {
                label = _MCDC.Sensors[id].Label;
                return label;
            }

            set
            {
                Set<String>(() => this.Label, ref label, value);
                _MCDC.Sensors[id].Label = value;
                this.RaisePropertyChanged(() => Label);
            }
        }

        public int Status
        {
            get => status = (int) _MCDC.Sensors[id].Status;
            set
            {
                Set<int>(() => this.Status, ref status, value);
                this.RaisePropertyChanged(() => Status);
            }
        }


        

        public int Frequency
        {
            get
            {
                frequency = _MCDC.Sensors[id].Frequency;
                return frequency;
            }
            set
            {
                Set<int>(() => this.Frequency, ref frequency, value);
                _MCDC.Sensors[id].Frequency = value;
                this.RaisePropertyChanged(() => Frequency);
            }
        }

        public String FrequencyStr
        {
            get => Frequency.ToString("D4");  // Displays as dec format like "0512"
        }

    }
}
