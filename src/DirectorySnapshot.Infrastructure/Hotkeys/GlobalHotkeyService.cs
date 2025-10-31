using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Hotkeys
{
    /// <summary>
    /// Enterprise-grade global hotkey service implementation using Win32 API
    /// Provides thread-safe registration, conflict detection, and async operation support
    /// </summary>
    public class GlobalHotkeyService : IHotkeyService, IDisposable
    {
        #region Win32 API Declarations

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern uint GetLastError();

        private const int WM_HOTKEY = 0x0312;
        private const uint ERROR_HOTKEY_ALREADY_REGISTERED = 1409;

        // Win32 modifier key constants
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        #endregion

        #region Private Fields

        private readonly ILogger<GlobalHotkeyService> _logger;
        private readonly ConcurrentDictionary<string, RegisteredHotkey> _registeredHotkeys;
        private readonly ConcurrentDictionary<int, string> _hotkeyIdMap;
        private readonly SemaphoreSlim _registrationSemaphore;
        private readonly object _windowLock = new object();

        private IntPtr _windowHandle;
        private HwndSource? _hwndSource;
        private int _nextHotkeyId = 1;
        private bool _disposed = false;

        #endregion

        #region Events

        /// <summary>
        /// Event raised when a registered hotkey is pressed
        /// </summary>
        public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

        #endregion

        #region Constructor and Initialization

        /// <summary>
        /// Initializes a new instance of the GlobalHotkeyService
        /// </summary>
        /// <param name="logger">Logger instance for detailed logging</param>
        public GlobalHotkeyService(ILogger<GlobalHotkeyService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _registeredHotkeys = new ConcurrentDictionary<string, RegisteredHotkey>();
            _hotkeyIdMap = new ConcurrentDictionary<int, string>();
            _registrationSemaphore = new SemaphoreSlim(1, 1);

            _logger.LogInformation("GlobalHotkeyService initialized");
            InitializeWindowHandle();
        }

        /// <summary>
        /// Initializes the window handle for hotkey registration
        /// </summary>
        private void InitializeWindowHandle()
        {
            try
            {
                // Create a hidden window for receiving hotkey messages
                if (System.Windows.Application.Current?.MainWindow != null)
                {
                    var interopHelper = new WindowInteropHelper(System.Windows.Application.Current.MainWindow);
                    _windowHandle = interopHelper.Handle;

                    if (_windowHandle == IntPtr.Zero)
                    {
                        interopHelper.EnsureHandle();
                        _windowHandle = interopHelper.Handle;
                    }

                    _hwndSource = HwndSource.FromHwnd(_windowHandle);
                    _hwndSource?.AddHook(WndProc);

                    _logger.LogDebug("Window handle initialized: {WindowHandle}", _windowHandle);
                }
                else
                {
                    _logger.LogWarning("No main window available for hotkey registration");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize window handle");
                throw new InvalidOperationException("Failed to initialize hotkey service", ex);
            }
        }

        #endregion

        #region IHotkeyService Implementation

        /// <summary>
        /// Registers a global hotkey asynchronously
        /// </summary>
        /// <param name="id">Unique identifier for the hotkey</param>
        /// <param name="modifiers">Modifier keys (Ctrl, Alt, Shift, Win)</param>
        /// <param name="key">Primary key</param>
        /// <param name="callback">Action to execute when hotkey is pressed</param>
        /// <returns>True if successfully registered</returns>
        public async Task<bool> RegisterHotkeyAsync(string id, ModifierKeys modifiers, VirtualKey key, Action callback)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Hotkey ID cannot be null or empty", nameof(id));

            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Attempting to register hotkey: {Id} with combination {Modifiers}+{Key}",
                    id, modifiers, key);

                // Check if hotkey is already registered
                if (_registeredHotkeys.ContainsKey(id))
                {
                    _logger.LogWarning("Hotkey with ID '{Id}' is already registered", id);
                    return false;
                }

                // Validate hotkey availability
                var validationResult = await ValidateHotkeyAsync(modifiers, key);
                if (!validationResult.IsValid)
                {
                    _logger.LogWarning("Hotkey validation failed: {ErrorMessage}", validationResult.ErrorMessage);
                    return false;
                }

                // Convert to Win32 modifiers
                var win32Modifiers = ConvertToWin32Modifiers(modifiers);
                var hotkeyId = Interlocked.Increment(ref _nextHotkeyId);

                // Register with Win32 API
                var success = RegisterHotKey(_windowHandle, hotkeyId, win32Modifiers, (uint)key);

                if (success)
                {
                    var registeredHotkey = new RegisteredHotkey
                    {
                        Id = id,
                        Modifiers = modifiers,
                        Key = key,
                        Callback = callback,
                        Win32Id = hotkeyId,
                        RegisteredAt = DateTime.UtcNow
                    };

                    _registeredHotkeys[id] = registeredHotkey;
                    _hotkeyIdMap[hotkeyId] = id;

                    _logger.LogInformation("Successfully registered hotkey: {Id} with Win32 ID {Win32Id}",
                        id, hotkeyId);
                    return true;
                }
                else
                {
                    var error = GetLastError();
                    var errorMessage = error == ERROR_HOTKEY_ALREADY_REGISTERED
                        ? "Hotkey combination is already in use by another application"
                        : $"Win32 error: {error}";

                    _logger.LogError("Failed to register hotkey {Id}: {ErrorMessage}", id, errorMessage);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while registering hotkey {Id}", id);
                return false;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        /// <summary>
        /// Unregisters a global hotkey asynchronously
        /// </summary>
        /// <param name="id">Hotkey identifier</param>
        /// <returns>True if successfully unregistered</returns>
        public async Task<bool> UnregisterHotkeyAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Hotkey ID cannot be null or empty", nameof(id));

            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Attempting to unregister hotkey: {Id}", id);

                if (!_registeredHotkeys.TryRemove(id, out var hotkey))
                {
                    _logger.LogWarning("Hotkey with ID '{Id}' is not registered", id);
                    return false;
                }

                var success = UnregisterHotKey(_windowHandle, hotkey.Win32Id);
                _hotkeyIdMap.TryRemove(hotkey.Win32Id, out _);

                if (success)
                {
                    _logger.LogInformation("Successfully unregistered hotkey: {Id}", id);
                    return true;
                }
                else
                {
                    var error = GetLastError();
                    _logger.LogError("Failed to unregister hotkey {Id}: Win32 error {Error}", id, error);

                    // Re-add to collection if unregistration failed
                    _registeredHotkeys[id] = hotkey;
                    _hotkeyIdMap[hotkey.Win32Id] = id;
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while unregistering hotkey {Id}", id);
                return false;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        /// <summary>
        /// Unregisters all hotkeys asynchronously
        /// </summary>
        /// <returns>Number of hotkeys unregistered</returns>
        public async Task<int> UnregisterAllHotkeysAsync()
        {
            ThrowIfDisposed();

            await _registrationSemaphore.WaitAsync();
            try
            {
                _logger.LogInformation("Unregistering all hotkeys");

                var count = 0;
                var hotkeyIds = _registeredHotkeys.Keys.ToList();

                foreach (var id in hotkeyIds)
                {
                    if (await UnregisterHotkeyInternalAsync(id))
                    {
                        count++;
                    }
                }

                _logger.LogInformation("Unregistered {Count} hotkeys", count);
                return count;
            }
            finally
            {
                _registrationSemaphore.Release();
            }
        }

        /// <summary>
        /// Gets all registered hotkeys asynchronously
        /// </summary>
        /// <returns>List of registered hotkey information</returns>
        public async Task<IEnumerable<HotkeyInfo>> GetRegisteredHotkeysAsync()
        {
            ThrowIfDisposed();

            return await Task.FromResult(_registeredHotkeys.Values.Select(h => new HotkeyInfo
            {
                Id = h.Id,
                Modifiers = h.Modifiers,
                Key = h.Key,
                DisplayString = FormatHotkeyString(h.Modifiers, h.Key),
                RegisteredAt = h.RegisteredAt
            }).ToList());
        }

        /// <summary>
        /// Checks if a hotkey combination is available for registration
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>True if available</returns>
        public async Task<bool> IsHotkeyAvailableAsync(ModifierKeys modifiers, VirtualKey key)
        {
            ThrowIfDisposed();

            var validationResult = await ValidateHotkeyAsync(modifiers, key);
            return validationResult.IsValid && !validationResult.HasConflict;
        }

        /// <summary>
        /// Parses a hotkey string into modifiers and key
        /// </summary>
        /// <param name="hotkeyString">String like "Ctrl+Alt+S"</param>
        /// <returns>Parsed hotkey components</returns>
        public HotkeyComponents ParseHotkeyString(string hotkeyString)
        {
            if (string.IsNullOrWhiteSpace(hotkeyString))
            {
                return new HotkeyComponents
                {
                    IsValid = false,
                    ErrorMessage = "Hotkey string cannot be null or empty"
                };
            }

            try
            {
                _logger.LogDebug("Parsing hotkey string: {HotkeyString}", hotkeyString);

                var parts = hotkeyString.Split('+', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .ToArray();

                if (parts.Length == 0)
                {
                    return new HotkeyComponents
                    {
                        IsValid = false,
                        ErrorMessage = "Invalid hotkey format"
                    };
                }

                var modifiers = ModifierKeys.None;
                var keyPart = parts[parts.Length - 1]; // Last part is the key

                // Parse modifiers
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    switch (parts[i].ToLowerInvariant())
                    {
                        case "ctrl":
                        case "control":
                            modifiers |= ModifierKeys.Control;
                            break;
                        case "alt":
                            modifiers |= ModifierKeys.Alt;
                            break;
                        case "shift":
                            modifiers |= ModifierKeys.Shift;
                            break;
                        case "win":
                        case "windows":
                            modifiers |= ModifierKeys.Windows;
                            break;
                        default:
                            return new HotkeyComponents
                            {
                                IsValid = false,
                                ErrorMessage = $"Unknown modifier key: {parts[i]}"
                            };
                    }
                }

                // Parse primary key
                if (!Enum.TryParse<VirtualKey>(keyPart, true, out var key))
                {
                    // Try special key mappings
                    key = MapSpecialKey(keyPart);
                    if (key == 0)
                    {
                        return new HotkeyComponents
                        {
                            IsValid = false,
                            ErrorMessage = $"Unknown key: {keyPart}"
                        };
                    }
                }

                _logger.LogDebug("Parsed hotkey: {Modifiers}+{Key}", modifiers, key);

                return new HotkeyComponents
                {
                    Modifiers = modifiers,
                    Key = key,
                    IsValid = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing hotkey string: {HotkeyString}", hotkeyString);
                return new HotkeyComponents
                {
                    IsValid = false,
                    ErrorMessage = $"Parse error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Converts hotkey components to display string
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>Display string like "Ctrl+Alt+S"</returns>
        public string FormatHotkeyString(ModifierKeys modifiers, VirtualKey key)
        {
            var parts = new List<string>();

            if (modifiers.HasFlag(ModifierKeys.Control))
                parts.Add("Ctrl");
            if (modifiers.HasFlag(ModifierKeys.Alt))
                parts.Add("Alt");
            if (modifiers.HasFlag(ModifierKeys.Shift))
                parts.Add("Shift");
            if (modifiers.HasFlag(ModifierKeys.Windows))
                parts.Add("Win");

            parts.Add(FormatKeyName(key));

            return string.Join("+", parts);
        }

        /// <summary>
        /// Validates a hotkey combination for conflicts and validity
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>Validation result</returns>
        public async Task<HotkeyValidationResult> ValidateHotkeyAsync(ModifierKeys modifiers, VirtualKey key)
        {
            await Task.Yield(); // Make method truly async

            var result = new HotkeyValidationResult { IsValid = true };

            try
            {
                _logger.LogDebug("Validating hotkey: {Modifiers}+{Key}", modifiers, key);

                // Check for basic validity
                if (key == 0)
                {
                    result.IsValid = false;
                    result.ErrorMessage = "Invalid key specified";
                    return result;
                }

                // Check if already registered in this service
                var existingHotkey = _registeredHotkeys.Values
                    .FirstOrDefault(h => h.Modifiers == modifiers && h.Key == key);

                if (existingHotkey != null)
                {
                    result.IsValid = false;
                    result.HasConflict = true;
                    result.ErrorMessage = $"Hotkey is already registered with ID: {existingHotkey.Id}";
                    result.ConflictingApplication = "Current Application";
                    return result;
                }

                // Test registration to check for system conflicts
                var testId = Interlocked.Increment(ref _nextHotkeyId);
                var win32Modifiers = ConvertToWin32Modifiers(modifiers);

                var canRegister = RegisterHotKey(_windowHandle, testId, win32Modifiers, (uint)key);

                if (canRegister)
                {
                    // Immediately unregister the test hotkey
                    UnregisterHotKey(_windowHandle, testId);
                    _logger.LogDebug("Hotkey validation successful: {Modifiers}+{Key}", modifiers, key);
                }
                else
                {
                    var error = GetLastError();
                    if (error == ERROR_HOTKEY_ALREADY_REGISTERED)
                    {
                        result.IsValid = false;
                        result.HasConflict = true;
                        result.ErrorMessage = "Hotkey combination is already in use by another application";
                        result.ConflictingApplication = "Unknown Application";

                        _logger.LogWarning("Hotkey conflict detected: {Modifiers}+{Key} already in use",
                            modifiers, key);
                    }
                    else
                    {
                        result.IsValid = false;
                        result.ErrorMessage = $"System error during validation: {error}";

                        _logger.LogError("System error during hotkey validation: {Error}", error);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during hotkey validation");

                return new HotkeyValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Validation error: {ex.Message}"
                };
            }
        }

        #endregion

        #region Private Helper Methods

        /// <summary>
        /// Window procedure for handling hotkey messages
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                var hotkeyId = wParam.ToInt32();

                if (_hotkeyIdMap.TryGetValue(hotkeyId, out var id) &&
                    _registeredHotkeys.TryGetValue(id, out var hotkey))
                {
                    _logger.LogDebug("Hotkey pressed: {Id}", id);

                    Task.Run(() =>
                    {
                        try
                        {
                            // Invoke callback
                            hotkey.Callback?.Invoke();

                            // Raise event
                            HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs
                            {
                                HotkeyId = id,
                                Modifiers = hotkey.Modifiers,
                                Key = hotkey.Key,
                                PressedAt = DateTime.UtcNow
                            });
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error executing hotkey callback for {Id}", id);
                        }
                    });
                }

                handled = true;
            }

            return IntPtr.Zero;
        }

        /// <summary>
        /// Converts ModifierKeys to Win32 modifier constants
        /// </summary>
        private static uint ConvertToWin32Modifiers(ModifierKeys modifiers)
        {
            uint win32Modifiers = MOD_NOREPEAT; // Prevent repeated firing

            if (modifiers.HasFlag(ModifierKeys.Alt))
                win32Modifiers |= MOD_ALT;
            if (modifiers.HasFlag(ModifierKeys.Control))
                win32Modifiers |= MOD_CONTROL;
            if (modifiers.HasFlag(ModifierKeys.Shift))
                win32Modifiers |= MOD_SHIFT;
            if (modifiers.HasFlag(ModifierKeys.Windows))
                win32Modifiers |= MOD_WIN;

            return win32Modifiers;
        }

        /// <summary>
        /// Maps special key names to VirtualKey values
        /// </summary>
        private static VirtualKey MapSpecialKey(string keyName)
        {
            return keyName.ToLowerInvariant() switch
            {
                "space" => VirtualKey.Space,
                "enter" => VirtualKey.Enter,
                "return" => VirtualKey.Enter,
                "esc" => VirtualKey.Escape,
                "escape" => VirtualKey.Escape,
                "tab" => VirtualKey.Tab,
                "del" => VirtualKey.Delete,
                "delete" => VirtualKey.Delete,
                "ins" => VirtualKey.Insert,
                "insert" => VirtualKey.Insert,
                "home" => VirtualKey.Home,
                "end" => VirtualKey.End,
                "pageup" => VirtualKey.PageUp,
                "pagedown" => VirtualKey.PageDown,
                "up" => VirtualKey.Up,
                "down" => VirtualKey.Down,
                "left" => VirtualKey.Left,
                "right" => VirtualKey.Right,
                _ => 0
            };
        }

        /// <summary>
        /// Formats a VirtualKey for display
        /// </summary>
        private static string FormatKeyName(VirtualKey key)
        {
            return key switch
            {
                VirtualKey.Space => "Space",
                VirtualKey.Enter => "Enter",
                VirtualKey.Escape => "Esc",
                VirtualKey.Tab => "Tab",
                VirtualKey.Delete => "Del",
                VirtualKey.Insert => "Ins",
                VirtualKey.PageUp => "PageUp",
                VirtualKey.PageDown => "PageDown",
                VirtualKey.Up => "↑",
                VirtualKey.Down => "↓",
                VirtualKey.Left => "←",
                VirtualKey.Right => "→",
                _ => key.ToString()
            };
        }

        /// <summary>
        /// Internal unregister method without semaphore locking
        /// </summary>
        private async Task<bool> UnregisterHotkeyInternalAsync(string id)
        {
            if (!_registeredHotkeys.TryRemove(id, out var hotkey))
                return false;

            var success = UnregisterHotKey(_windowHandle, hotkey.Win32Id);
            _hotkeyIdMap.TryRemove(hotkey.Win32Id, out _);

            if (!success)
            {
                var error = GetLastError();
                _logger.LogError("Failed to unregister hotkey {Id}: Win32 error {Error}", id, error);

                // Re-add to collection if unregistration failed
                _registeredHotkeys[id] = hotkey;
                _hotkeyIdMap[hotkey.Win32Id] = id;
            }

            return success;
        }

        /// <summary>
        /// Throws ObjectDisposedException if the service has been disposed
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(GlobalHotkeyService));
        }

        #endregion

        #region IDisposable Implementation

        /// <summary>
        /// Disposes the GlobalHotkeyService and cleans up resources
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Protected dispose method
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _logger.LogInformation("Disposing GlobalHotkeyService");

                    try
                    {
                        // Unregister all hotkeys
                        var task = UnregisterAllHotkeysAsync();
                        task.Wait(TimeSpan.FromSeconds(5)); // Wait up to 5 seconds

                        // Clean up window hook
                        lock (_windowLock)
                        {
                            _hwndSource?.RemoveHook(WndProc);
                            _hwndSource?.Dispose();
                            _hwndSource = null;
                        }

                        // Dispose semaphore
                        _registrationSemaphore?.Dispose();

                        _logger.LogInformation("GlobalHotkeyService disposed successfully");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during GlobalHotkeyService disposal");
                    }
                }

                _disposed = true;
            }
        }

        /// <summary>
        /// Finalizer
        /// </summary>
        ~GlobalHotkeyService()
        {
            Dispose(false);
        }

        #endregion

        #region Private Classes

        /// <summary>
        /// Internal class representing a registered hotkey
        /// </summary>
        private class RegisteredHotkey
        {
            public string Id { get; set; } = string.Empty;
            public ModifierKeys Modifiers { get; set; }
            public VirtualKey Key { get; set; }
            public Action? Callback { get; set; }
            public int Win32Id { get; set; }
            public DateTime RegisteredAt { get; set; }
        }

        #endregion
    }
}