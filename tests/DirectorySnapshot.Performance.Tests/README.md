# DirectorySnapshot Performance Testing Suite

A comprehensive performance testing and monitoring system for the DirectorySnapshot application, featuring benchmarking, load testing, memory analysis, regression detection, and automated reporting.

## 🚀 Features

### 📊 Benchmark Testing
- **BenchmarkDotNet Integration**: Precise performance measurements with statistical analysis
- **Snapshot Creation Benchmarks**: Test performance across different file volumes and structures
- **File Operation Benchmarks**: Measure copy, restore, and checksum calculation performance
- **Startup Performance Testing**: Analyze application cold and warm start times
- **UI Responsiveness Testing**: Measure UI thread performance and blocking operations

### 🔄 Load Testing & Stress Testing
- **NBomber Integration**: Comprehensive load testing scenarios
- **Concurrent User Simulation**: Test system behavior under various load conditions
- **Stress Testing**: Find system breaking points and capacity limits
- **Sustained Load Testing**: Long-running tests to detect performance degradation
- **Mixed Operation Scenarios**: Real-world usage pattern simulation

### 🧠 Memory Analysis
- **Memory Leak Detection**: Automated detection of memory leaks and growth trends
- **Memory Usage Profiling**: Track memory allocation patterns and GC pressure
- **Object Reference Analysis**: Analyze object lifecycles and retention issues
- **Memory Stress Testing**: Test behavior under memory pressure conditions

### 📈 Performance Monitoring
- **Real-time Metrics Collection**: Continuous performance monitoring
- **Custom Performance Counters**: Track application-specific metrics
- **Alerting System**: Configurable alerts for performance thresholds
- **Dashboard Generation**: Real-time performance dashboards

### 🔍 Regression Analysis
- **Baseline Tracking**: Maintain performance baselines across versions
- **Automated Regression Detection**: Detect performance regressions automatically
- **Trend Analysis**: Track performance trends over time
- **Historical Data Export**: Export performance data for analysis

### 📊 Reporting & Visualization
- **Comprehensive Reports**: HTML reports with charts and analysis
- **Performance Dashboards**: Real-time monitoring dashboards
- **Multiple Export Formats**: JSON, CSV, and chart exports
- **Optimization Recommendations**: AI-powered performance optimization suggestions

## 🏗️ Project Structure

```
DirectorySnapshot.Performance.Tests/
├── Benchmarks/                          # BenchmarkDotNet test classes
│   ├── SnapshotCreationBenchmarks.cs    # Snapshot creation performance tests
│   ├── FileOperationBenchmarks.cs       # File operation benchmarks
│   ├── StartupPerformanceBenchmarks.cs  # Application startup tests
│   ├── UIResponsivenessBenchmarks.cs    # UI performance tests
│   └── LargeDataVolumeBenchmarks.cs     # Large dataset performance tests
├── LoadTests/                           # NBomber load testing
│   ├── SnapshotLoadTests.cs            # Load testing scenarios
│   └── LoadTestModels.cs               # Load test data models
├── MemoryTests/                         # Memory analysis and leak detection
│   ├── MemoryUsageAnalyzer.cs          # Memory usage analysis
│   ├── MemoryLeakDetector.cs           # Memory leak detection
│   ├── MemoryModels.cs                 # Memory analysis models
│   └── MemoryLeakModels.cs             # Memory leak detection models
├── Infrastructure/                      # Core testing infrastructure
│   ├── PerformanceTestConfiguration.cs # BenchmarkDotNet configuration
│   ├── TestDataGenerator.cs           # Test data generation utilities
│   ├── PerformanceRegressionTracker.cs # Regression analysis
│   └── RegressionModels.cs             # Regression analysis models
├── Reports/                            # Reporting and visualization
│   ├── PerformanceReportGenerator.cs   # Report generation
│   ├── PerformanceOptimizationRecommendationEngine.cs # AI recommendations
│   └── ReportModels.cs                 # Report data models
├── Utilities/                          # Monitoring and utilities
│   ├── PerformanceMonitoringService.cs # Real-time monitoring
│   └── MonitoringModels.cs             # Monitoring data models
└── Examples/                           # Usage examples and tutorials
    └── PerformanceTestingExamples.cs   # Comprehensive examples
```

## 🚀 Quick Start

### 1. Running Benchmark Tests

```csharp
// Run snapshot creation benchmarks
BenchmarkRunner.Run<SnapshotCreationBenchmarks>();

// Run file operation benchmarks
BenchmarkRunner.Run<FileOperationBenchmarks>();

// Run with custom configuration
var config = PerformanceTestConfiguration.CreateDevelopmentConfig();
BenchmarkRunner.Run<SnapshotCreationBenchmarks>(config);
```

### 2. Load Testing

```csharp
var loadTests = new SnapshotLoadTests();

// Run comprehensive load test suite
await loadTests.RunSnapshotLoadTestSuiteAsync(
    duration: TimeSpan.FromMinutes(10),
    concurrentUsers: 20
);

// Run stress test to find breaking point
var stressResults = await loadTests.RunSnapshotStressTestAsync(
    maxConcurrentUsers: 100
);
```

