using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MotorControlScreen.View
{
    public enum MessageType
    {
        Info,
        Success,
        Warning,
        Error
    }

    public partial class CustomMessageBox : Window
    {
        private CustomMessageBox(string message, string title, MessageType type)
        {
            InitializeComponent();

            MessageText.Text = message;
            TitleText.Text = title;
            Title = title;

            ApplyMessageType(type);
        }

        private void ApplyMessageType(MessageType type)
        {
            switch (type)
            {
                case MessageType.Success:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"));
                    // Checkmark icon
                    IconPath.Data = Geometry.Parse("M9,16.17L4.83,12l-1.42,1.41L9,19 21,7l-1.41-1.41z");
                    TitleText.Text = string.IsNullOrEmpty(TitleText.Text) || TitleText.Text == "Message" ? "Success" : TitleText.Text;
                    break;

                case MessageType.Warning:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E65100"));
                    // Warning triangle icon
                    IconPath.Data = Geometry.Parse("M1,21H23L12,2ZM13,18H11V16H13ZM13,14H11V10H13Z");
                    TitleText.Text = string.IsNullOrEmpty(TitleText.Text) || TitleText.Text == "Message" ? "Warning" : TitleText.Text;
                    break;

                case MessageType.Error:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
                    // X circle icon
                    IconPath.Data = Geometry.Parse("M12,2C6.47,2,2,6.47,2,12s4.47,10,10,10s10-4.47,10-10S17.53,2,12,2z M17,15.59L15.59,17L12,13.41L8.41,17L7,15.59 L10.59,12L7,8.41L8.41,7L12,10.59L15.59,7L17,8.41L13.41,12L17,15.59z");
                    TitleText.Text = string.IsNullOrEmpty(TitleText.Text) || TitleText.Text == "Message" ? "Error" : TitleText.Text;
                    break;

                case MessageType.Info:
                default:
                    IconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#266584"));
                    // Info icon
                    IconPath.Data = Geometry.Parse("M12,2C6.48,2,2,6.48,2,12s4.48,10,10,10s10-4.48,10-10S17.52,2,12,2z M13,17h-2v-6h2V17z M13,9h-2V7h2V9z");
                    TitleText.Text = string.IsNullOrEmpty(TitleText.Text) || TitleText.Text == "Message" ? "Info" : TitleText.Text;
                    break;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        /// <summary>
        /// Shows a custom message box centered on the application's main window.
        /// </summary>
        public static void Show(string message, MessageType type = MessageType.Info, string title = "Message")
        {
            var msgBox = new CustomMessageBox(message, title, type);

            // Center on the application's main window
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null && mainWindow.IsLoaded && mainWindow.IsVisible)
            {
                msgBox.Owner = mainWindow;
            }

            msgBox.ShowDialog();
        }
    }
}
