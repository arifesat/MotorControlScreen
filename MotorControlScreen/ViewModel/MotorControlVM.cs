using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.IO.Ports;
using System.Windows.Input;
using System.Linq;

namespace MotorControlScreen.ViewModel
{
    internal class MotorControlVM : INotifyPropertyChanged
    {
        public ObservableCollection<string> Motors { get; } = new ObservableCollection<string>
        {
            "Motor 1",
            "Motor 2",
            "Motor 3"
        };


        private string _selectedMotor;


        public string SelectedMotor
        {
            get => _selectedMotor;
            set { _selectedMotor = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> SerialPorts { get; } = new ObservableCollection<string>();

        public ICommand RefreshPortsCommand { get; }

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

        private bool _isLeftChecked;

        public bool IsLeftChecked
        {
            get => _isLeftChecked;
            set
            {
                if (_isLeftChecked != value)
                {
                    _isLeftChecked = value;
                    _isRightChecked = !value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsRightChecked));
                    DirectionValue = _isLeftChecked ? "1" : "0";
                }
            }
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
                    _isLeftChecked = !value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsLeftChecked));
                    DirectionValue = _isRightChecked ? "0" : "1";
                }
            }
        }

        public MotorControlVM()
        {
            RefreshPortsCommand = new RelayCommand(RefreshPorts);
            RefreshPorts(null);

            SelectedMotor = Motors.FirstOrDefault();

            IsRightChecked = true;
        }

        public string GetCommandParameter()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return $"<M{motorIndex}{DirectionValue}{StepCount:D5}>";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
