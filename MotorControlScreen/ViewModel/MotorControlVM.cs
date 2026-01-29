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
using System.Windows.Threading;
using System.Diagnostics;

namespace MotorControlScreen.ViewModel
{
    public class SerialPortItem
    {
        public string PortName { get; set; }
        public string DeviceId { get; set; }
        public string Description { get; set; }

        public override string ToString() => Description;
    }

    public enum CommunicationState
    {
        Idle,
        WaitingForReady,
        WaitingForProcess,
        WaitingForDisable
    }

    internal class MotorControlVM : INotifyPropertyChanged
    {
        public ObservableCollection<SerialPortItem> SerialPorts { get; } = new ObservableCollection<SerialPortItem>();

        private CommunicationState _currentState = CommunicationState.Idle;
        private SerialPort _serialPort;

        private SerialPortItem _selectedSerialPort;

        public SerialPortItem SelectedSerialPort
        {
            get => _selectedSerialPort;
            set
            {
                _selectedSerialPort = value;
                OnPropertyChanged();

                if(value != null)
                {
                    Properties.Settings.Default.LastPortDeviceId = value.DeviceId;
                    Properties.Settings.Default.Save();
                }
            }
        }

        private int _selectedBaudRate;
        public int SelectedBaudRate
        {
            get => _selectedBaudRate;
            set
            {
                if (_selectedBaudRate != value)
                {
                    _selectedBaudRate = value;
                    OnPropertyChanged();

                    if (_serialPort != null)
                    {
                        try
                        {
                            _serialPort.BaudRate = value;
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine("BaudRate update error: " + ex.Message);
                        }
                    }

                    Properties.Settings.Default.baudRate = value;
                    Properties.Settings.Default.Save();
                }
            }
        }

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

        public ICommand RefreshPortsCommand { get; }
        public ICommand RunMotorCommand { get; }
        public ICommand OpenSettingsCommand { get; }

        private void RefreshPorts(object obj)
        {
            SerialPorts.Clear();
            try
            {
                using(var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE Caption LIKE '%(COM%'"))
                {
                    foreach(var device in searcher.Get())
                    {
                        string caption = device["Caption"]?.ToString();
                        string deviceId = device["DeviceID"]?.ToString();

                        string portName = ExtractPortName(caption);

                        if (!string.IsNullOrEmpty(portName))
                        {
                            SerialPorts.Add(new SerialPortItem
                            {
                                PortName = portName,
                                DeviceId = deviceId,
                                Description = caption
                            });
                        }
                    }
                }
            }

            catch(Exception ex)
            {
                MessageBox.Show("Portlar taranirken hata: " + ex.Message);
            }

            string lastId = Properties.Settings.Default.LastPortDeviceId;

            if (!string.IsNullOrEmpty(lastId))
            {
                var foundPort = SerialPorts.FirstOrDefault(p => p.DeviceId == lastId);
                if(foundPort != null)
                {
                    SelectedSerialPort = foundPort;
                }
                else
                {
                    SelectedSerialPort = SerialPorts.FirstOrDefault();
                }
            }
            else
            {
                SelectedSerialPort = SerialPorts.FirstOrDefault();
            }
        }

        private string ExtractPortName(string caption)
        {
            if (string.IsNullOrEmpty(caption))
            {
                return null;
            }
            int startIndex = caption.LastIndexOf("(COM");
            if (startIndex > -1)
            {
                int endIndex = caption.LastIndexOf(")");
                if (endIndex > startIndex)
                {
                    return caption.Substring(startIndex + 1, endIndex - startIndex - 1);
                }
            }

            return null; 
        }

        private void ExecuteRunMotor(object obj)
        {
            if(SelectedSerialPort == null)
            {
                MessageBox.Show("Lütfen bir port seçin.");
                return;
            }

            try
            {
                if(!_serialPort.IsOpen)
                {
                    _serialPort.PortName = SelectedSerialPort.PortName;
                    _serialPort.Open();
                    
                    _serialPort.DiscardInBuffer(); // İçeride kalmış eski logları sil
                    _serialPort.DiscardOutBuffer();
                }

                if(_currentState != CommunicationState.Idle)
                {
                    MessageBox.Show("Şu an devam eden bir işlem var.");
                    return;
                }

                string enableCmd = ActivateMotor();
                SendSerialData(enableCmd);

                _currentState = CommunicationState.WaitingForReady;
                System.Diagnostics.Debug.WriteLine("Durum: Onay Bekliyor.");
            }
            catch(Exception ex)
            {
                MessageBox.Show("Baglanti hatas: " + ex.Message);
                System.Diagnostics.Debug.WriteLine(ex.Message);
                _currentState = CommunicationState.Idle;
            }

            //string commandToSend = RunMotor();

            //System.Diagnostics.Debug.WriteLine($"Sending to {SelectedSerialPort.PortName}: {commandToSend}");
            //MessageBox.Show($"Cihaz ID: {SelectedSerialPort.DeviceId}\nPort: {SelectedSerialPort.PortName}\nVeri: {commandToSend}");
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string response = _serialPort.ReadLine().Trim();
                Debug.WriteLine(response);
                System.Diagnostics.Debug.WriteLine("Gelen Veri: " + response);

                switch (_currentState)
                {
                    case CommunicationState.WaitingForReady:
                        if (response == "DEVICE_READY")
                        {
                            string motorCmd = GetCommandParameter();
                            SendSerialData(motorCmd);

                            _currentState = CommunicationState.WaitingForProcess;
                            System.Diagnostics.Debug.WriteLine("Durum: islemin bitmesi bekleniyor.");
                        }
                        break;
                    case CommunicationState.WaitingForProcess:
                        if (response == "PROCESS_DONE")
                        {
                            string disableCmd = DeactivateMotor();
                            SendSerialData(disableCmd);

                            _currentState = CommunicationState.Idle;

                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                MessageBox.Show("İşlem Başarıyla Tamamlandı!");
                            });
                        }
                        break;
                }
            }
            catch(Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Okuma hatasi: " + ex.Message);
            }
        }

        private void SendSerialData(string data)
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.WriteLine(data);
                System.Diagnostics.Debug.WriteLine("Giden: " + data);
            }
        }

        public void ClosePort()
        {
            if (_serialPort != null && _serialPort.IsOpen)
            {
                _serialPort.Close();
            }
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
            _serialPort = new SerialPort();

            int savedBaud = Properties.Settings.Default.baudRate;
            if (savedBaud <= 0) savedBaud = 115200; // Default if not set properly
            SelectedBaudRate = savedBaud;
            
            _serialPort.DtrEnable = true; // ESP32'yi uyandırır
            _serialPort.RtsEnable = true;
            _serialPort.DataReceived += SerialPort_DataReceived;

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
                }
                IsSettingsOpen = !IsSettingsOpen;
            });
        }

        private void SaveSettings()
        {
            Properties.Settings.Default.Motor1Name = Motors[0].Name;
            Properties.Settings.Default.Motor2Name = Motors[1].Name;
            Properties.Settings.Default.Motor3Name = Motors[2].Name;
            Properties.Settings.Default.baudRate = _serialPort.BaudRate;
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
