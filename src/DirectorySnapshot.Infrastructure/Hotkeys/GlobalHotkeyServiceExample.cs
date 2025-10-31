using System;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Hotkeys
{
    /// <summary>
    /// Example usage of the GlobalHotkeyService demonstrating all features
    /// This is a sample class showing how to integrate and use the service
    /// </summary>
    public class GlobalHotkeyServiceExample
    {
        private readonly ILogger<GlobalHotkeyServiceExample> _logger;
        private readonly GlobalHotkeyService _hotkeyService;

        public GlobalHotkeyServiceExample(ILogger<GlobalHotkeyServiceExample> logger)
        {
            _logger = logger;

            // Initialize the hotkey service with its own logger
            var hotkeyLogger = LoggerFactory.Create(builder => builder.AddConsole())
                .CreateLogger<GlobalHotkeyService>();

            _hotkeyService = new GlobalHotkeyService(hotkeyLogger);

            // Subscribe to hotkey pressed events
            _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        }

        /// <summary>
        /// Demonstrates registering various hotkey combinations
        /// </summary>
        public async Task RegisterExampleHotkeysAsync()
        {
            _logger.LogInformation("Registering example hotkeys...");

            try
            {
                // Register Ctrl+Alt+S for taking snapshot
                var success1 = await _hotkeyService.RegisterHotkeyAsync(
                    "snapshot",
                    ModifierKeys.Control | ModifierKeys.Alt,
                    VirtualKey.S,
                    () => _logger.LogInformation("Snapshot hotkey pressed!"));

                _logger.LogInformation("Snapshot hotkey registration: {Success}", success1);

                // Register Ctrl+Shift+R for restore
                var success2 = await _hotkeyService.RegisterHotkeyAsync(
                    "restore",
                    ModifierKeys.Control | ModifierKeys.Shift,
                    VirtualKey.R,
                    () => _logger.LogInformation("Restore hotkey pressed!"));

                _logger.LogInformation("Restore hotkey registration: {Success}", success2);

                // Register Win+F12 for showing application
                var success3 = await _hotkeyService.RegisterHotkeyAsync(
                    "show_app",
                    ModifierKeys.Windows,
                    VirtualKey.F12,
                    () => _logger.LogInformation("Show application hotkey pressed!"));

                _logger.LogInformation("Show app hotkey registration: {Success}", success3);

                // Test hotkey parsing
                await DemonstrateHotkeyParsingAsync();

                // Show registered hotkeys
                await ShowRegisteredHotkeysAsync();

                // Test validation
                await DemonstrateValidationAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during hotkey registration");
            }
        }

        /// <summary>
        /// Demonstrates hotkey string parsing functionality
        /// </summary>
        private async Task DemonstrateHotkeyParsingAsync()
        {
            _logger.LogInformation("Demonstrating hotkey parsing...");

            var hotkeyStrings = new[]
            {
                "Ctrl+Alt+S",
                "Shift+F1",
                "Win+Space",
                "Alt+Tab",
                "Invalid+Combo"
            };

            foreach (var hotkeyString in hotkeyStrings)
            {
                var parsed = _hotkeyService.ParseHotkeyString(hotkeyString);

                if (parsed.IsValid)
                {
                    var formatted = _hotkeyService.FormatHotkeyString(parsed.Modifiers, parsed.Key);
                    _logger.LogInformation("Parsed '{HotkeyString}' -> {Modifiers}+{Key} -> '{Formatted}'",
                        hotkeyString, parsed.Modifiers, parsed.Key, formatted);
                }
                else
                {
                    _logger.LogWarning("Failed to parse '{HotkeyString}': {Error}",
                        hotkeyString, parsed.ErrorMessage);
                }
            }
        }

        /// <summary>
        /// Shows all currently registered hotkeys
        /// </summary>
        private async Task ShowRegisteredHotkeysAsync()
        {
            _logger.LogInformation("Currently registered hotkeys:");

            var hotkeys = await _hotkeyService.GetRegisteredHotkeysAsync();

            foreach (var hotkey in hotkeys)
            {
                _logger.LogInformation("- {Id}: {DisplayString} (registered at {RegisteredAt})",
                    hotkey.Id, hotkey.DisplayString, hotkey.RegisteredAt);
            }
        }

        /// <summary>
        /// Demonstrates hotkey validation and conflict detection
        /// </summary>
        private async Task DemonstrateValidationAsync()
        {
            _logger.LogInformation("Demonstrating hotkey validation...");

            // Test validation for an available hotkey
            var validation1 = await _hotkeyService.ValidateHotkeyAsync(
                ModifierKeys.Control | ModifierKeys.Alt, VirtualKey.F1);

            _logger.LogInformation("Ctrl+Alt+F1 validation: Valid={IsValid}, Conflict={HasConflict}",
                validation1.IsValid, validation1.HasConflict);

            // Test validation for an already registered hotkey
            var validation2 = await _hotkeyService.ValidateHotkeyAsync(
                ModifierKeys.Control | ModifierKeys.Alt, VirtualKey.S);

            _logger.LogInformation("Ctrl+Alt+S validation: Valid={IsValid}, Conflict={HasConflict}, Error={Error}",
                validation2.IsValid, validation2.HasConflict, validation2.ErrorMessage);

            // Test availability check
            var available = await _hotkeyService.IsHotkeyAvailableAsync(
                ModifierKeys.Control | ModifierKeys.Shift, VirtualKey.F2);

            _logger.LogInformation("Ctrl+Shift+F2 available: {Available}", available);
        }

        /// <summary>
        /// Event handler for hotkey pressed events
        /// </summary>
        private void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
        {
            _logger.LogInformation("Hotkey pressed event: {HotkeyId} ({DisplayString}) at {PressedAt}",
                e.HotkeyId,
                _hotkeyService.FormatHotkeyString(e.Modifiers, e.Key),
                e.PressedAt);
        }

        /// <summary>
        /// Demonstrates unregistering hotkeys
        /// </summary>
        public async Task UnregisterHotkeysAsync()
        {
            _logger.LogInformation("Unregistering hotkeys...");

            // Unregister a specific hotkey
            var success = await _hotkeyService.UnregisterHotkeyAsync("snapshot");
            _logger.LogInformation("Unregistered snapshot hotkey: {Success}", success);

            // Show remaining hotkeys
            await ShowRegisteredHotkeysAsync();

            // Unregister all remaining hotkeys
            var count = await _hotkeyService.UnregisterAllHotkeysAsync();
            _logger.LogInformation("Unregistered {Count} hotkeys", count);
        }

        /// <summary>
        /// Demonstrates error handling and edge cases
        /// </summary>
        public async Task DemonstrateErrorHandlingAsync()
        {
            _logger.LogInformation("Demonstrating error handling...");

            try
            {
                // Try to register with invalid parameters
                await _hotkeyService.RegisterHotkeyAsync("", ModifierKeys.None, VirtualKey.A, () => { });
            }
            catch (ArgumentException ex)
            {
                _logger.LogInformation("Expected error for empty ID: {Message}", ex.Message);
            }

            try
            {
                // Try to register with null callback
                await _hotkeyService.RegisterHotkeyAsync("test", ModifierKeys.Control, VirtualKey.A, null!);
            }
            catch (ArgumentNullException ex)
            {
                _logger.LogInformation("Expected error for null callback: {Message}", ex.Message);
            }

            // Try to register the same hotkey twice
            await _hotkeyService.RegisterHotkeyAsync("duplicate1", ModifierKeys.Control, VirtualKey.F1, () => { });
            var duplicate = await _hotkeyService.RegisterHotkeyAsync("duplicate2", ModifierKeys.Control, VirtualKey.F1, () => { });

            _logger.LogInformation("Duplicate registration result: {Result}", duplicate);

            // Try to unregister non-existent hotkey
            var unregisterResult = await _hotkeyService.UnregisterHotkeyAsync("nonexistent");
            _logger.LogInformation("Unregister non-existent result: {Result}", unregisterResult);
        }

        /// <summary>
        /// Cleanup resources
        /// </summary>
        public void Dispose()
        {
            _hotkeyService?.Dispose();
        }
    }
}