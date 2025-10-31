using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for gamepad hotkey management
    /// </summary>
    public interface IGamepadService
    {
        /// <summary>
        /// Registers a gamepad hotkey combination
        /// </summary>
        /// <param name="id">Unique identifier for the hotkey</param>
        /// <param name="buttons">Button combination</param>
        /// <param name="callback">Action to execute when pressed</param>
        /// <returns>True if successfully registered</returns>
        Task<bool> RegisterGamepadHotkeyAsync(string id, GamepadButtons buttons, Action callback);

        /// <summary>
        /// Unregisters a gamepad hotkey
        /// </summary>
        /// <param name="id">Hotkey identifier</param>
        /// <returns>True if successfully unregistered</returns>
        Task<bool> UnregisterGamepadHotkeyAsync(string id);

        /// <summary>
        /// Unregisters all gamepad hotkeys
        /// </summary>
        /// <returns>Number of hotkeys unregistered</returns>
        Task<int> UnregisterAllGamepadHotkeysAsync();

        /// <summary>
        /// Gets all registered gamepad hotkeys
        /// </summary>
        /// <returns>List of registered gamepad hotkey information</returns>
        Task<IEnumerable<GamepadHotkeyInfo>> GetRegisteredGamepadHotkeysAsync();

        /// <summary>
        /// Checks if any gamepad is connected
        /// </summary>
        /// <returns>True if at least one gamepad is connected</returns>
        Task<bool> IsGamepadConnectedAsync();

        /// <summary>
        /// Gets the number of connected gamepads
        /// </summary>
        /// <returns>Number of connected gamepads (0-4 for XInput)</returns>
        Task<int> GetConnectedGamepadCountAsync();

        /// <summary>
        /// Parses a gamepad button string into button flags
        /// </summary>
        /// <param name="buttonString">String like "LB+A" or "RB+X"</param>
        /// <returns>Parsed button components</returns>
        GamepadButtonComponents ParseGamepadButtonString(string buttonString);

        /// <summary>
        /// Converts button flags to display string
        /// </summary>
        /// <param name="buttons">Button flags</param>
        /// <returns>Display string like "LB+A"</returns>
        string FormatGamepadButtonString(GamepadButtons buttons);

        /// <summary>
        /// Event raised when a registered gamepad hotkey is pressed
        /// </summary>
        event EventHandler<GamepadHotkeyPressedEventArgs> GamepadHotkeyPressed;

        /// <summary>
        /// Event raised when a gamepad is connected
        /// </summary>
        event EventHandler<GamepadConnectionEventArgs> GamepadConnected;

        /// <summary>
        /// Event raised when a gamepad is disconnected
        /// </summary>
        event EventHandler<GamepadConnectionEventArgs> GamepadDisconnected;
    }

    /// <summary>
    /// Gamepad button flags (can be combined for button combinations)
    /// Based on XInput button definitions
    /// </summary>
    [Flags]
    public enum GamepadButtons : ushort
    {
        None = 0x0000,

        // D-pad buttons
        DPadUp = 0x0001,
        DPadDown = 0x0002,
        DPadLeft = 0x0004,
        DPadRight = 0x0008,

        // Menu buttons
        Start = 0x0010,
        Back = 0x0020,

        // Thumbstick buttons
        LeftThumb = 0x0040,
        RightThumb = 0x0080,

        // Shoulder buttons
        LeftShoulder = 0x0100,
        RightShoulder = 0x0200,

        // Face buttons
        A = 0x1000,
        B = 0x2000,
        X = 0x4000,
        Y = 0x8000,

        // Trigger buttons (treated as digital)
        // Note: Triggers are analog, but we treat them as digital (>50% = pressed)
        LeftTrigger = 0x0400,
        RightTrigger = 0x0800
    }

    public class GamepadHotkeyInfo
    {
        public string Id { get; set; } = string.Empty;
        public GamepadButtons Buttons { get; set; }
        public string DisplayString { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; }
        public int GamepadIndex { get; set; } = 0; // 0-3 for XInput
    }

    public class GamepadButtonComponents
    {
        public GamepadButtons Buttons { get; set; }
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class GamepadHotkeyPressedEventArgs : EventArgs
    {
        public string HotkeyId { get; set; } = string.Empty;
        public GamepadButtons Buttons { get; set; }
        public DateTime PressedAt { get; set; }
        public int GamepadIndex { get; set; } = 0;
    }

    public class GamepadConnectionEventArgs : EventArgs
    {
        public int GamepadIndex { get; set; }
        public DateTime EventTime { get; set; }
    }
}
