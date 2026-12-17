using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MolekuGUIDLL.ViewModel
{
    public class MeasurementData : ObservableObject
    {

        public Molecu _MCDC;

        public ObservableCollection<KeyValuePair<int, string>> samplingRatesList = new ObservableCollection<KeyValuePair<int, string>>()
        {
           // new KeyValuePair<int, string> (512, "512 Sa/s"),
            new KeyValuePair<int, string> (512, "512 Sa/s"),
            new KeyValuePair<int, string> (1024, "1024 Sa/s"),
            new KeyValuePair<int, string> (2048, "2048 Sa/s"),
            new KeyValuePair<int, string> (4096, "4096 Sa/s"), 

            //Do to oversampling, and the way we read commands, this is to not get confused. 
            //new KeyValuePair<int, string> (1024, "512 Sa/s"),
            //new KeyValuePair<int, string> (2048, "1024 Sa/s"),
            //new KeyValuePair<int, string> (4096, "2048 Sa/s"),
            //new KeyValuePair<int, string> (8192, "4096 Sa/s"),
            //new KeyValuePair<int, string> (4895, "4895 Sa/s"),
        };
        //200,400,512,600,800,1000,1200,1400,1600,2000,2048,3000,3100,3900,4096,5000,10000,12600,15200,16000,20000,2300

        public ObservableCollection<KeyValuePair<int, string>> SamplingRatesList
        {
            get => samplingRatesList;
            set
            {
                samplingRatesList = value;
                RaisePropertyChanged("SamplingRatesList");
            }
        }

        public ObservableCollection<KeyValuePair<int, string>> recordLenList = new ObservableCollection<KeyValuePair<int, string>>()
        {
            new KeyValuePair<int, string> (3, "3 s"),
            new KeyValuePair<int, string> (5, "5 s"),
            new KeyValuePair<int, string> (10, "10 s"),
            new KeyValuePair<int, string> (20, "20 s"),
            new KeyValuePair<int, string> (30, "30 s"),
            new KeyValuePair<int, string> (60, "60 s"),
            new KeyValuePair<int, string> (90, "90 s"),
            new KeyValuePair<int, string> (120, "120 s"),
            new KeyValuePair<int, string> (180, "180 s"),
            new KeyValuePair<int, string> (240, "240 s"),
            new KeyValuePair<int, string> (300, "300 s"),
            new KeyValuePair<int, string> (360, "360 s"),
            new KeyValuePair<int, string> (480, "480 s"),
            new KeyValuePair<int, string> (600, "600 s"),
        };

        public ObservableCollection<KeyValuePair<int, string>> RecordLenList
        {
            get => recordLenList;
            set
            {
                recordLenList = value;
                RaisePropertyChanged("RecordLenList");
            }
        }

        int selectedRecLen;
        int selectedSampleRate;
        private int recLen;
        bool fft;
        bool autozero;

        public Boolean FFT
        {
            get
            {
                if (_MCDC != null)
                    fft = _MCDC.TestConfiguration.AutoFFT;
                return fft;
            }

            set
            {
                if (_MCDC != null)
                    _MCDC.TestConfiguration.AutoFFT = value;

                Set<bool>(() => this.FFT, ref fft, value);
                RaisePropertyChanged("FFT");
            }
        }


        public Boolean Autozero
        {
            get
            {
                if (_MCDC != null)
                    autozero = _MCDC.TestConfiguration.AutoZero;
                return autozero;
            }

            set
            {
                if (_MCDC != null)
                    _MCDC.TestConfiguration.AutoZero = value;

                Set<bool>(() => this.Autozero, ref autozero, value);
                RaisePropertyChanged("FFT");
            }
        }

        public int RecLen
        {
            get
            {
                if (_MCDC != null)
                    recLen = (int)_MCDC.TestConfiguration.Duration;
                return recLen;
            }

            set
            {
                if (_MCDC != null)
                    _MCDC.TestConfiguration.Duration = value;

                Set<int>(() => this.RecLen, ref recLen, value);
                RaisePropertyChanged("RecLen");
            }
        }

        String testName;

        public String TestName
        {
            get
            {
                if (_MCDC != null)
                    testName = (String) _MCDC.TestConfiguration.TestName;
                return testName;
            }

            set
            {
                if (_MCDC != null)
                    _MCDC.TestConfiguration.TestName = value;

                Set<String>(() => this.TestName, ref testName, value);
                RaisePropertyChanged("TestName");
            }
        }

        public int SelectedRecLen
        {
            get
            {
                if (_MCDC != null)
                    selectedRecLen = (int)_MCDC.TestConfiguration.Duration;
                return selectedRecLen;
            }

            set
            {
                if (_MCDC != null)
                    _MCDC.TestConfiguration.Duration = value;

                Set<int>(() => this.SelectedRecLen, ref selectedRecLen, value);
                RaisePropertyChanged("SelectedRecLen");
            }
        }

        public int SelectedSampleRate
        {
            get
            {

                if (_MCDC != null)
                    selectedSampleRate = (int) _MCDC.TestConfiguration.SamplingFrequency;
                return selectedSampleRate;
            }

            set
            {
                if (_MCDC != null)
                {
                    _MCDC.TestConfiguration.SamplingFrequency = (uint)value;

                    switch (value)
                    {
                        case 512:
                            _MCDC.TestConfiguration.CK = Properties.Settings.Default.CK_512;//  0x06;
                            _MCDC.TestConfiguration.CL = Properties.Settings.Default.CL_512;
                            break;
                        case 1024:
                            _MCDC.TestConfiguration.CK = Properties.Settings.Default.CK_1024;
                            _MCDC.TestConfiguration.CL = Properties.Settings.Default.CL_1024;
                            break;
                        case 2048:
                            _MCDC.TestConfiguration.CK = Properties.Settings.Default.CK_2048;
                            _MCDC.TestConfiguration.CL = Properties.Settings.Default.CL_2048;
                            break;
                        case 4096:
                            _MCDC.TestConfiguration.CK = Properties.Settings.Default.CK_4096;
                            _MCDC.TestConfiguration.CL = Properties.Settings.Default.CL_4096;
                            break;

                    }
                }

                Set<int>(() => this.SelectedSampleRate, ref selectedSampleRate, value);
                RaisePropertyChanged("SelectedSampleRate");
            }
        }

    }
}
