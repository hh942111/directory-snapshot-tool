namespace DirectorySnapshot.App.Tests;

/// <summary>
/// Base class for all App module tests
/// </summary>
[TestClass]
public abstract class AppTestBase
{
    public TestContext? TestContext { get; set; }

    [TestInitialize]
    public virtual void TestInitialize()
    {
        // Common setup for App tests
    }

    [TestCleanup]
    public virtual void TestCleanup()
    {
        // Common cleanup for App tests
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
public class AppModuleTests : AppTestBase
{
    [TestMethod]
    public void App_SampleTest_ShouldPass()
    {
        // Arrange
        LogTestMessage("Starting App sample test");

        // Act
        var result = true;

        // Assert
        Assert.IsTrue(result, "Sample test should pass");
        LogTestMessage("App sample test completed");
    }
}