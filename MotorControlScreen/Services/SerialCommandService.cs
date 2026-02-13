using MotorControlScreen.Models;
using System;
using System.Diagnostics;
using System.IO.Ports;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static MotorControlScreen.Models.CommandBuilder;

namespace MotorControlScreen.Services
{
    public class SerialCommandService : IDisposable
    {
        private readonly SerialPort _serialPort;
        private TaskCompletionSource<string> _pendingResponse;
        private CancellationTokenSource _timeoutCts;
        private readonly object _lockObject = new object();
        private readonly StringBuilder _receiveBuffer = new StringBuilder();

        public bool IsConnected => _serialPort?.IsOpen ?? false;

        public SerialCommandService()
        {
            _serialPort = new SerialPort
            {
                //These lines reboots ESP
                //DtrEnable = true,
                //RtsEnable = true,
                NewLine = "\n"
            };
            _serialPort.DataReceived += OnDataReceived;
        }

        public void ConfigurePort(string portName, int baudRate)
        {
            // Only reconfigure if settings changed
            bool needsReconfigure = _serialPort.PortName != portName || 
                                   _serialPort.BaudRate != baudRate;
            
            if (needsReconfigure && _serialPort.IsOpen)
            {
                Debug.WriteLine("Port settings changed - closing and reconfiguring");
                _serialPort.Close();
            }

            if (needsReconfigure)
            {
                _serialPort.PortName = portName;
                _serialPort.BaudRate = baudRate;
                Debug.WriteLine($"Port configured: {portName} @ {baudRate}");
            }
        }

        public void SendRawCommand(string command)
        {
            if (_serialPort.IsOpen)
            {
                Debug.WriteLine($"Sending raw: {command}");
                _serialPort.Write(command);
            }
        }

        public Result<bool> OpenPort()
        {
            try
            {
                if (!_serialPort.IsOpen)
                {
                    _serialPort.Open();
                    
                    // Clear hardware buffers
                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    
                    // Clear our software buffer
                    lock (_lockObject)
                    {
                        _receiveBuffer.Clear();
                    }
                    
                    Debug.WriteLine("Port opened successfully and buffers cleared. Port: " + _serialPort.BaudRate);
                }
                return Result.Success(true);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Port open error: {ex.Message}");
                return Result.Failure<bool>($"Port open error: {ex.Message}");
            }
        }

