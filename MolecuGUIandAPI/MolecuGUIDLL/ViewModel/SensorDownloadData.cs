using GalaSoft.MvvmLight;

namespace MolekuGUIDLL.ViewModel
{
    public class SensorDownloadData: ObservableObject
    {
        int sensorID;
        double sensitivity;
        float sx, sy, sz; // sensor sensitivity on each axe
        public int recordingNumber;
        private int status;

        int segTotal;
        int segOk;
        float completedRatio;

        private bool updateVisual;
        public bool UpdateVisual
        {
            get => updateVisual;
            set
            {
                Set<bool>(() => this.UpdateVisual, ref updateVisual, value);
                this.RaisePropertyChanged(() => UpdateVisual);
            }
        }

        public SensorDownloadData(int sensorID, double sensitivity, int recordingNumber, int sx, int sy, int sz)
        {
            SensorID = sensorID;
            Sensitivity = sensitivity;
            RecordingNumber = recordingNumber;
            updateVisual = false;

            SX = sx;
            SY = sy;
            SZ = sz;
        }

        public SensorDownloadData(int sensorID, double sensitivity, int recordingNumber, int sx, int sy, int sz, bool updateVisual)
        {
            SensorID = sensorID;
            Sensitivity = sensitivity;
            RecordingNumber = recordingNumber;
            UpdateVisual = updateVisual;

            SX = sx;
            SY = sy;
            SZ = sz;
        }


        public SensorDownloadData(int sensorID, double sensitivity, int recordingNumber)
        {
            SensorID = sensorID;
            Sensitivity = sensitivity;
            RecordingNumber = recordingNumber;
            updateVisual = false;
        }

        public SensorDownloadData(int sensorID, double sensitivity, int recordingNumber, bool updateVisual)
        {
            SensorID = sensorID;
            Sensitivity = sensitivity;
            RecordingNumber = recordingNumber;
            UpdateVisual = updateVisual;
        }

        public int SegTotal
        {
            get => segTotal;
            set
            {
                Set<int>(() => this.SegTotal, ref segTotal, value);
                completedRatio = (float) (float) segOk / ((float) (segTotal)) * 100.0f;
                Set<float>(() => this.CompletedRatio, ref completedRatio, completedRatio);
                this.RaisePropertyChanged(() => SegTotal);
                this.RaisePropertyChanged(() => CompletedRatio);
            }
        }

        public int SegOk
        {
            get => segOk;
            set
            {
                Set<int>(() => this.SegOk, ref segOk, value);
                completedRatio = (float)(float)segOk / ((float)(segTotal)) * 100.0f;
                Set<float>(() => this.CompletedRatio, ref completedRatio, completedRatio);
                this.RaisePropertyChanged(() => SegOk);
                this.RaisePropertyChanged(() => CompletedRatio);
            }
        }

        public float CompletedRatio
        {
            get => completedRatio;
            set
            {
                Set<float>(() => this.CompletedRatio, ref completedRatio, value);
                this.RaisePropertyChanged(() => CompletedRatio);
            }
        }

        public int SensorID
        {
            get => sensorID;
            set
            {
                Set<int>(() => this.SensorID, ref sensorID, value);
                this.RaisePropertyChanged(() => SensorID);
            }
        }

        public double Sensitivity
        {
            get => sensitivity;
            set
            {
                Set<double>(() => this.Sensitivity, ref sensitivity, value);
                this.RaisePropertyChanged(() => Sensitivity);
            }
        }

        public int RecordingNumber
        {
            get => recordingNumber;
            set
            {
                Set<int>(() => this.RecordingNumber, ref recordingNumber, value);
                this.RaisePropertyChanged(() => RecordingNumber);
            }
        }

        public int Status
        {
            get => status;
            set
            {
                Set<int>(() => this.Status, ref status, value);
                this.RaisePropertyChanged(() => Status);
            }
        }

        public float SX
        {
            get => sx;
            set
            {
                Set<float>(() => this.SX, ref sx, value);
                this.RaisePropertyChanged(() => SX);
            }
        }

        public float SY
        {
            get => sy;
            set
            {
                Set<float>(() => this.SY, ref sy, value);
                this.RaisePropertyChanged(() => SY);
            }
        }
        public float SZ
        {
            get => sz;
            set
            {
                Set<float>(() => this.SZ, ref sz, value);
                this.RaisePropertyChanged(() => SZ);
            }
        }


    }
}
