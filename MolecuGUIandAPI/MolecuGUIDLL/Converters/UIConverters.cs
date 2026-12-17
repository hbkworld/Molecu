using MolekuGUIDLL.ViewModel;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MolekuGUIDLL.Converters
{
    public class NumericOnlyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value; // No conversion needed for binding
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string strValue)
            {
                // Remove non-numeric characters
                string numericValue = new string(strValue.Where(char.IsDigit).ToArray());
                return numericValue;
            }
            return value;
        }
    }

    public class ConnectionStateImagesConverters : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

            if ((Application.Current == null) || (Application.Current.MainWindow == null))
                return System.Drawing.Brushes.Transparent;
            int intValue = (int) value;

            switch (intValue)
            {
                case 1:
                    return Application.Current.MainWindow.Resources["GreenCircleShape"];

                case -1:
                    return Application.Current.MainWindow.Resources["RedCircleShape"];

                default:
                    return Application.Current.MainWindow.Resources["GrayCircleShape"];
            }
           
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class MasterStateImagesConverters : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((Application.Current == null) || (Application.Current.MainWindow == null))
                return System.Drawing.Brushes.Transparent;

            int intValue = (int)value;

            switch (intValue)
            {
                case (int)MolecuAPINetStd.Status.ST_Active:
                    return Application.Current.MainWindow.Resources["GreenCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Armed:
                    return Application.Current.MainWindow.Resources["BlueCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Busy:
                    return Application.Current.MainWindow.Resources["OrangeCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Downloading:
                    return Application.Current.MainWindow.Resources["YellowCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Running:
                    return Application.Current.MainWindow.Resources["YellowCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Setting:
                    return Application.Current.MainWindow.Resources["YellowCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_Error:
                    return Application.Current.MainWindow.Resources["RedCircleShape"];
                case (int)MolecuAPINetStd.Status.ST_RealTime:
                    return Application.Current.MainWindow.Resources["AquaCircleShape"];
                    break;
                default:
                case (int)MolecuAPINetStd.Status.ST_None:
                    return Application.Current.MainWindow.Resources["GrayCircleShape"];
            }

        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class SensorStateImagesConverters : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((Application.Current == null) || (Application.Current.MainWindow == null))
                return System.Drawing.Brushes.Transparent;

            int intValue = (int)value;

            switch (intValue)
            {
                case (int)MolecuAPINetStd.SensorStatus.ST_Configured:
                    return Application.Current.MainWindow.Resources["GreenCircleShape"];
                case (int)MolecuAPINetStd.SensorStatus.ST_Active:
                    return Application.Current.MainWindow.Resources["BlueCircleShape"];
                case (int)MolecuAPINetStd.SensorStatus.ST_Busy:
                    return Application.Current.MainWindow.Resources["OrangeCircleShape"];
                case (int)MolecuAPINetStd.SensorStatus.ST_Error:
                    return Application.Current.MainWindow.Resources["RedCircleShape"];
                default:
                case (int)MolecuAPINetStd.SensorStatus.ST_None:
                    return Application.Current.MainWindow.Resources["GrayCircleShape"];
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }


}
