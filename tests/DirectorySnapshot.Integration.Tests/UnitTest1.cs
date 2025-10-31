namespace DirectorySnapshot.Integration.Tests;

/// <summary>
/// Base class for all Integration tests
/// </summary>
[TestClass]
public abstract class IntegrationTestBase
{
    public TestContext? TestContext { get; set; }

    [TestInitialize]
    public virtual void TestInitialize()
    {
        // Common setup for Integration tests
    }

    [TestCleanup]
    public virtual void TestCleanup()
    {
        // Common cleanup for Integration tests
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
public class IntegrationModuleTests : IntegrationTestBase
{
    [TestMethod]
    public void Integration_SampleTest_ShouldPass()
    {
        // Arrange
        LogTestMessage("Starting Integration sample test");

        // Act
        var result = true;

        // Assert
        Assert.IsTrue(result, "Sample test should pass");
        LogTestMessage("Integration sample test completed");
    }
}