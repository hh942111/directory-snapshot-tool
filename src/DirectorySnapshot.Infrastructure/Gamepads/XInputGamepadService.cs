using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Gamepads
{
    /// <summary>
    /// XInput-based gamepad hotkey service implementation
    /// Supports up to 4 Xbox controllers with button combination detection
    /// </summary>
    public class XInputGamepadService : IGamepadService, IDisposable
    {
        #region XInput API Declarations

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetState(uint dwUserIndex, ref XINPUT_STATE pState);

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetCapabilities(uint dwUserIndex, uint dwFlags, ref XINPUT_CAPABILITIES pCapabilities);

        private const uint ERROR_SUCCESS = 0;
        private const uint ERROR_DEVICE_NOT_CONNECTED = 1167;
        private const uint XUSER_MAX_COUNT = 4;

        // Trigger threshold (0-255, 50% = 128)
        private const byte TRIGGER_THRESHOLD = 128;

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_CAPABILITIES
        {
            public byte Type;
            public byte SubType;
            public ushort Flags;
            public XINPUT_GAMEPAD Gamepad;
            public XINPUT_VIBRATION Vibration;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_VIBRATION
        {
            public ushort wLeftMotorSpeed;
            public ushort wRightMotorSpeed;
        }

        #endregion

        #region Private Fields

        private readonly ILogger<XInputGamepadService> _logger;
        private readonly ConcurrentDictionary<string, RegisteredGamepadHotkey> _registeredHotkeys;
        private readonly SemaphoreSlim _registrationSemaphore;
        private readonly CancellationTokenSource _cancellationTokenSource;
        private readonly Task _pollingTask;

        private readonly bool[] _gamepadConnected;
        private readonly XINPUT_STATE[] _previousStates;
        private readonly GamepadButtons[] _previousButtons;

        private bool _disposed = false;
        private const int POLLING_INTERVAL_MS = 16; // ~60Hz polling

        #endregion

        #region Events

        public event EventHandler<GamepadHotkeyPressedEventArgs>? GamepadHotkeyPressed;
        public event EventHandler<GamepadConnectionEventArgs>? GamepadConnected;
        public event EventHandler<GamepadConnectionEventArgs>? GamepadDisconnected;

        #endregion

        #region Constructor and Initialization

        public XInputGamepadService(ILogger<XInputGamepadService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _registeredHotkeys = new ConcurrentDictionary<string, RegisteredGamepadHotkey>();
            _registrationSemaphore = new SemaphoreSlim(1, 1);
            _cancellationTokenSource = new CancellationTokenSource();

            _gamepadConnected = new bool[XUSER_MAX_COUNT];
            _previousStates = new XINPUT_STATE[XUSER_MAX_COUNT];
            _previousButtons = new GamepadButtons[XUSER_MAX_COUNT];

            _logger.LogInformation("XInputGamepadService initialized");

            // Start polling task
            _pollingTask = Task.Run(() => PollGamepadsAsync(_cancellationTokenSource.Token));
        }

        #endregion

        #region IGamepadService Implementation

        public async Task<bool> RegisterGamepadHotkeyAsync(string id, GamepadButtons buttons, Action callback)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Hotkey ID cannot be null or empty", nameof(id));

            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            if (buttons == GamepadButtons.None)
                throw new ArgumentException("At least one button must be specified", nameof(buttons));

            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Attempting to register gamepad hotkey: {Id} with buttons {Buttons}",
                    id, buttons);

                if (_registeredHotkeys.ContainsKey(id))
                {
                    _logger.LogWarning("Gamepad hotkey with ID '{Id}' is already registered", id);
                    return false;
                }

                var hotkey = new RegisteredGamepadHotkey
                {
                    Id = id,
                    Buttons = buttons,
                    Callback = callback,
                    RegisteredAt = DateTime.UtcNow
                };

                _registeredHotkeys[id] = hotkey;

                _logger.LogInformation("Successfully registered gamepad hotkey: {Id}", id);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while registering gamepad hotkey {Id}", id);
                return false;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        public async Task<bool> UnregisterGamepadHotkeyAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Hotkey ID cannot be null or empty", nameof(id));

            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Attempting to unregister gamepad hotkey: {Id}", id);

                if (_registeredHotkeys.TryRemove(id, out _))
                {
                    _logger.LogInformation("Successfully unregistered gamepad hotkey: {Id}", id);
                    return true;
                }

                _logger.LogWarning("Gamepad hotkey with ID '{Id}' is not registered", id);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while unregistering gamepad hotkey {Id}", id);
                return false;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        public async Task<int> UnregisterAllGamepadHotkeysAsync()
        {
            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Unregistering all gamepad hotkeys");

                var count = _registeredHotkeys.Count;
                _registeredHotkeys.Clear();

                _logger.LogInformation("Unregistered {Count} gamepad hotkeys", count);
                return count;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        public async Task<IEnumerable<GamepadHotkeyInfo>> GetRegisteredGamepadHotkeysAsync()
        {
            ThrowIfDisposed();

            return await Task.FromResult(_registeredHotkeys.Values.Select(h => new GamepadHotkeyInfo
            {
                Id = h.Id,
                Buttons = h.Buttons,
                DisplayString = FormatGamepadButtonString(h.Buttons),
                RegisteredAt = h.RegisteredAt,
                GamepadIndex = h.GamepadIndex
            }).ToList());
        }

        public async Task<bool> IsGamepadConnectedAsync()
        {
            ThrowIfDisposed();
            return await Task.FromResult(_gamepadConnected.Any(connected => connected));
        }

        public async Task<int> GetConnectedGamepadCountAsync()
        {
            ThrowIfDisposed();
            return await Task.FromResult(_gamepadConnected.Count(connected => connected));
        }

        public GamepadButtonComponents ParseGamepadButtonString(string buttonString)
        {
            if (string.IsNullOrWhiteSpace(buttonString))
            {
                return new GamepadButtonComponents
                {
                    IsValid = false,
                    ErrorMessage = "Button string cannot be null or empty"
                };
            }

            try
            {
                var parts = buttonString.Split('+', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .ToArray();

                if (parts.Length == 0)
                {
                    return new GamepadButtonComponents
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid button format"
                    };
                }

                GamepadButtons buttons = GamepadButtons.None;

                foreach (var part in parts)
                {
                    var buttonName = MapButtonName(part);
                    if (buttonName == GamepadButtons.None)
                    {
                        return new GamepadButtonComponents
                        {
                            IsValid = false,
                            ErrorMessage = $"Unknown button: {part}"
                        };
                    }
                    buttons |= buttonName;
                }

                return new GamepadButtonComponents
                {
                    Buttons = buttons,
                    IsValid = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing gamepad button string: {ButtonString}", buttonString);
                return new GamepadButtonComponents
                {
                    IsValid = false,
                    ErrorMessage = $"Parse error: {ex.Message}"
                };
            }
        }

        public string FormatGamepadButtonString(GamepadButtons buttons)
        {
            var parts = new List<string>();

            // Check each button flag
            if (buttons.HasFlag(GamepadButtons.DPadUp)) parts.Add("DPad↑");
            if (buttons.HasFlag(GamepadButtons.DPadDown)) parts.Add("DPad↓");
            if (buttons.HasFlag(GamepadButtons.DPadLeft)) parts.Add("DPad←");
            if (buttons.HasFlag(GamepadButtons.DPadRight)) parts.Add("DPad→");
            if (buttons.HasFlag(GamepadButtons.Start)) parts.Add("Start");
            if (buttons.HasFlag(GamepadButtons.Back)) parts.Add("Back");
            if (buttons.HasFlag(GamepadButtons.LeftThumb)) parts.Add("L3");
            if (buttons.HasFlag(GamepadButtons.RightThumb)) parts.Add("R3");
            if (buttons.HasFlag(GamepadButtons.LeftShoulder)) parts.Add("LB");
            if (buttons.HasFlag(GamepadButtons.RightShoulder)) parts.Add("RB");
            if (buttons.HasFlag(GamepadButtons.LeftTrigger)) parts.Add("LT");
            if (buttons.HasFlag(GamepadButtons.RightTrigger)) parts.Add("RT");
            if (buttons.HasFlag(GamepadButtons.A)) parts.Add("A");
            if (buttons.HasFlag(GamepadButtons.B)) parts.Add("B");
            if (buttons.HasFlag(GamepadButtons.X)) parts.Add("X");
            if (buttons.HasFlag(GamepadButtons.Y)) parts.Add("Y");

            return parts.Count > 0 ? string.Join("+", parts) : "None";
        }

        /// <summary>
        /// Get the currently pressed buttons for any connected gamepad
        /// </summary>
        /// <returns>GamepadButtons flags for pressed buttons, or None if no gamepad connected</returns>
        public GamepadButtons GetCurrentlyPressedButtons()
        {
            ThrowIfDisposed();

            for (uint i = 0; i < XUSER_MAX_COUNT; i++)
            {
                if (_gamepadConnected[i])
                {
                    var state = new XINPUT_STATE();
                    var result = XInputGetState(i, ref state);

                    if (result == ERROR_SUCCESS)
                    {
                        return ConvertXInputButtons(state.Gamepad);
                    }
                }
            }

            return GamepadButtons.None;
        }

        /// <summary>
        /// Check if any gamepad is currently connected
        /// </summary>
        /// <returns>True if at least one gamepad is connected</returns>
        public bool IsAnyGamepadConnected()
        {
            ThrowIfDisposed();
            return _gamepadConnected.Any(connected => connected);
        }

        #endregion

        #region Private Helper Methods

        private async Task PollGamepadsAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting gamepad polling task");

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    for (uint i = 0; i < XUSER_MAX_COUNT; i++)
                    {
                        var state = new XINPUT_STATE();
                        var result = XInputGetState(i, ref state);

                        var wasConnected = _gamepadConnected[i];
                        var isConnected = result == ERROR_SUCCESS;

                        // Handle connection state changes
                        if (isConnected && !wasConnected)
                        {
                            _gamepadConnected[i] = true;
                            _logger.LogInformation("Gamepad {Index} connected", i);
                            GamepadConnected?.Invoke(this, new GamepadConnectionEventArgs
                            {
                                GamepadIndex = (int)i,
                                EventTime = DateTime.UtcNow
                            });
                        }
                        else if (!isConnected && wasConnected)
                        {
                            _gamepadConnected[i] = false;
                            _logger.LogInformation("Gamepad {Index} disconnected", i);
                            GamepadDisconnected?.Invoke(this, new GamepadConnectionEventArgs
                            {
                                GamepadIndex = (int)i,
                                EventTime = DateTime.UtcNow
                            });
                        }

                        if (isConnected)
                        {
                            ProcessGamepadState(i, state);
                        }
                    }

                    await Task.Delay(POLLING_INTERVAL_MS, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Error during gamepad polling");
                    await Task.Delay(1000, cancellationToken); // Back off on error
                }
            }

            _logger.LogInformation("Gamepad polling task stopped");
        }

        private void ProcessGamepadState(uint gamepadIndex, XINPUT_STATE state)
        {
            // Convert XInput state to our button flags
            var currentButtons = ConvertXInputButtons(state.Gamepad);

            // Detect button press (button is pressed now but wasn't before)
            var newlyPressed = currentButtons & ~_previousButtons[gamepadIndex];

            if (newlyPressed != GamepadButtons.None)
            {
                // Check if current button combination matches any registered hotkey
                foreach (var hotkey in _registeredHotkeys.Values)
                {
                    // Exact match: all buttons in the hotkey must be pressed
                    if ((currentButtons & hotkey.Buttons) == hotkey.Buttons)
                    {
                        _logger.LogDebug("Gamepad hotkey triggered: {Id} on gamepad {Index}",
                            hotkey.Id, gamepadIndex);

                        Task.Run(() =>
                        {
                            try
                            {
                                hotkey.Callback?.Invoke();

                                GamepadHotkeyPressed?.Invoke(this, new GamepadHotkeyPressedEventArgs
                                {
                                    HotkeyId = hotkey.Id,
                                    Buttons = hotkey.Buttons,
                                    PressedAt = DateTime.UtcNow,
                                    GamepadIndex = (int)gamepadIndex
                                });
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Error executing gamepad hotkey callback for {Id}", hotkey.Id);
                            }
                        });
                    }
                }
            }

            _previousButtons[gamepadIndex] = currentButtons;
            _previousStates[gamepadIndex] = state;
        }

        private GamepadButtons ConvertXInputButtons(XINPUT_GAMEPAD gamepad)
        {
            var buttons = (GamepadButtons)gamepad.wButtons;

            // Add trigger buttons if they exceed threshold
            if (gamepad.bLeftTrigger > TRIGGER_THRESHOLD)
                buttons |= GamepadButtons.LeftTrigger;

            if (gamepad.bRightTrigger > TRIGGER_THRESHOLD)
                buttons |= GamepadButtons.RightTrigger;

            return buttons;
        }

        private GamepadButtons MapButtonName(string buttonName)
        {
            return buttonName.ToUpperInvariant() switch
            {
                "A" => GamepadButtons.A,
                "B" => GamepadButtons.B,
                "X" => GamepadButtons.X,
                "Y" => GamepadButtons.Y,
                "LB" or "LEFTSHOULDER" or "L1" => GamepadButtons.LeftShoulder,
                "RB" or "RIGHTSHOULDER" or "R1" => GamepadButtons.RightShoulder,
                "LT" or "LEFTTRIGGER" or "L2" => GamepadButtons.LeftTrigger,
                "RT" or "RIGHTTRIGGER" or "R2" => GamepadButtons.RightTrigger,
                "START" or "MENU" => GamepadButtons.Start,
                "BACK" or "VIEW" or "SELECT" => GamepadButtons.Back,
                "L3" or "LEFTTHUMB" or "LSB" => GamepadButtons.LeftThumb,
                "R3" or "RIGHTTHUMB" or "RSB" => GamepadButtons.RightThumb,
                "DPADUP" or "UP" => GamepadButtons.DPadUp,
                "DPADDOWN" or "DOWN" => GamepadButtons.DPadDown,
                "DPADLEFT" or "LEFT" => GamepadButtons.DPadLeft,
                "DPADRIGHT" or "RIGHT" => GamepadButtons.DPadRight,
                _ => GamepadButtons.None
            };
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(XInputGamepadService));
        }

        #endregion

        #region IDisposable Implementation

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _logger.LogInformation("Disposing XInputGamepadService");

                    try
                    {
                        // Stop polling task
                        _cancellationTokenSource.Cancel();
                        _pollingTask.Wait(TimeSpan.FromSeconds(2));

                        // Clean up resources
                        _cancellationTokenSource?.Dispose();
                        _registrationSemaphore?.Dispose();

                        _logger.LogInformation("XInputGamepadService disposed successfully");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during XInputGamepadService disposal");
                    }
                }

                _disposed = true;
            }
        }

        ~XInputGamepadService()
        {
            Dispose(false);
        }

        #endregion

        #region Private Classes

        private class RegisteredGamepadHotkey
        {
            public string Id { get; set; } = string.Empty;
            public GamepadButtons Buttons { get; set; }
            public Action? Callback { get; set; }
            public DateTime RegisteredAt { get; set; }
            public int GamepadIndex { get; set; } = -1; // -1 means any gamepad
        }

        #endregion
    }
}
