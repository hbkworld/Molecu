using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Wpf;
using ScottPlot.WPF;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MolekuGUIDLL
{
    /// <summary>
    /// Interaction logic for TestPlot.xaml
    /// </summary>
    public partial class TestPlot : Window
    {
        const int maxPoints = 1000000;

        List<PlotView> oparray = new List<PlotView>();
        int[] valY = new int[maxPoints];
        int[] valX = new int[maxPoints];


        public TestPlot()
        {
            InitializeComponent();

            MakeData();
            
            for (int i = 0; i < 8; i++)
            {
                PlotView pv = new PlotView();

                InitPlot(pv);
                pv.Width = 800;
                pv.Height = 150;
                Thickness margin = new Thickness();
                margin.Left = 10;
                pv.Margin = margin;
                pv.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                
                oparray.Add(pv);
                stackPanel0.Children.Add(pv);
            }

            for (int i = 0; i < 8; i++)
            {
                WpfPlot sp = new WpfPlot();
                sp.Width = 800;
                sp.Height = 150;
                Thickness margin = new Thickness();
                margin.Left = 10;
                //margin.Top = 10 + 150 * i;
                sp.Margin = margin;
                sp.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;

                sp.Plot.Add.ScatterLine(valX, valY);
                stackPanel1.Children.Add(sp);
                sp.Refresh();
            }


        }

        void InitPlot(PlotView plotView)
        {
            PlotModel plotModel = new PlotModel();

            LinearAxis linearAxisX = new LinearAxis() { Position = AxisPosition.Bottom, Title = "Count", UseSuperExponentialFormat = false };
            LinearAxis linearAxisY = new LinearAxis() { Position = AxisPosition.Left, Title = "Sample Value", UseSuperExponentialFormat = false, AbsoluteMinimum = -30000 };


            LineSeries lineSeriesX = new LineSeries { StrokeThickness = 1 };
            LineSeries lineSeriesY = new LineSeries { StrokeThickness = 1 };
            LineSeries lineSeriesZ = new LineSeries { StrokeThickness = 1 };

            plotModel.Axes.Add(linearAxisX);
            plotModel.Axes.Add(linearAxisY);

            plotModel.Series.Add(lineSeriesX);
            plotModel.Series.Add(lineSeriesY);
            plotModel.Series.Add(lineSeriesZ);

            AddData(plotModel);

            plotView.Model = plotModel;
                        
            plotView.InvalidatePlot();
        }
        void MakeData() { 
            for (int i = 0; i< maxPoints; i++)
            {
                valX[i] = i;
                valY[i] = (int) (100.0f * ((float)Math.Cos(((float)i) / 100.0f)));
            }
        }

        void AddData(PlotModel pm)
        {
            for (int i = 0; i < pm.Series.Count; i++)
            {
                var s = (LineSeries)pm.Series[i];
                s.Points.Clear();
                for (int j = 0; j < maxPoints; j++)
                    s.Points.Add(new DataPoint(j, valY[j]*(i+1)));
            }
        }

        private void btnOcp_Click(object sender, RoutedEventArgs e)
        {

        }

        private void btnScp_Click(object sender, RoutedEventArgs e)
        {
            foreach (PlotView pv in oparray) {
                PlotModel pm = pv.Model;

                for (int i = 0; i < pm.Series.Count; i++)
                {
                    var s = (LineSeries)pm.Series[i];
                    s.Points.Clear();
                }

                pv.InvalidatePlot();
            }
                
        }
    }
}
