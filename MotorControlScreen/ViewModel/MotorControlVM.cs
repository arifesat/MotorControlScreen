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
using System.Threading.Tasks;
using MotorControlScreen.Services;
using MotorControlScreen.Models;
using MotorControlScreen.View;
using static MotorControlScreen.Models.CommandBuilder;

namespace MotorControlScreen.ViewModel
{
    public class SerialPortItem
    {
        public string PortName { get; set; }
        public string DeviceId { get; set; }
        public string Description { get; set; }

        public override string ToString() => Description;
    }

    internal class MotorControlVM : INotifyPropertyChanged, IDisposable
    {
        public ObservableCollection<SerialPortItem> SerialPorts { get; } = new ObservableCollection<SerialPortItem>();

        private readonly SerialCommandService _commandService;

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

                    Properties.Settings.Default.baudRate = value;
                    Properties.Settings.Default.Save();
                }
            }
        }

        private bool _isOperationInProgress;
        public bool IsOperationInProgress
        {
            get => _isOperationInProgress;
            set
            {
                _isOperationInProgress = value;
                OnPropertyChanged();
            }
        }

        public bool IsPortConnected => _commandService.IsConnected;
        public bool IsPortDisconnected => !_commandService.IsConnected;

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
        public ICommand ConnectPortCommand { get; }
        public ICommand DisconnectPortCommand { get; }
        public ICommand SetStepDelayCommand { get; }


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
                CustomMessageBox.Show("Error while scanning for ports: " + ex.Message, MessageType.Error);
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

        private void ConnectPort(object obj)
        {
            if (SelectedSerialPort == null)
            {
                CustomMessageBox.Show("Please select a port.", MessageType.Warning);
                return;
            }

            if (IsOperationInProgress)
            {
                CustomMessageBox.Show("There is an ongoing process.", MessageType.Warning);
                return;
            }

            try
            {
                // Configure and open port if needed
                _commandService.ConfigurePort(SelectedSerialPort.PortName, SelectedBaudRate);

                if (!_commandService.IsConnected)
                {
                    var openResult = _commandService.OpenPort();
                    if (!openResult.IsSuccess)
                    {
                        CustomMessageBox.Show(openResult.Error, MessageType.Error);
                        return;
                    }
                    OnPropertyChanged(nameof(IsPortConnected));
                    OnPropertyChanged(nameof(IsPortDisconnected));
                }
            }

            catch (Exception ex)
            {
                CustomMessageBox.Show($"Unexpected Error: {ex.Message}", MessageType.Error);
                Debug.WriteLine($"ExecuteRunMotor error: {ex.Message}");
            }
        }

        private async void ExecuteRunMotor(object obj)
        {
            //if (SelectedSerialPort == null)
            //{
            //    MessageBox.Show("Please select a port");
            //    return;
            //}

            //if (IsOperationInProgress)
            //{
            //    MessageBox.Show("There is an ongoing process.");
            //    return;
            //}

            try
            {
                IsOperationInProgress = true;

                // Configure and open port if needed
                //_commandService.ConfigurePort(SelectedSerialPort.PortName, SelectedBaudRate);
                
                //bool portWasJustOpened = false;
                //if (!_commandService.IsConnected)
                //{
                //    var openResult = _commandService.OpenPort();
                //    if (!openResult.IsSuccess)
                //    {
                //        MessageBox.Show(openResult.Error);
                //        return;
                //    }
                //    portWasJustOpened = true;
                //}

                // If port was just opened, wait for Arduino to boot (reset due to DTR)
                //if (portWasJustOpened)
                //{
                //Debug.WriteLine("Port just opened - waiting for Arduino to boot...");
                //await Task.Delay(2000); // Wait 2 seconds for Arduino reset and boot
                //_commandService.ClearBuffers(); // Clear any boot garbage
                //}

                // Get motor parameters
                int motorIndex = Motors.IndexOf(SelectedMotor);
                int direction = int.Parse(DirectionValue);
                int timeoutMs = Properties.Settings.Default.commandTimeout;

                // Execute motor sequence
                var result = await _commandService.SendMotorSequenceAsync(
                    motorIndex, 
                    direction, 
                    StepCount, 
                    timeoutMs);

                // Show result
                if (result.IsSuccess)
                {
                    CustomMessageBox.Show("Process completed successfully!", MessageType.Success);
                }
                else
                {
                    CustomMessageBox.Show($"Error: {result.Error}", MessageType.Error);
                }
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show($"Unexpected Error: {ex.Message}", MessageType.Error);
                Debug.WriteLine($"ExecuteRunMotor error: {ex.Message}");
            }
            finally
            {
                IsOperationInProgress = false;
            }
        }

        public void DisconnectPort(object obj)
        {
            _commandService?.ClosePort();
            OnPropertyChanged(nameof(IsPortConnected));
            OnPropertyChanged(nameof(IsPortDisconnected));
        }

        private async void ExecuteSetStepDelay(object obj)
        {
            if (StepDelay <= 0)
            {
                CustomMessageBox.Show("Please enter a valid step delay value.", MessageType.Warning);
                return;
            }

            if (IsOperationInProgress)
            {
                CustomMessageBox.Show("There is an ongoing process.", MessageType.Warning);
                return;
            }

            try
            {
                IsOperationInProgress = true;

                int timeoutMs = Properties.Settings.Default.commandTimeout;

                var result = await _commandService.SetStepDelayAsync(StepDelay, timeoutMs);

                if (result.IsSuccess)
                {
                    CustomMessageBox.Show($"Step delay set to {StepDelay}.", MessageType.Success);
                }
                else
                {
                    CustomMessageBox.Show($"Error: {result.Error}", MessageType.Error);
                }
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show($"Unexpected Error: {ex.Message}", MessageType.Error);
                Debug.WriteLine($"ExecuteSetStepDelay error: {ex.Message}");
            }
            finally
            {
                IsOperationInProgress = false;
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
                if(value.Length > 6)
                {
                    OnPropertyChanged();
                    return;
                }

                if(uint.TryParse(value, out uint result))
                {
                    if(result > 60000)
                    {
                        _stepCount = 60000;
                    }
                    else
                    {
                        _stepCount = (int)result;
                    }
                }
                else
                {
                    _stepCount = 0;
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(StepCount));
            }
        }

        private int _stepDelay;

        public int StepDelay
        {
            get => _stepDelay;
            set
            {
                _stepDelay = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StepDelayText));
            }
        }

        public string StepDelayText
        {
            get => _stepDelay == 0 ? string.Empty : _stepDelay.ToString();
            set
            {
                if (value != null && value.Length > 5)
                {
                    OnPropertyChanged();
                    return;
                }

                if (uint.TryParse(value, out uint result))
                {
                    if (result > 99999)
                    {
                        _stepDelay = 99999;
                    }
                    else
                    {
                        _stepDelay = (int)result;
                    }
                }
                else
                {
                    _stepDelay = 0;
                }
                OnPropertyChanged();
                OnPropertyChanged(nameof(StepDelay));
            }
        }

        private string _directionValue;

        public string DirectionValue
        {
            get { return _directionValue; }
            set { _directionValue = value; OnPropertyChanged(); }
        }

        private bool _directionToggleStatus;

        public bool DirectionToggleStatus
        {
            get => _directionToggleStatus;
            set
            {
                if (_directionToggleStatus != value)
                {
                    _directionToggleStatus = value;
                    OnPropertyChanged();
                    DirectionValue = _directionToggleStatus ? "0" : "1";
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
            _commandService = new SerialCommandService();

            int savedBaud = Properties.Settings.Default.baudRate;
            if (savedBaud <= 0) savedBaud = 115200; // Default if not set properly
            SelectedBaudRate = savedBaud;

            RefreshPortsCommand = new RelayCommand(RefreshPorts);
            RunMotorCommand = new RelayCommand(ExecuteRunMotor);
            ConnectPortCommand = new RelayCommand(ConnectPort);
            DisconnectPortCommand = new RelayCommand(DisconnectPort);
            SetStepDelayCommand = new RelayCommand(ExecuteSetStepDelay);

            LoadSettings();

            RefreshPorts(null);

            SelectedMotor = Motors.FirstOrDefault();

            DirectionToggleStatus = true;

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
            Properties.Settings.Default.baudRate = SelectedBaudRate;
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
            int direction = int.Parse(DirectionValue);
            return CommandBuilder.BuildMotorCommand(motorIndex, direction, StepCount);
        }

        public string ActivateMotor()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return CommandBuilder.BuildEnableCommand(motorIndex);
        }

        public string DeactivateMotor()
        {
            int motorIndex = Motors.IndexOf(SelectedMotor);
            return CommandBuilder.BuildDisableCommand(motorIndex);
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

        public void Dispose()
        {
            _commandService?.Dispose();
        }
    }
}