        public void ClosePort()
        {
            try
            {
                if (_serialPort?.IsOpen == true)
                {
                    _serialPort.Close();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Port close error: {ex.Message}");
            }
        }

        public void ClearBuffers()
        {
            try
            {
                if (_serialPort?.IsOpen == true)
                {
                    // Clear hardware buffers
                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                }
                
                // Clear software buffer
                lock (_lockObject)
                {
                    _receiveBuffer.Clear();
                }
                
                Debug.WriteLine("All buffers cleared");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Buffer clear error: {ex.Message}");
            }
        }

        public async Task<Result<string>> SetStepDelayAsync(
            int stepDelay,
            int timeoutMs = 5000)
        {

            if (!_serialPort.IsOpen)
            {
                return Result.Failure<string>("Serial ports are not open.");
            }

            try
            {
                // Clear any leftover data from previous operations
                ClearBuffers();

                // Small delay to ensure buffers are clear
                await Task.Delay(50);

                string stepsDelaySet = BuildStepDelayCommand(stepDelay);
                var stepDelayResult = await SendAndWaitAsync(stepsDelaySet, "<STEP_DELAY_SET>", timeoutMs);
                if(!stepDelayResult.IsSuccess)
                {
                    return Result.Failure<string>($"STEP_DELAY_SET timeout error: {stepDelayResult.Error}");
                }
                return Result.Success("Setting step delay is completed.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Setting step delay error: {ex.Message}");
                return Result.Failure<string>($"Setting step delay error: {ex.Message}");
            }
            finally
            {
                // Clean up after operation
                ClearBuffers();
            }
        }

        public async Task<Result<string>> SendMotorSequenceAsync(
            int motorIndex, 
            int direction, 
            int steps, 
            int timeoutMs = 5000)
        {
            if (!_serialPort.IsOpen)
            {
                return Result.Failure<string>("Serial ports are not open.");
            }

            try
            {
                // Clear any leftover data from previous operations
                ClearBuffers();
                
                // Small delay to ensure buffers are clear
                await Task.Delay(50);

                // Step 1: Send Enable Command and wait for DEVICE_READY
                string enableCmd = BuildEnableCommand(motorIndex);
                var readyResult = await SendAndWaitAsync(enableCmd, "<DEVICE_READY>", timeoutMs);
                if (!readyResult.IsSuccess)
                {
                    return Result.Failure<string>($"DEVICE_READY timeout error: {readyResult.Error}");
                }

                // Step 2: Send Motor Command and wait for PROCESS_DONE
                string motorCmd = BuildMotorCommand(motorIndex, direction, steps);
                var doneResult = await SendAndWaitAsync(motorCmd, "<PROCESS_DONE>", timeoutMs);
                if (!doneResult.IsSuccess)
                {
                    return Result.Failure<string>($"PROCESS_DONE timeout error: {doneResult.Error}");
                }

                // Step 3: Send Disable Command and wait for DEVICE_IDLE
                string disableCmd = BuildDisableCommand(motorIndex);
                var idleResult = await SendAndWaitAsync(disableCmd, "<DEVICE_IDLE>", timeoutMs);
                if (!idleResult.IsSuccess)
                {
                    Debug.WriteLine($"Warning: DEVICE_IDLE not received: {idleResult.Error}");
                    // Don't fail the operation, just log the warning
                }

                return Result.Success("Motor processes are completed.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Motor sequence error: {ex.Message}");
                return Result.Failure<string>($"Motor process error: {ex.Message}");
            }
            finally
            {
                // Clean up after operation
                ClearBuffers();
            }
        }

        private async Task<Result<string>> SendAndWaitAsync(string command, string expectedResponse, int timeoutMs)
        {
            TaskCompletionSource<string> tcs;
            CancellationTokenSource cts;

            // CRITICAL: Set up the listener BEFORE sending the command to avoid race condition
            lock (_lockObject)
            {
                if (_pendingResponse != null)
                {
                    return Result.Failure<string>("Already a task is waiting.");
                }

                _pendingResponse = new TaskCompletionSource<string>();
                _timeoutCts = new CancellationTokenSource();
                tcs = _pendingResponse;
                cts = _timeoutCts;
            }

            // Now send the command - listener is ready to receive response
            Debug.WriteLine($"Sending: {command}");
            _serialPort.Write(command);

            try
            {
                // Setup timeout
                var timeoutTask = Task.Delay(timeoutMs, cts.Token);
                var responseTask = tcs.Task;

                var completedTask = await Task.WhenAny(responseTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    lock (_lockObject)
                    {
                        _pendingResponse?.TrySetCanceled();
                        _pendingResponse = null;
                        _timeoutCts = null;
                    }
                    return Result.Failure<string>($"Timeout: '{expectedResponse}' waiting for ({timeoutMs}ms)");
                }

                string response = await responseTask;
                
                if (response == expectedResponse)
                {
                    return Result.Success(response);
                }
                else
                {
                    return Result.Failure<string>($"Unexpected: '{response}' (expected: '{expectedResponse}')");
                }
            }
            catch (TaskCanceledException)
            {
                return Result.Failure<string>("Process cancelled.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SendAndWait error: {ex.Message}");
                return Result.Failure<string>($"SendAndWait error: {ex.Message}");
            }
            finally
            {
                lock (_lockObject)
                {
                    _pendingResponse = null;
                    _timeoutCts?.Dispose();
                    _timeoutCts = null;
                }
            }
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = _serialPort.ReadExisting();
                _receiveBuffer.Append(data);

                string bufferContent = _receiveBuffer.ToString();
                Debug.WriteLine($"Raw Buffer: {bufferContent}");

                // Extract and process complete messages
                while (true)
                {
                    int startIdx = bufferContent.IndexOf('<');
                    
                    // If no start delimiter found, clear garbage and exit
                    if (startIdx == -1)
                    {
                        // Keep buffer in case partial '<' arrives next time
                        // But if buffer gets too large without '<', clear it
                        if (bufferContent.Length > 100)
                        {
                            Debug.WriteLine($"Clearing garbage buffer (no '<' found): {bufferContent}");
                            _receiveBuffer.Clear();
                        }
                        break;
                    }

                    // Remove any garbage before the '<'
                    if (startIdx > 0)
                    {
                        string garbage = bufferContent.Substring(0, startIdx);
                        Debug.WriteLine($"Discarding garbage before '<': {garbage}");
                        bufferContent = bufferContent.Substring(startIdx);
                        _receiveBuffer.Clear();
                        _receiveBuffer.Append(bufferContent);
                    }

                    // Look for end delimiter after the start
                    int endIdx = bufferContent.IndexOf('>', startIdx);
                    
                    // If no end delimiter found, wait for more data
                    if (endIdx == -1)
                    {
                        Debug.WriteLine("Waiting for closing '>'...");
                        break;
                    }

                    // Ensure end comes after start (complete message)
                    if (endIdx <= startIdx)
                    {
                        Debug.WriteLine($"Invalid message format (end before start)");
                        // Skip the bad '<' and continue
                        bufferContent = bufferContent.Substring(1);
                        _receiveBuffer.Clear();
                        _receiveBuffer.Append(bufferContent);
                        continue;
                    }

                    // Extract complete message with both delimiters
                    string message = bufferContent.Substring(0, endIdx + 1);
                    
                    // Clean the message - remove any \r\n that Arduino Serial.println() adds
                    message = message.Trim('\r', '\n', ' ');
                    
                    Debug.WriteLine($"Complete message received: {message}");

                    // Remove processed message from buffer (including any trailing \r\n)
                    int nextStartIdx = endIdx + 1;
                    // Skip any trailing \r\n characters
                    while (nextStartIdx < bufferContent.Length && 
                           (bufferContent[nextStartIdx] == '\r' || 
                            bufferContent[nextStartIdx] == '\n'))
                    {
                        nextStartIdx++;
                    }
                    
                    bufferContent = bufferContent.Substring(nextStartIdx);
                    _receiveBuffer.Clear();
                    _receiveBuffer.Append(bufferContent);

                    // Process the valid complete message
                    ProcessMessage(message);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DataReceived error: {ex.Message}");
                // On error, clear buffer to prevent corruption
                _receiveBuffer.Clear();
            }
        }

        private void ProcessMessage(string message)
        {
            if (string.IsNullOrEmpty(message) || !message.StartsWith("<") || !message.EndsWith(">"))
            {
                Debug.WriteLine($"Invalid message format: {message}");
                return;
            }

            lock (_lockObject)
            {
                if (_pendingResponse != null && !_pendingResponse.Task.IsCompleted)
                {
                    // Cancel timeout
                    _timeoutCts?.Cancel();

                    // Set the result
                    _pendingResponse.TrySetResult(message);
                    
                    Debug.WriteLine($"Message processed and delivered: {message}");
                }
                else
                {
                    Debug.WriteLine($"No pending response for message: {message}");
                }
            }
        }

        public void Dispose()
        {
            lock (_lockObject)
            {
                _pendingResponse?.TrySetCanceled();
                _pendingResponse = null;
                _timeoutCts?.Cancel();
                _timeoutCts?.Dispose();
                _timeoutCts = null;
            }

            if (_serialPort != null)
            {
                _serialPort.DataReceived -= OnDataReceived;
                ClosePort();
                _serialPort.Dispose();
            }
        }
    }
}
