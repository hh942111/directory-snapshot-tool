namespace DirectorySnapshot.Hotkeys.Tests;

/// <summary>
/// Base class for all Hotkeys module tests
/// </summary>
[TestClass]
public abstract class HotkeysTestBase
{
    public TestContext? TestContext { get; set; }

    [TestInitialize]
    public virtual void TestInitialize()
    {
        // Common setup for Hotkeys tests
    }

    [TestCleanup]
    public virtual void TestCleanup()
    {
        // Common cleanup for Hotkeys tests
    }

    protected virtual void LogTestMessage(string message)
    {
        TestContext?.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
    }
}

/// <summary>
/// Sample test class demonstrating the base test usage
/// </summary>
[TestClass]
public class HotkeysModuleTests : HotkeysTestBase
{
    [TestMethod]
    public void Hotkeys_SampleTest_ShouldPass()
    {
        // Arrange
        LogTestMessage("Starting Hotkeys sample test");

        // Act
        var result = true;

        // Assert
        Assert.IsTrue(result, "Sample test should pass");
        LogTestMessage("Hotkeys sample test completed");
    }
}