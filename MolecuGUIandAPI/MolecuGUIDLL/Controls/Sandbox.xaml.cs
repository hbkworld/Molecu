using CommonServiceLocator;
using GalaSoft.MvvmLight;
using MolecuAPINetStd;
using MolekuGUIDLL.ViewModel;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MolekuGUIDLL.Controls
{
    /// <summary>
    /// Interaction logic for UserControl1.xaml
    /// </summary>
    public partial class UserControl1 : UserControl
    {
        MainViewModel MainVM = null;
        Molecu MolecuInst = null;
        
        public UserControl1()
        {
            InitializeComponent();
            MainVM = ServiceLocator.Current.GetInstance<MainViewModel>();
            MolecuInst = MainVM.MCDC;
        }

        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {

            // Show the about information in a message box
            ShowAboutInfo();
            
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void ShowAboutInfo()
        {
            string aboutInfo = "Molecu Dashboard Demo\n" +
                               "Version: 0.999\n" +
                               "Author: Andreas Birk Gustafson\n" +
                               "Description: This application is designed to debug Molecu devices.";
            MessageBox.Show(aboutInfo, "About", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void CheckBox_Checked_1(object sender, RoutedEventArgs e)
        {
            // Create a parent item
            TreeViewItem parentItem = new TreeViewItem
            {
                Header = "Parent Item",
                IsExpanded = true // Expand the parent item by default
            };

            // Add child items to the parent
            parentItem.Items.Add(new TreeViewItem { Header = "Child Item 1" });
            parentItem.Items.Add(new TreeViewItem { Header = "Child Item 2" });

            // Add the parent item to the TreeView
            configuration.Items.Add(parentItem);

            // Optionally, add a standalone item
            configuration.Items.Add(new TreeViewItem { Header = "Standalone Item" });
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            // Create a parent item
            TreeViewItem parentItem = new TreeViewItem
            {
                Header = "Parent Item",
                IsExpanded = true // Expand the parent item by default
            };

            // Add child items to the parent
            parentItem.Items.Add(new TreeViewItem { Header = "Child Item 1" });
            parentItem.Items.Add(new TreeViewItem { Header = "Child Item 2" });

            // Add the parent item to the TreeView
            configuration.Items.Add(parentItem);

            // Optionally, add a standalone item
            configuration.Items.Add(new TreeViewItem { Header = "Standalone Item" });
            configlist.Items.Add(new ListBoxItem { Content="test"});

            //MainVM.Itemlist.Add("Dynamically Added Item 1");
            configlist.Items.Add("Dynamically Added Item 2");
            if (configlist.Items.Count > 0) // Fixed syntax error by adding parentheses
            {
                configlist.SelectedIndex = configlist.Items.Count - 1; // Select the last item
            }
            if (configlist.Items.Count == 3)
            {
                configlist.Items.Remove(2);
            }

        }

        private void configlist_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (configlist.SelectedItem != null)
            {
                // Get the selected item
                var selectedItem = configlist.SelectedItem;

                // Display the selected item (or perform any action)
                MessageBox.Show($"You clicked on: {selectedItem}");
            }
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            configlist_SelectionChanged(sender, null);
        }
    }  
}
