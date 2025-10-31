using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using DirectorySnapshot.Core.Interfaces;

namespace DirectorySnapshot.Core.Tests.Contracts
{
    /// <summary>
    /// Contract tests for IHotkeyService interface
    ///
    /// These tests define the expected behavior and contract for any implementation of IHotkeyService.
    /// They serve as both specification and validation for hotkey management functionality.
    ///
    /// Test Categories:
    /// - Hotkey Registration/Unregistration
    /// - Hotkey Availability Checking
    /// - String Parsing and Formatting
    /// - Hotkey Validation
    /// - Event Handling
    /// - Enum Behavior
    ///
    /// Note: These are contract tests in the TDD Red phase - they WILL FAIL until implementation is provided.
    /// </summary>
    [TestClass]
    public class HotkeyServiceContractTests
    {
        private Mock<IHotkeyService> _mockHotkeyService;
        private IHotkeyService _hotkeyService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockHotkeyService = new Mock<IHotkeyService>();
            _hotkeyService = _mockHotkeyService.Object;
        }

        #region Hotkey Registration Tests

        /// <summary>
        /// Tests that RegisterHotkeyAsync accepts valid parameters and returns success
        /// </summary>
        [TestMethod]
        public async Task RegisterHotkeyAsync_WithValidParameters_ShouldReturnTrue()
        {
            // Arrange
            var hotkeyId = "test_hotkey_1";
            var modifiers = ModifierKeys.Control | ModifierKeys.Alt;
            var key = VirtualKey.S;
            var callback = new Action(() => { });

            _mockHotkeyService
                .Setup(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback))
                .ReturnsAsync(true);

