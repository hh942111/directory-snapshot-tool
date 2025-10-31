namespace DirectorySnapshot.Infrastructure.Tests;

/// <summary>
/// Base class for all Infrastructure module tests
/// </summary>
[TestClass]
public abstract class InfrastructureTestBase
{
    public TestContext? TestContext { get; set; }

    [TestInitialize]
    public virtual void TestInitialize()
    {
        // Common setup for Infrastructure tests
    }

    [TestCleanup]
    public virtual void TestCleanup()
    {
        // Common cleanup for Infrastructure tests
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
public class InfrastructureModuleTests : InfrastructureTestBase
{
    [TestMethod]
    public void Infrastructure_SampleTest_ShouldPass()
    {
        // Arrange
        LogTestMessage("Starting Infrastructure sample test");

        // Act
        var result = true;

        // Assert
        Assert.IsTrue(result, "Sample test should pass");
        LogTestMessage("Infrastructure sample test completed");
    }
}