### 3. Memory Leak Detection

```csharp
using var detector = new MemoryLeakDetector();

var result = await detector.TestForMemoryLeaksAsync(
    operation: async () => {
        // Your operation to test
        await SomeOperation();
    },
    operationName: "MyOperation",
    iterations: 100
);

if (result.MemoryLeakDetected)
{
    Console.WriteLine($"Memory leak detected! Confidence: {result.LeakConfidence}%");
}
```

### 4. Performance Monitoring

```csharp
using var monitor = new PerformanceMonitoringService();

// Configure alerts
monitor.ConfigureAlert(new AlertRule
{
    MetricName = "response_time",
    Condition = AlertCondition.GreaterThan,
    Threshold = 1000, // 1 second
    Severity = AlertSeverity.Warning
});

// Monitor operations
using var operation = monitor.StartOperation("SnapshotCreation");
// ... perform operation ...
operation.Complete(success: true);
```

### 5. Regression Analysis

```csharp
var tracker = new PerformanceRegressionTracker("./baselines");

// Record baseline
await tracker.RecordBaselineAsync("MyTest", new PerformanceMetrics
{
    ExecutionTimeMs = 250.0,
    MemoryUsageBytes = 50_000_000,
    CpuUsagePercent = 15.0
});

// Check for regressions
var regression = await tracker.AnalyzeRegressionAsync("MyTest", currentMetrics);
if (regression.HasRegression)
{
    Console.WriteLine("Performance regression detected!");
}
```

### 6. Generate Reports

```csharp
var reportGenerator = new PerformanceReportGenerator();

var reportData = new PerformanceReportData
{
    BenchmarkResults = benchmarkResults,
    LoadTestResults = loadTestResults,
    MemoryAnalysis = memoryAnalysis
};

// Generate comprehensive report
var reportPath = await reportGenerator.GenerateComprehensiveReportAsync(
    reportData,
    outputDirectory: "./reports"
);

// Generate real-time dashboard
await reportGenerator.GeneratePerformanceDashboardAsync(
    reportData,
    "./dashboard.html"
);
```

## 📋 Configuration Options

### BenchmarkDotNet Configuration

```csharp
// Development configuration (fast feedback)
var devConfig = PerformanceTestConfiguration.CreateDevelopmentConfig();

// CI/CD configuration (balanced)
var ciConfig = PerformanceTestConfiguration.CreateContinuousIntegrationConfig();

// Production analysis (comprehensive)
var prodConfig = PerformanceTestConfiguration.CreateProductionAnalysisConfig();
```

### Load Testing Configuration

```csharp
var loadConfig = new LoadTestConfiguration
{
    ConcurrentUsers = 50,
    Duration = TimeSpan.FromMinutes(15),
    RampUpTime = TimeSpan.FromMinutes(2),
    MaxErrorRate = 0.05, // 5%
    MaxAverageResponseTime = 2000 // 2 seconds
};
```

### Memory Analysis Configuration

```csharp
var memoryConfig = new MemoryLeakDetectionConfig
{
    MemoryLeakThresholdPercent = 10.0,
    CheckpointInterval = 10,
    DelayBetweenIterations = TimeSpan.FromMilliseconds(100),
    EnableContinuousMonitoring = true
};
```

### Monitoring Configuration

```csharp
var monitoringConfig = new PerformanceMonitoringConfiguration
{
    EnableRealTimeMonitoring = true,
    MonitoringInterval = TimeSpan.FromSeconds(10),
    MaxMetricValues = 1000,
    EnableMetricExport = true
};
```

## 🎯 Test Scenarios

### Benchmark Categories

1. **FileCount**: Test performance with varying numbers of files (100, 1K, 10K, 100K)
2. **FileSize**: Test with different file sizes (1KB, 10KB, 100KB, 1MB, 10MB)
3. **Structure**: Test different directory structures (deep nesting vs. wide)
4. **Mixed**: Real-world mixed content scenarios
5. **Concurrency**: Parallel operations and thread safety
6. **Memory**: Memory usage and allocation patterns

### Load Test Scenarios

1. **SnapshotCreation**: Concurrent snapshot creation operations
2. **SnapshotRetrieval**: Retrieving and listing snapshots
3. **SnapshotDeletion**: Deletion operations under load
4. **MixedOperations**: Realistic usage patterns
5. **StressTest**: Finding system limits
6. **SustainedLoad**: Long-running stability testing

### Memory Test Scenarios

1. **LeakDetection**: Detect memory leaks in operations
2. **StressTest**: Memory behavior under pressure
3. **ObjectAnalysis**: Object lifecycle and retention
4. **GCPressure**: Garbage collection impact analysis

## 📊 Performance Metrics

### Core Metrics