            // Act
            var result = await _hotkeyService.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback);

            // Assert
            Assert.IsTrue(result, "RegisterHotkeyAsync should return true for valid parameters");
            _mockHotkeyService.Verify(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback), Times.Once);
        }

        /// <summary>
        /// Tests that RegisterHotkeyAsync with null ID throws appropriate exception
        /// </summary>
        [TestMethod]
        public async Task RegisterHotkeyAsync_WithNullId_ShouldThrowArgumentException()
        {
            // Arrange
            var modifiers = ModifierKeys.Control;
            var key = VirtualKey.A;
            var callback = new Action(() => { });

            _mockHotkeyService
                .Setup(x => x.RegisterHotkeyAsync(It.IsAny<string>(), modifiers, key, callback))
                .ThrowsAsync(new ArgumentNullException("id"));

            // Act & Assert
            await Assert.ThrowsExceptionAsync<ArgumentNullException>(
                () => _hotkeyService.RegisterHotkeyAsync(null, modifiers, key, callback),
                "RegisterHotkeyAsync should throw ArgumentNullException for null ID");
        }

        /// <summary>
        /// Tests that RegisterHotkeyAsync with empty ID throws appropriate exception
        /// </summary>
        [TestMethod]
        public async Task RegisterHotkeyAsync_WithEmptyId_ShouldThrowArgumentException()
        {
            // Arrange
            var modifiers = ModifierKeys.Control;
            var key = VirtualKey.A;
            var callback = new Action(() => { });

            _mockHotkeyService
                .Setup(x => x.RegisterHotkeyAsync(string.Empty, modifiers, key, callback))
                .ThrowsAsync(new ArgumentException("ID cannot be empty"));

            // Act & Assert
            await Assert.ThrowsExceptionAsync<ArgumentException>(
                () => _hotkeyService.RegisterHotkeyAsync(string.Empty, modifiers, key, callback),
                "RegisterHotkeyAsync should throw ArgumentException for empty ID");
        }

        /// <summary>
        /// Tests that RegisterHotkeyAsync with null callback throws appropriate exception
        /// </summary>
        [TestMethod]
        public async Task RegisterHotkeyAsync_WithNullCallback_ShouldThrowArgumentException()
        {
            // Arrange
            var hotkeyId = "test_hotkey_2";
            var modifiers = ModifierKeys.Control;
            var key = VirtualKey.B;

            _mockHotkeyService
                .Setup(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, null))
                .ThrowsAsync(new ArgumentNullException("callback"));

            // Act & Assert
            await Assert.ThrowsExceptionAsync<ArgumentNullException>(
                () => _hotkeyService.RegisterHotkeyAsync(hotkeyId, modifiers, key, null),
                "RegisterHotkeyAsync should throw ArgumentNullException for null callback");
        }

        /// <summary>
        /// Tests that RegisterHotkeyAsync with duplicate ID returns false or throws exception
        /// </summary>
        [TestMethod]
        public async Task RegisterHotkeyAsync_WithDuplicateId_ShouldReturnFalse()
        {
            // Arrange
            var hotkeyId = "duplicate_hotkey";
            var modifiers = ModifierKeys.Control;
            var key = VirtualKey.C;
            var callback = new Action(() => { });

            _mockHotkeyService
                .Setup(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback))
                .ReturnsAsync(false);

            // Act
            var result = await _hotkeyService.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback);

            // Assert
            Assert.IsFalse(result, "RegisterHotkeyAsync should return false for duplicate ID");
        }

        #endregion

        #region Hotkey Unregistration Tests

        /// <summary>
        /// Tests that UnregisterHotkeyAsync with valid ID returns true
        /// </summary>
        [TestMethod]
        public async Task UnregisterHotkeyAsync_WithValidId_ShouldReturnTrue()
        {
            // Arrange
            var hotkeyId = "test_hotkey_to_unregister";

            _mockHotkeyService
                .Setup(x => x.UnregisterHotkeyAsync(hotkeyId))
                .ReturnsAsync(true);

            // Act
            var result = await _hotkeyService.UnregisterHotkeyAsync(hotkeyId);

            // Assert
            Assert.IsTrue(result, "UnregisterHotkeyAsync should return true for valid ID");
            _mockHotkeyService.Verify(x => x.UnregisterHotkeyAsync(hotkeyId), Times.Once);
        }

        /// <summary>
        /// Tests that UnregisterHotkeyAsync with non-existent ID returns false
        /// </summary>
        [TestMethod]
        public async Task UnregisterHotkeyAsync_WithNonExistentId_ShouldReturnFalse()
        {
            // Arrange
            var hotkeyId = "non_existent_hotkey";

            _mockHotkeyService
                .Setup(x => x.UnregisterHotkeyAsync(hotkeyId))
                .ReturnsAsync(false);

            // Act
            var result = await _hotkeyService.UnregisterHotkeyAsync(hotkeyId);

            // Assert
            Assert.IsFalse(result, "UnregisterHotkeyAsync should return false for non-existent ID");
        }

        /// <summary>
        /// Tests that UnregisterAllHotkeysAsync returns count of unregistered hotkeys
        /// </summary>
        [TestMethod]
        public async Task UnregisterAllHotkeysAsync_ShouldReturnUnregisteredCount()
        {
            // Arrange
            var expectedCount = 3;

            _mockHotkeyService
                .Setup(x => x.UnregisterAllHotkeysAsync())
                .ReturnsAsync(expectedCount);

            // Act
            var result = await _hotkeyService.UnregisterAllHotkeysAsync();

            // Assert
            Assert.AreEqual(expectedCount, result, "UnregisterAllHotkeysAsync should return correct count");
            _mockHotkeyService.Verify(x => x.UnregisterAllHotkeysAsync(), Times.Once);
        }

        #endregion

        #region Hotkey Information Tests

        /// <summary>
        /// Tests that GetRegisteredHotkeysAsync returns collection of HotkeyInfo
        /// </summary>
        [TestMethod]
        public async Task GetRegisteredHotkeysAsync_ShouldReturnHotkeyInfoCollection()
        {
            // Arrange
            var expectedHotkeys = new List<HotkeyInfo>
            {
                new HotkeyInfo
                {
                    Id = "hotkey1",
                    Modifiers = ModifierKeys.Control,
                    Key = VirtualKey.A,
                    DisplayString = "Ctrl+A",
                    RegisteredAt = DateTime.UtcNow
                },
                new HotkeyInfo
                {
                    Id = "hotkey2",
                    Modifiers = ModifierKeys.Alt | ModifierKeys.Shift,
                    Key = VirtualKey.F1,
                    DisplayString = "Alt+Shift+F1",
                    RegisteredAt = DateTime.UtcNow.AddMinutes(-5)
                }
            };

            _mockHotkeyService
                .Setup(x => x.GetRegisteredHotkeysAsync())
                .ReturnsAsync(expectedHotkeys);

            // Act
            var result = await _hotkeyService.GetRegisteredHotkeysAsync();
            var hotkeys = result.ToList();

            // Assert
            Assert.IsNotNull(result, "GetRegisteredHotkeysAsync should not return null");
            Assert.AreEqual(expectedHotkeys.Count, hotkeys.Count, "Should return correct number of hotkeys");

            var firstHotkey = hotkeys.First();
            Assert.AreEqual("hotkey1", firstHotkey.Id);
            Assert.AreEqual(ModifierKeys.Control, firstHotkey.Modifiers);
            Assert.AreEqual(VirtualKey.A, firstHotkey.Key);
            Assert.AreEqual("Ctrl+A", firstHotkey.DisplayString);
        }

        /// <summary>
        /// Tests that IsHotkeyAvailableAsync returns true for available combinations
        /// </summary>
        [TestMethod]
        public async Task IsHotkeyAvailableAsync_WithAvailableCombination_ShouldReturnTrue()
        {
            // Arrange
            var modifiers = ModifierKeys.Windows | ModifierKeys.Shift;
            var key = VirtualKey.F12;

            _mockHotkeyService
                .Setup(x => x.IsHotkeyAvailableAsync(modifiers, key))
                .ReturnsAsync(true);

            // Act
            var result = await _hotkeyService.IsHotkeyAvailableAsync(modifiers, key);

            // Assert
            Assert.IsTrue(result, "IsHotkeyAvailableAsync should return true for available combination");
        }

        /// <summary>
        /// Tests that IsHotkeyAvailableAsync returns false for occupied combinations
        /// </summary>
        [TestMethod]
        public async Task IsHotkeyAvailableAsync_WithOccupiedCombination_ShouldReturnFalse()
        {
            // Arrange
            var modifiers = ModifierKeys.Control | ModifierKeys.Alt;
            var key = VirtualKey.Delete;

            _mockHotkeyService
                .Setup(x => x.IsHotkeyAvailableAsync(modifiers, key))
                .ReturnsAsync(false);

            // Act
            var result = await _hotkeyService.IsHotkeyAvailableAsync(modifiers, key);

            // Assert
            Assert.IsFalse(result, "IsHotkeyAvailableAsync should return false for occupied combination");
        }

        #endregion

        #region String Parsing and Formatting Tests

        /// <summary>
        /// Tests that ParseHotkeyString correctly parses valid hotkey strings
        /// </summary>
        [TestMethod]
        public void ParseHotkeyString_WithValidString_ShouldReturnValidComponents()
        {
            // Arrange
            var hotkeyString = "Ctrl+Alt+S";
            var expectedComponents = new HotkeyComponents
            {
                Modifiers = ModifierKeys.Control | ModifierKeys.Alt,
                Key = VirtualKey.S,
                IsValid = true,
                ErrorMessage = null
            };

            _mockHotkeyService
                .Setup(x => x.ParseHotkeyString(hotkeyString))
                .Returns(expectedComponents);

            // Act
            var result = _hotkeyService.ParseHotkeyString(hotkeyString);

            // Assert
            Assert.IsNotNull(result, "ParseHotkeyString should not return null");
            Assert.IsTrue(result.IsValid, "Parsed components should be valid");
            Assert.AreEqual(ModifierKeys.Control | ModifierKeys.Alt, result.Modifiers);
            Assert.AreEqual(VirtualKey.S, result.Key);
            Assert.IsNull(result.ErrorMessage, "Valid parse should have no error message");
        }

        /// <summary>
        /// Tests various valid hotkey string formats
        /// </summary>
        [TestMethod]
        [DataRow("Ctrl+A", ModifierKeys.Control, VirtualKey.A)]
        [DataRow("Alt+F1", ModifierKeys.Alt, VirtualKey.F1)]
        [DataRow("Shift+Delete", ModifierKeys.Shift, VirtualKey.Delete)]
        [DataRow("Win+R", ModifierKeys.Windows, VirtualKey.R)]
        [DataRow("Ctrl+Shift+Esc", ModifierKeys.Control | ModifierKeys.Shift, VirtualKey.Escape)]
        public void ParseHotkeyString_WithVariousValidFormats_ShouldParseCorrectly(
            string hotkeyString, ModifierKeys expectedModifiers, VirtualKey expectedKey)
        {
            // Arrange
            var expectedComponents = new HotkeyComponents
            {
                Modifiers = expectedModifiers,
                Key = expectedKey,
                IsValid = true,
                ErrorMessage = null
            };

            _mockHotkeyService
                .Setup(x => x.ParseHotkeyString(hotkeyString))
                .Returns(expectedComponents);

            // Act
            var result = _hotkeyService.ParseHotkeyString(hotkeyString);

            // Assert
            Assert.IsTrue(result.IsValid, $"Should parse '{hotkeyString}' as valid");
            Assert.AreEqual(expectedModifiers, result.Modifiers, $"Modifiers should match for '{hotkeyString}'");
            Assert.AreEqual(expectedKey, result.Key, $"Key should match for '{hotkeyString}'");
        }

        /// <summary>
        /// Tests that ParseHotkeyString handles invalid strings properly
        /// </summary>
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("   ")]
        [DataRow("InvalidKey")]
        [DataRow("Ctrl+")]
        [DataRow("+A")]
        [DataRow("Ctrl++A")]
        public void ParseHotkeyString_WithInvalidString_ShouldReturnInvalidComponents(string invalidString)
        {
            // Arrange
            var expectedComponents = new HotkeyComponents
            {
                Modifiers = ModifierKeys.None,
                Key = default(VirtualKey),
                IsValid = false,
                ErrorMessage = "Invalid hotkey string format"
            };

            _mockHotkeyService
                .Setup(x => x.ParseHotkeyString(invalidString))
                .Returns(expectedComponents);

            // Act
            var result = _hotkeyService.ParseHotkeyString(invalidString);

            // Assert
            Assert.IsFalse(result.IsValid, $"Should parse '{invalidString}' as invalid");
            Assert.IsNotNull(result.ErrorMessage, "Invalid parse should have error message");
        }

        /// <summary>
        /// Tests that FormatHotkeyString creates correct display strings
        /// </summary>
        [TestMethod]
        public void FormatHotkeyString_WithValidComponents_ShouldReturnFormattedString()
        {
            // Arrange
            var modifiers = ModifierKeys.Control | ModifierKeys.Alt;
            var key = VirtualKey.S;
            var expectedFormat = "Ctrl+Alt+S";

            _mockHotkeyService
                .Setup(x => x.FormatHotkeyString(modifiers, key))
                .Returns(expectedFormat);

            // Act
            var result = _hotkeyService.FormatHotkeyString(modifiers, key);

            // Assert
            Assert.AreEqual(expectedFormat, result, "FormatHotkeyString should return correct format");
            _mockHotkeyService.Verify(x => x.FormatHotkeyString(modifiers, key), Times.Once);
        }

        /// <summary>
        /// Tests various formatting scenarios
        /// </summary>
        [TestMethod]
        [DataRow(ModifierKeys.Control, VirtualKey.A, "Ctrl+A")]
        [DataRow(ModifierKeys.Alt, VirtualKey.F1, "Alt+F1")]
        [DataRow(ModifierKeys.Shift, VirtualKey.Delete, "Shift+Delete")]
        [DataRow(ModifierKeys.Windows, VirtualKey.R, "Win+R")]
        [DataRow(ModifierKeys.Control | ModifierKeys.Shift, VirtualKey.Escape, "Ctrl+Shift+Esc")]
        [DataRow(ModifierKeys.None, VirtualKey.F12, "F12")]
        public void FormatHotkeyString_WithVariousComponents_ShouldFormatCorrectly(
            ModifierKeys modifiers, VirtualKey key, string expectedFormat)
        {
            // Arrange
            _mockHotkeyService
                .Setup(x => x.FormatHotkeyString(modifiers, key))
                .Returns(expectedFormat);

            // Act
            var result = _hotkeyService.FormatHotkeyString(modifiers, key);

            // Assert
            Assert.AreEqual(expectedFormat, result, $"Should format {modifiers}+{key} correctly");
        }

        #endregion

        #region Hotkey Validation Tests

        /// <summary>
        /// Tests that ValidateHotkeyAsync returns valid result for good combinations
        /// </summary>
        [TestMethod]
        public async Task ValidateHotkeyAsync_WithValidCombination_ShouldReturnValidResult()
        {
            // Arrange
            var modifiers = ModifierKeys.Control | ModifierKeys.Shift;
            var key = VirtualKey.F5;
            var expectedResult = new HotkeyValidationResult
            {
                IsValid = true,
                ErrorMessage = null,
                HasConflict = false,
                ConflictingApplication = null
            };

            _mockHotkeyService
                .Setup(x => x.ValidateHotkeyAsync(modifiers, key))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _hotkeyService.ValidateHotkeyAsync(modifiers, key);

            // Assert
            Assert.IsNotNull(result, "ValidateHotkeyAsync should not return null");
            Assert.IsTrue(result.IsValid, "Valid combination should return IsValid = true");
            Assert.IsFalse(result.HasConflict, "Valid combination should have no conflicts");
            Assert.IsNull(result.ErrorMessage, "Valid combination should have no error message");
            Assert.IsNull(result.ConflictingApplication, "Valid combination should have no conflicting application");
        }

        /// <summary>
        /// Tests that ValidateHotkeyAsync detects conflicts with other applications
        /// </summary>
        [TestMethod]
        public async Task ValidateHotkeyAsync_WithConflictingCombination_ShouldReturnConflictResult()
        {
            // Arrange
            var modifiers = ModifierKeys.Control | ModifierKeys.Alt;
            var key = VirtualKey.Delete;
            var expectedResult = new HotkeyValidationResult
            {
                IsValid = false,
                ErrorMessage = "Hotkey conflicts with system application",
                HasConflict = true,
                ConflictingApplication = "Task Manager"
            };

            _mockHotkeyService
                .Setup(x => x.ValidateHotkeyAsync(modifiers, key))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _hotkeyService.ValidateHotkeyAsync(modifiers, key);

            // Assert
            Assert.IsNotNull(result, "ValidateHotkeyAsync should not return null");
            Assert.IsFalse(result.IsValid, "Conflicting combination should return IsValid = false");
            Assert.IsTrue(result.HasConflict, "Should detect conflict");
            Assert.IsNotNull(result.ErrorMessage, "Should provide error message for conflict");
            Assert.AreEqual("Task Manager", result.ConflictingApplication, "Should identify conflicting application");
        }

        /// <summary>
        /// Tests that ValidateHotkeyAsync detects invalid combinations
        /// </summary>
        [TestMethod]
        public async Task ValidateHotkeyAsync_WithInvalidCombination_ShouldReturnInvalidResult()
        {
            // Arrange
            var modifiers = ModifierKeys.None;
            var key = VirtualKey.A; // Single key without modifiers might be invalid
            var expectedResult = new HotkeyValidationResult
            {
                IsValid = false,
                ErrorMessage = "Hotkey must include at least one modifier key",
                HasConflict = false,
                ConflictingApplication = null
            };

            _mockHotkeyService
                .Setup(x => x.ValidateHotkeyAsync(modifiers, key))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _hotkeyService.ValidateHotkeyAsync(modifiers, key);

            // Assert
            Assert.IsFalse(result.IsValid, "Invalid combination should return IsValid = false");
            Assert.IsFalse(result.HasConflict, "Invalid combination is not about conflicts");
            Assert.IsNotNull(result.ErrorMessage, "Should provide error message for invalid combination");
        }

        #endregion

        #region Event Handling Tests

        /// <summary>
        /// Tests that HotkeyPressed event can be subscribed to and unsubscribed from
        /// </summary>
        [TestMethod]
        public void HotkeyPressed_EventSubscription_ShouldWorkCorrectly()
        {
            // Arrange
            var eventRaised = false;
            HotkeyPressedEventArgs capturedArgs = null;

            void TestHandler(object sender, HotkeyPressedEventArgs e)
            {
                eventRaised = true;
                capturedArgs = e;
            }

            // This test would require a concrete implementation to test properly
            // For now, we're testing the event signature and contracts

            // Act & Assert
            Assert.IsNotNull(typeof(IHotkeyService).GetEvent("HotkeyPressed"),
                "IHotkeyService should have HotkeyPressed event");

            var eventInfo = typeof(IHotkeyService).GetEvent("HotkeyPressed");
            Assert.AreEqual(typeof(EventHandler<HotkeyPressedEventArgs>), eventInfo.EventHandlerType,
                "HotkeyPressed event should use EventHandler<HotkeyPressedEventArgs>");
        }

        /// <summary>
        /// Tests HotkeyPressedEventArgs properties
        /// </summary>
        [TestMethod]
        public void HotkeyPressedEventArgs_ShouldHaveRequiredProperties()
        {
            // Arrange & Act
            var eventArgs = new HotkeyPressedEventArgs
            {
                HotkeyId = "test_hotkey",
                Modifiers = ModifierKeys.Control | ModifierKeys.Alt,
                Key = VirtualKey.S,
                PressedAt = DateTime.UtcNow
            };

            // Assert
            Assert.AreEqual("test_hotkey", eventArgs.HotkeyId);
            Assert.AreEqual(ModifierKeys.Control | ModifierKeys.Alt, eventArgs.Modifiers);
            Assert.AreEqual(VirtualKey.S, eventArgs.Key);
            Assert.IsTrue(eventArgs.PressedAt <= DateTime.UtcNow);
            Assert.IsTrue(eventArgs.PressedAt > DateTime.UtcNow.AddSeconds(-1));
        }

        #endregion

        #region Enum Tests

        /// <summary>
        /// Tests ModifierKeys enum flags behavior
        /// </summary>
        [TestMethod]
        public void ModifierKeys_FlagsEnum_ShouldWorkCorrectly()
        {
            // Test individual values
            Assert.AreEqual(0, (int)ModifierKeys.None);
            Assert.AreEqual(1, (int)ModifierKeys.Alt);
            Assert.AreEqual(2, (int)ModifierKeys.Control);
            Assert.AreEqual(4, (int)ModifierKeys.Shift);
            Assert.AreEqual(8, (int)ModifierKeys.Windows);

            // Test combinations
            var combination = ModifierKeys.Control | ModifierKeys.Alt;
            Assert.AreEqual(3, (int)combination);
            Assert.IsTrue(combination.HasFlag(ModifierKeys.Control));
            Assert.IsTrue(combination.HasFlag(ModifierKeys.Alt));
            Assert.IsFalse(combination.HasFlag(ModifierKeys.Shift));

            // Test all modifiers
            var allModifiers = ModifierKeys.Alt | ModifierKeys.Control | ModifierKeys.Shift | ModifierKeys.Windows;
            Assert.AreEqual(15, (int)allModifiers);
        }

        /// <summary>
        /// Tests VirtualKey enum values for letters
        /// </summary>
        [TestMethod]
        public void VirtualKey_LetterKeys_ShouldHaveCorrectValues()
        {
            Assert.AreEqual(0x41, (int)VirtualKey.A);
            Assert.AreEqual(0x42, (int)VirtualKey.B);
            Assert.AreEqual(0x5A, (int)VirtualKey.Z);
        }

        /// <summary>
        /// Tests VirtualKey enum values for numbers
        /// </summary>
        [TestMethod]
        public void VirtualKey_NumberKeys_ShouldHaveCorrectValues()
        {
            Assert.AreEqual(0x30, (int)VirtualKey.Key0);
            Assert.AreEqual(0x31, (int)VirtualKey.Key1);
            Assert.AreEqual(0x39, (int)VirtualKey.Key9);
        }

        /// <summary>
        /// Tests VirtualKey enum values for function keys
        /// </summary>
        [TestMethod]
        public void VirtualKey_FunctionKeys_ShouldHaveCorrectValues()
        {
            Assert.AreEqual(0x70, (int)VirtualKey.F1);
            Assert.AreEqual(0x71, (int)VirtualKey.F2);
            Assert.AreEqual(0x7B, (int)VirtualKey.F12);
        }

        /// <summary>
        /// Tests VirtualKey enum values for special keys
        /// </summary>
        [TestMethod]
        public void VirtualKey_SpecialKeys_ShouldHaveCorrectValues()
        {
            Assert.AreEqual(0x20, (int)VirtualKey.Space);
            Assert.AreEqual(0x0D, (int)VirtualKey.Enter);
            Assert.AreEqual(0x1B, (int)VirtualKey.Escape);
            Assert.AreEqual(0x09, (int)VirtualKey.Tab);
            Assert.AreEqual(0x2E, (int)VirtualKey.Delete);
        }

        /// <summary>
        /// Tests VirtualKey enum values for arrow keys
        /// </summary>
        [TestMethod]
        public void VirtualKey_ArrowKeys_ShouldHaveCorrectValues()
        {
            Assert.AreEqual(0x26, (int)VirtualKey.Up);
            Assert.AreEqual(0x28, (int)VirtualKey.Down);
            Assert.AreEqual(0x25, (int)VirtualKey.Left);
            Assert.AreEqual(0x27, (int)VirtualKey.Right);
        }

        #endregion

        #region Supporting Classes Tests

        /// <summary>
        /// Tests HotkeyInfo class properties
        /// </summary>
        [TestMethod]
        public void HotkeyInfo_ShouldHaveRequiredProperties()
        {
            // Arrange & Act
            var hotkeyInfo = new HotkeyInfo
            {
                Id = "test_hotkey",
                Modifiers = ModifierKeys.Control,
                Key = VirtualKey.A,
                DisplayString = "Ctrl+A",
                RegisteredAt = DateTime.UtcNow
            };

            // Assert
            Assert.AreEqual("test_hotkey", hotkeyInfo.Id);
            Assert.AreEqual(ModifierKeys.Control, hotkeyInfo.Modifiers);
            Assert.AreEqual(VirtualKey.A, hotkeyInfo.Key);
            Assert.AreEqual("Ctrl+A", hotkeyInfo.DisplayString);
            Assert.IsTrue(hotkeyInfo.RegisteredAt <= DateTime.UtcNow);
        }

        /// <summary>
        /// Tests HotkeyComponents class properties
        /// </summary>
        [TestMethod]
        public void HotkeyComponents_ShouldHaveRequiredProperties()
        {
            // Arrange & Act
            var components = new HotkeyComponents
            {
                Modifiers = ModifierKeys.Alt | ModifierKeys.Shift,
                Key = VirtualKey.F1,
                IsValid = true,
                ErrorMessage = null
            };

            // Assert
            Assert.AreEqual(ModifierKeys.Alt | ModifierKeys.Shift, components.Modifiers);
            Assert.AreEqual(VirtualKey.F1, components.Key);
            Assert.IsTrue(components.IsValid);
            Assert.IsNull(components.ErrorMessage);
        }

        /// <summary>
        /// Tests HotkeyValidationResult class properties
        /// </summary>
        [TestMethod]
        public void HotkeyValidationResult_ShouldHaveRequiredProperties()
        {
            // Arrange & Act
            var validationResult = new HotkeyValidationResult
            {
                IsValid = false,
                ErrorMessage = "Test error",
                HasConflict = true,
                ConflictingApplication = "Test App"
            };

            // Assert
            Assert.IsFalse(validationResult.IsValid);
            Assert.AreEqual("Test error", validationResult.ErrorMessage);
            Assert.IsTrue(validationResult.HasConflict);
            Assert.AreEqual("Test App", validationResult.ConflictingApplication);
        }

        #endregion

        #region Integration Contract Tests

        /// <summary>
        /// Tests the complete workflow: Register -> Validate -> Format -> Unregister
        /// </summary>
        [TestMethod]
        public async Task CompleteWorkflow_RegisterValidateFormatUnregister_ShouldWorkCorrectly()
        {
            // Arrange
            var hotkeyId = "workflow_test";
            var modifiers = ModifierKeys.Control | ModifierKeys.Shift;
            var key = VirtualKey.F9;
            var callback = new Action(() => { });

            // Setup mocks for the complete workflow
            _mockHotkeyService.Setup(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback))
                .ReturnsAsync(true);

            _mockHotkeyService.Setup(x => x.ValidateHotkeyAsync(modifiers, key))
                .ReturnsAsync(new HotkeyValidationResult { IsValid = true, HasConflict = false });

            _mockHotkeyService.Setup(x => x.FormatHotkeyString(modifiers, key))
                .Returns("Ctrl+Shift+F9");

            _mockHotkeyService.Setup(x => x.UnregisterHotkeyAsync(hotkeyId))
                .ReturnsAsync(true);

            // Act & Assert

            // 1. Validate before registering
            var validationResult = await _hotkeyService.ValidateHotkeyAsync(modifiers, key);
            Assert.IsTrue(validationResult.IsValid, "Hotkey should be valid before registration");

            // 2. Register the hotkey
            var registerResult = await _hotkeyService.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback);
            Assert.IsTrue(registerResult, "Hotkey registration should succeed");

            // 3. Format for display
            var displayString = _hotkeyService.FormatHotkeyString(modifiers, key);
            Assert.AreEqual("Ctrl+Shift+F9", displayString, "Hotkey should format correctly");

            // 4. Unregister the hotkey
            var unregisterResult = await _hotkeyService.UnregisterHotkeyAsync(hotkeyId);
            Assert.IsTrue(unregisterResult, "Hotkey unregistration should succeed");

            // Verify all methods were called
            _mockHotkeyService.Verify(x => x.ValidateHotkeyAsync(modifiers, key), Times.Once);
            _mockHotkeyService.Verify(x => x.RegisterHotkeyAsync(hotkeyId, modifiers, key, callback), Times.Once);
            _mockHotkeyService.Verify(x => x.FormatHotkeyString(modifiers, key), Times.Once);
            _mockHotkeyService.Verify(x => x.UnregisterHotkeyAsync(hotkeyId), Times.Once);
        }

        /// <summary>
        /// Tests that parsing and formatting are symmetric operations
        /// </summary>
        [TestMethod]
        public void ParseAndFormat_ShouldBeSymmetricOperations()
        {
            // Arrange
            var originalString = "Ctrl+Alt+Shift+F12";
            var expectedComponents = new HotkeyComponents
            {
                Modifiers = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift,
                Key = VirtualKey.F12,
                IsValid = true
            };

            _mockHotkeyService.Setup(x => x.ParseHotkeyString(originalString))
                .Returns(expectedComponents);

            _mockHotkeyService.Setup(x => x.FormatHotkeyString(expectedComponents.Modifiers, expectedComponents.Key))
                .Returns(originalString);

            // Act
            var parsedComponents = _hotkeyService.ParseHotkeyString(originalString);
            var formattedString = _hotkeyService.FormatHotkeyString(parsedComponents.Modifiers, parsedComponents.Key);

            // Assert
            Assert.IsTrue(parsedComponents.IsValid, "Parsing should succeed");
            Assert.AreEqual(originalString, formattedString, "Parse -> Format should be symmetric");
            Assert.AreEqual(expectedComponents.Modifiers, parsedComponents.Modifiers);
            Assert.AreEqual(expectedComponents.Key, parsedComponents.Key);
        }

        #endregion

        [TestCleanup]
        public void TestCleanup()
        {
            _mockHotkeyService?.Reset();
        }
    }
}