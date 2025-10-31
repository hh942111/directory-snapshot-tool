namespace DirectorySnapshot.Core.Tests;

/// <summary>
/// Base class for all Core module tests
/// </summary>
[TestClass]
public abstract class CoreTestBase
{
    public TestContext? TestContext { get; set; }

    [TestInitialize]
    public virtual void TestInitialize()
    {
        // Common setup for Core tests
    }

    [TestCleanup]
    public virtual void TestCleanup()
    {
        // Common cleanup for Core tests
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
public class CoreModuleTests : CoreTestBase
{
    [TestMethod]
    public void Core_SampleTest_ShouldPass()
    {
        // Arrange
        LogTestMessage("Starting Core sample test");

        // Act
        var result = true;

        // Assert
        Assert.IsTrue(result, "Sample test should pass");
        LogTestMessage("Core sample test completed");
    }
}