- **Execution Time**: Mean, median, P95, P99 response times
- **Throughput**: Operations per second, requests per second
- **Memory Usage**: Working set, managed memory, allocations
- **CPU Usage**: Processor utilization during operations
- **Error Rate**: Percentage of failed operations
- **Concurrency**: Thread usage and contention

### Memory Metrics

- **Memory Growth**: Trend analysis of memory usage over time
- **GC Pressure**: Frequency and impact of garbage collections
- **Object Retention**: Analysis of object lifecycles
- **Memory Leaks**: Detection of memory that's not being released

### System Metrics

- **System Health**: Overall performance health status
- **Resource Utilization**: CPU, memory, disk, network usage
- **Thread Pool**: Thread pool usage and efficiency
- **Handle Count**: System resource handle usage

## 🔧 Advanced Features

### Custom Metrics

```csharp
// Record custom metrics
monitor.RecordMetric("custom_metric", value, new Dictionary<string, string>
{
    ["category"] = "business",
    ["operation"] = "important_task"
});
```

### Alert Rules

```csharp
// Configure custom alert rules
monitor.ConfigureAlert(new AlertRule
{
    MetricName = "memory_usage",
    Condition = AlertCondition.GreaterThan,
    Threshold = 1_000_000_000, // 1GB
    Severity = AlertSeverity.Critical,
    Message = "High memory usage detected",
    CooldownPeriod = TimeSpan.FromMinutes(5)
});
```

### Test Data Generation

```csharp
// Generate large test datasets
var testDir = TestDataGenerator.CreateTestDirectory(
    rootPath: "./test-data",
    fileCount: 10000,
    directoryDepth: 5,
    avgFileSize: 10240 // 10KB
);

// Generate complex scenarios
var complexDir = TestDataGenerator.CreateComplexStructure(
    rootPath: "./complex-data",
    scenario: ComplexityScenario.ManySmallFiles
);
```

### Performance Optimization Recommendations

The system automatically analyzes performance data and generates actionable optimization recommendations:

```csharp
var recommendationEngine = new PerformanceOptimizationRecommendationEngine();
var recommendations = await recommendationEngine.GenerateRecommendationsAsync(reportData);

foreach (var recommendation in recommendations)
{
    Console.WriteLine($"{recommendation.Priority}: {recommendation.Title}");
    Console.WriteLine($"Impact: {recommendation.ExpectedImpact}");
}
```

## 🚀 CI/CD Integration

### Running in Build Pipeline

```yaml
# GitHub Actions example
- name: Run Performance Tests
  run: |
    dotnet test tests/DirectorySnapshot.Performance.Tests/DirectorySnapshot.Performance.Tests.csproj --configuration Release --logger trx --results-directory TestResults

- name: Generate Performance Report
  run: |
    dotnet run --project tests/DirectorySnapshot.Performance.Tests/DirectorySnapshot.Performance.Tests.csproj -- --generate-report --output ./performance-reports
```

### Performance Gates

Configure performance gates to prevent regressions:

```csharp
var gates = new PerformanceGates
{
    MaxResponseTime = TimeSpan.FromSeconds(2),
    MinThroughput = 50, // ops/sec
    MaxErrorRate = 0.01, // 1%
    MaxMemoryUsage = 500_000_000 // 500MB
};

var passed = gates.Evaluate(testResults);
if (!passed)
{
    throw new Exception("Performance gates failed!");
}
```

## 📈 Best Practices

### 1. Test Environment

- Use dedicated test environments that mirror production
- Ensure consistent hardware and software configurations
- Minimize background processes during testing
- Use fixed seeds for reproducible results

### 2. Test Data

- Use realistic data volumes and structures
- Test with both synthetic and production-like data
- Include edge cases (empty directories, very large files)
- Test with various file types and content

### 3. Baseline Management

- Establish baselines early in development
- Update baselines when making intentional performance changes
- Track baselines across different environments
- Document baseline changes and reasons

### 4. Continuous Monitoring

- Run performance tests regularly
- Monitor key metrics in production
- Set up alerts for performance degradation
- Review performance trends during planning

### 5. Analysis and Optimization

- Focus on user-impacting scenarios first
- Use profiling tools to identify bottlenecks
- Implement optimizations incrementally
- Validate optimizations with measurements

## 🔗 Dependencies

- **BenchmarkDotNet**: Precise performance benchmarking
- **NBomber**: Load testing and stress testing
- **JetBrains.dotMemoryUnit**: Memory profiling and leak detection
- **ScottPlot**: Chart generation for reports
- **CsvHelper**: Data export and import
- **System.Diagnostics.PerformanceCounter**: System metrics
- **Bogus**: Test data generation

## 📄 License

This performance testing suite is part of the DirectorySnapshot project and follows the same licensing terms.

## 🤝 Contributing

When contributing to the performance testing suite:

1. Add appropriate benchmarks for new features
2. Update baselines when making performance changes
3. Include performance tests in code reviews
4. Document performance implications of changes
5. Follow the established testing patterns and conventions

---

For more detailed examples and advanced usage scenarios, see the `Examples/PerformanceTestingExamples.cs` file.