using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using System;

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MolekuGUIDLL.ViewModel
{

    public class RecordingsEntity : ObservableObject
    {

        int id;
        String recordName;
        String recordFileName;
        String recordFileNameFFT;
        String recordDate;
        String recordInfo;
        private int duration;
        private int samplingRate;
        private string status;
        private string statusFFT;
        private string syncstatus;
        private string sensorsInfo;

        public Molecu _MCDC;

        public RecordingsEntity(Molecu mCDC, int id, string recordName, string recordFileName, string recordFileNameFFT, string recordDate, string recordInfo, int duration, int samplingRate, string status, string statusFFT, string syncstatus, string sensorsInfo)
        {
            _MCDC = mCDC;
            Id = id;
            RecordName = recordName;
            RecordFileName = recordFileName;
            RecordFileNameFFT = recordFileNameFFT;
            RecordDate = recordDate;
            RecordInfo = recordInfo;
            Duration = duration;
            SamplingRate = samplingRate;
            Status = status;
            StatusFFT = statusFFT;
            SyncStatus = syncstatus;
            SensorsInfo = sensorsInfo;
        }

        public int Id
        {
            get => id;
            set => Set<int>(() => this.Id, ref id, value);
        }
        public String RecordName
        {
            get => recordName;
            set
            {
                Set<String>(() => this.RecordName, ref recordName, value);
                this.RaisePropertyChanged(() => RecordName);
            }
        }

        public String RecordFileName
        {
            get => recordFileName;
            set
            {
                    Set<String>(() => this.RecordFileName, ref recordFileName, value);
                    this.RaisePropertyChanged(() => RecordFileName);
                
            }
        }

        public String RecordFileNameFFT
        {
            get => recordFileNameFFT;
            set
            {
                Set<String>(() => this.RecordFileNameFFT, ref recordFileNameFFT, value);
                this.RaisePropertyChanged(() => RecordFileNameFFT);
            }
        }

        public String SensorsInfo
        {
            get => sensorsInfo;
            set
            {
                Set<String>(() => this.SensorsInfo, ref sensorsInfo, value);
                this.RaisePropertyChanged(() => SensorsInfo);
            }
        }

        public String RecordDate
        {
            get => recordDate;
            set
            {
                Set<String>(() => this.RecordDate, ref recordDate, value);
                this.RaisePropertyChanged(() => RecordDate);
            }
        }

        public String RecordInfo
        {
            get => recordInfo;
            set
            {
                Set<String>(() => this.RecordInfo, ref recordInfo, value);
                this.RaisePropertyChanged(() => RecordInfo);
            }
        }

        public int Duration
        {
            get => duration;
            set
            {
                Set<int>(() => this.Duration, ref duration, value);
                this.RaisePropertyChanged(() => Duration);
            }
        }

        public int SamplingRate
        {
            get => samplingRate;
            set
            {
                Set<int>(() => this.SamplingRate, ref samplingRate, value);
                this.RaisePropertyChanged(() => SamplingRate);
            }
        }

        public String Status
        {
            get => status;
            set
            {
                Set<String>(() => this.Status, ref status, value);
                this.RaisePropertyChanged(() => Status);
            }
        }

        public String StatusFFT
        {
            get => statusFFT;
            set
            {
                Set<String>(() => this.StatusFFT, ref statusFFT, value);
                this.RaisePropertyChanged(() => StatusFFT);
            }
        }

        public String SyncStatus
        {
            get => syncstatus;
            set
            {
                Set<String>(() => this.SyncStatus, ref syncstatus, value);
                this.RaisePropertyChanged(() => SyncStatus);
            }
        }

    }
}
