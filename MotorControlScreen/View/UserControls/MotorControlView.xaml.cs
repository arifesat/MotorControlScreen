using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MotorControlScreen.View.UserControls
{
    /// <summary>
    /// Interaction logic for MotorControlWindow.xaml
    /// </summary>
    public partial class MotorControlView : UserControl
    {
        public MotorControlView()
        {
            InitializeComponent();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }

        private void SerialPortSelectorBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
