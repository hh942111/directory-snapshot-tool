using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for global hotkey management
    /// </summary>
    public interface IHotkeyService
    {
        /// <summary>
        /// Registers a global hotkey
        /// </summary>
        /// <param name="id">Unique identifier for the hotkey</param>
        /// <param name="modifiers">Modifier keys (Ctrl, Alt, Shift, Win)</param>
        /// <param name="key">Primary key</param>
        /// <param name="callback">Action to execute when hotkey is pressed</param>
        /// <returns>True if successfully registered</returns>
        Task<bool> RegisterHotkeyAsync(string id, ModifierKeys modifiers, VirtualKey key, Action callback);

        /// <summary>
        /// Unregisters a global hotkey
        /// </summary>
        /// <param name="id">Hotkey identifier</param>
        /// <returns>True if successfully unregistered</returns>
        Task<bool> UnregisterHotkeyAsync(string id);

        /// <summary>
        /// Unregisters all hotkeys
        /// </summary>
        /// <returns>Number of hotkeys unregistered</returns>
        Task<int> UnregisterAllHotkeysAsync();

        /// <summary>
        /// Gets all registered hotkeys
        /// </summary>
        /// <returns>List of registered hotkey information</returns>
        Task<IEnumerable<HotkeyInfo>> GetRegisteredHotkeysAsync();

        /// <summary>
        /// Checks if a hotkey combination is available for registration
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>True if available</returns>
        Task<bool> IsHotkeyAvailableAsync(ModifierKeys modifiers, VirtualKey key);

        /// <summary>
        /// Parses a hotkey string into modifiers and key
        /// </summary>
        /// <param name="hotkeyString">String like "Ctrl+Alt+S"</param>
        /// <returns>Parsed hotkey components</returns>
        HotkeyComponents ParseHotkeyString(string hotkeyString);

        /// <summary>
        /// Converts hotkey components to display string
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>Display string like "Ctrl+Alt+S"</returns>
        string FormatHotkeyString(ModifierKeys modifiers, VirtualKey key);

        /// <summary>
        /// Validates a hotkey combination for conflicts and validity
        /// </summary>
        /// <param name="modifiers">Modifier keys</param>
        /// <param name="key">Primary key</param>
        /// <returns>Validation result</returns>
        Task<HotkeyValidationResult> ValidateHotkeyAsync(ModifierKeys modifiers, VirtualKey key);

        /// <summary>
        /// Event raised when a registered hotkey is pressed
        /// </summary>
        event EventHandler<HotkeyPressedEventArgs> HotkeyPressed;
    }

    public class HotkeyInfo
    {
        public string Id { get; set; } = string.Empty;

        public ModifierKeys Modifiers { get; set; }

        public VirtualKey Key { get; set; }

        public string DisplayString { get; set; } = string.Empty;

        public DateTime RegisteredAt { get; set; }
    }

    public class HotkeyComponents
    {
        public ModifierKeys Modifiers { get; set; }

        public VirtualKey Key { get; set; }

        public bool IsValid { get; set; }

        public string? ErrorMessage { get; set; }
    }

    public class HotkeyValidationResult
    {
        public bool IsValid { get; set; }

        public string? ErrorMessage { get; set; }

        public bool HasConflict { get; set; }

        public string? ConflictingApplication { get; set; }
    }

    public class HotkeyPressedEventArgs : EventArgs
    {
        public string HotkeyId { get; set; } = string.Empty;

        public ModifierKeys Modifiers { get; set; }

        public VirtualKey Key { get; set; }

        public DateTime PressedAt { get; set; }
    }

    [Flags]
    public enum ModifierKeys
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Windows = 8
    }

    public enum VirtualKey
    {
        // Letters
        A = 0x41, B = 0x42, C = 0x43, D = 0x44, E = 0x45, F = 0x46, G = 0x47,
        H = 0x48, I = 0x49, J = 0x4A, K = 0x4B, L = 0x4C, M = 0x4D, N = 0x4E,
        O = 0x4F, P = 0x50, Q = 0x51, R = 0x52, S = 0x53, T = 0x54, U = 0x55,
        V = 0x56, W = 0x57, X = 0x58, Y = 0x59, Z = 0x5A,

        // Numbers
        Key0 = 0x30, Key1 = 0x31, Key2 = 0x32, Key3 = 0x33, Key4 = 0x34,
        Key5 = 0x35, Key6 = 0x36, Key7 = 0x37, Key8 = 0x38, Key9 = 0x39,

        // Function keys
        F1 = 0x70, F2 = 0x71, F3 = 0x72, F4 = 0x73, F5 = 0x74, F6 = 0x75,
        F7 = 0x76, F8 = 0x77, F9 = 0x78, F10 = 0x79, F11 = 0x7A, F12 = 0x7B,

        // Common special keys
        Space = 0x20,
        Enter = 0x0D,
        Escape = 0x1B,
        Tab = 0x09,
        Delete = 0x2E,
        Insert = 0x2D,
        Home = 0x24,
        End = 0x23,
        PageUp = 0x21,
        PageDown = 0x22,

        // Arrow keys
        Up = 0x26,
        Down = 0x28,
        Left = 0x25,
        Right = 0x27
    }
}