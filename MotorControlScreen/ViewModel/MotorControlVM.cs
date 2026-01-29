using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Management;
using System.IO.Ports;
using System.Windows.Input;
using System.Linq;
using System.Windows;

namespace MotorControlScreen.ViewModel
{
    internal class MotorControlVM : INotifyPropertyChanged
    {
        public ObservableCollection<MotorItem> Motors { get; } = new ObservableCollection<MotorItem>
        {
            new MotorItem { Name = "Motor 1" },
            new MotorItem { Name = "Motor 2" },
            new MotorItem { Name = "Motor 3" }
        };


        private MotorItem _selectedMotor;

        public MotorItem SelectedMotor
        {
            get => _selectedMotor;
            set { _selectedMotor = value; OnPropertyChanged(); }
        }

        public class MotorItem : INotifyPropertyChanged
        {
            private string _name;
            public string Name
            {
                get => _name;
                set { _name = value; OnPropertyChanged(); }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string name = null)
                => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public ObservableCollection<string> SerialPorts { get; } = new ObservableCollection<string>();

        public ICommand RefreshPortsCommand { get; }
        public ICommand RunMotorCommand { get; }
        public ICommand OpenSettingsCommand { get; }

        private void RefreshPorts(object obj)
        {
            SerialPorts.Clear();
            string[] ports = SerialPort.GetPortNames();
            foreach (var port in ports)
            {
                SerialPorts.Add(port);
            }

            if (!SerialPorts.Contains(SelectedSerialPort))
            {
                SelectedSerialPort = SerialPorts.FirstOrDefault();
            }
        }

        private void ExecuteRunMotor(object obj)
        {
            string commandToSend = RunMotor();

            // TODO: Add your SerialPort.Write logic here
            // Example:
            // if (SelectedSerialPort != null) { ... serialPort.Write(commandToSend); }
            System.Diagnostics.Debug.WriteLine($"Sending: {commandToSend}");
            MessageBox.Show($"Sending: {commandToSend}");
        }

        private string _selectedSerialPort;

        public string SelectedSerialPort
        {
            get { return _selectedSerialPort; }
            set { _selectedSerialPort = value; OnPropertyChanged(); }
        }

        private int _stepCount;

        public int StepCount
        {
            get { return _stepCount; }
            set
            {
                _stepCount = value; OnPropertyChanged();
                OnPropertyChanged();
                OnPropertyChanged(nameof(StepCountText));
            }
        }

        public string StepCountText
        {
            get => _stepCount == 0 ? string.Empty : _stepCount.ToString();
            set
            {
                if(value.Length > 5)
                {
                    OnPropertyChanged();
                    return;
                }

                if(int.TryParse(value, out int result))
                {
                    _stepCount = result;
                }
                else
                {
                    _stepCount = 0;
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(StepCount));

            }
        }

        private string _directionValue;

        public string DirectionValue
        {
            get { return _directionValue; }
            set { _directionValue = value; OnPropertyChanged(); }
        }

        private bool _isRightChecked;

        public bool IsRightChecked
        {
            get => _isRightChecked;
            set
            {
                if (_isRightChecked != value)
                {
                    _isRightChecked = value;
                    OnPropertyChanged();
                    DirectionValue = _isRightChecked ? "0" : "1";
                }
            }
        }

        private bool _isSettingsOpen;
        public bool IsSettingsOpen
        {
            get => _isSettingsOpen;
            set { _isSettingsOpen = value; OnPropertyChanged(); }
        }


        public MotorControlVM()
        {
            RefreshPortsCommand = new RelayCommand(RefreshPorts);
            RunMotorCommand = new RelayCommand(ExecuteRunMotor);

            LoadSettings();

            RefreshPorts(null);

            SelectedMotor = Motors.FirstOrDefault() ;

            IsRightChecked = true;

            OpenSettingsCommand = new RelayCommand(obj =>
            {
                if (IsSettingsOpen)
                {
                    SaveSettings();
                    OnPropertyChanged(nameof(Motors));

                    var temp = SelectedMotor;
                    SelectedMotor = null;
                    SelectedMotor = temp;
                    SaveSettings();
                }
                IsSettingsOpen = !IsSettingsOpen;
            });
        }

        private void SaveSettings()
        {
            Properties.Settings.Default.Motor1Name = Motors[0].Name;
            Properties.Settings.Default.Motor2Name = Motors[1].Name;
            Properties.Settings.Default.Motor3Name = Motors[2].Name;
            Properties.Settings.Default.Save();
        }

        private void LoadSettings()
        {
            string m1 = string.IsNullOrEmpty(Properties.Settings.Default.Motor1Name) ? "Motor 1" : Properties.Settings.Default.Motor1Name;
            string m2 = string.IsNullOrEmpty(Properties.Settings.Default.Motor1Name) ? "Motor 2" : Properties.Settings.Default.Motor2Name;
            string m3 = string.IsNullOrEmpty(Properties.Settings.Default.Motor1Name) ? "Motor 3" : Properties.Settings.Default.Motor3Name;

            Motors[0].Name = m1;
            Motors[1].Name = m2;
            Motors[2].Name = m3;
        }

        public string GetCommandParameter()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return $"<M{motorIndex}{DirectionValue}{StepCount:D5}>";
        }

        public string ActivateMotor()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return $"<E{motorIndex}1>";
        }

        public string DeactivateMotor()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return $"<E{motorIndex}0>";
        }

        public string RunMotor()
        {
            string s1 = ActivateMotor();
            string s2 = GetCommandParameter();
            string s3 = DeactivateMotor();

            return s1 + s2 + s3;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
