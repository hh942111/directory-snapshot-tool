using System.Text;
using System.Text.Json;
using CsvHelper;
using ScottPlot;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using DirectorySnapshot.Performance.Tests.LoadTests;
using DirectorySnapshot.Performance.Tests.MemoryTests;
using System.Globalization;

namespace DirectorySnapshot.Performance.Tests.Reports;

/// <summary>
/// Generates comprehensive performance reports with charts, analysis, and recommendations.
/// </summary>
public class PerformanceReportGenerator
{
    private readonly ILogger _logger;
    private readonly PerformanceOptimizationRecommendationEngine _recommendationEngine;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceReportGenerator"/> class.
    /// </summary>
    /// <param name="logger">Logger for report generation operations.</param>
    public PerformanceReportGenerator(ILogger? logger = null)
    {
        _logger = logger ?? new LoggerFactory().CreateLogger<PerformanceReportGenerator>();
        _recommendationEngine = new PerformanceOptimizationRecommendationEngine(_logger);
    }

    /// <summary>
    /// Generates a comprehensive performance report from various test results.
    /// </summary>
    /// <param name="reportData">Data to include in the report.</param>
    /// <param name="outputDirectory">Directory where to save the report and assets.</param>
    /// <returns>Path to the generated report.</returns>
    public async Task<string> GenerateComprehensiveReportAsync(PerformanceReportData reportData, string outputDirectory)
    {
        _logger.LogInformation("Generating comprehensive performance report in {OutputDirectory}", outputDirectory);

        Directory.CreateDirectory(outputDirectory);
        var chartsDirectory = Path.Combine(outputDirectory, "charts");
        Directory.CreateDirectory(chartsDirectory);

        var reportPath = Path.Combine(outputDirectory, "performance_report.html");
        var htmlReport = new StringBuilder();

        // Generate HTML report structure
        htmlReport.AppendLine(GetHtmlHeader());
        htmlReport.AppendLine("<body>");
        htmlReport.AppendLine("<div class='container'>");

        // Report header
        htmlReport.AppendLine(GenerateReportHeader(reportData));

        // Executive summary
        htmlReport.AppendLine(await GenerateExecutiveSummaryAsync(reportData));

        // Benchmark results
        if (reportData.BenchmarkResults.Count > 0)
        {
            htmlReport.AppendLine(await GenerateBenchmarkSectionAsync(reportData.BenchmarkResults, chartsDirectory));
        }

        // Load test results
        if (reportData.LoadTestResults != null)
        {
            htmlReport.AppendLine(await GenerateLoadTestSectionAsync(reportData.LoadTestResults, chartsDirectory));
        }

        // Memory analysis
        if (reportData.MemoryAnalysis != null)
        {
            htmlReport.AppendLine(await GenerateMemoryAnalysisSectionAsync(reportData.MemoryAnalysis, chartsDirectory));
        }

        // Performance trends
        if (reportData.TrendAnalysis.Count > 0)
        {
            htmlReport.AppendLine(await GeneratePerformanceTrendsSectionAsync(reportData.TrendAnalysis, chartsDirectory));
        }

        // Regression analysis
        if (reportData.RegressionAnalysis.Count > 0)
        {
            htmlReport.AppendLine(GenerateRegressionAnalysisSection(reportData.RegressionAnalysis));
        }

        // Recommendations
        htmlReport.AppendLine(await GenerateRecommendationsSectionAsync(reportData));

        // Appendix with raw data
        htmlReport.AppendLine(await GenerateAppendixAsync(reportData, outputDirectory));

        htmlReport.AppendLine("</div>");
        htmlReport.AppendLine(GetHtmlFooter());
        htmlReport.AppendLine("</body>");
        htmlReport.AppendLine("</html>");

        await File.WriteAllTextAsync(reportPath, htmlReport.ToString());

        // Generate additional formats
        await GenerateCsvExportsAsync(reportData, outputDirectory);
        await GenerateJsonExportAsync(reportData, outputDirectory);

        _logger.LogInformation("Performance report generated: {ReportPath}", reportPath);
        return reportPath;
    }

    /// <summary>
    /// Generates a lightweight dashboard for real-time performance monitoring.
    /// </summary>
    /// <param name="reportData">Current performance data.</param>
    /// <param name="outputPath">Path where to save the dashboard.</param>
    /// <returns>Task representing the dashboard generation.</returns>
    public async Task GeneratePerformanceDashboardAsync(PerformanceReportData reportData, string outputPath)
    {
        _logger.LogInformation("Generating performance dashboard: {OutputPath}", outputPath);

        var dashboardHtml = new StringBuilder();
        dashboardHtml.AppendLine(GetDashboardHtmlHeader());
        dashboardHtml.AppendLine("<body>");
        dashboardHtml.AppendLine("<div class='dashboard-container'>");

        // Dashboard header
        dashboardHtml.AppendLine($"<h1>DirectorySnapshot Performance Dashboard</h1>");
        dashboardHtml.AppendLine($"<p class='timestamp'>Last Updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>");

        // Key metrics cards
        dashboardHtml.AppendLine(GenerateMetricsCards(reportData));

        // Real-time charts
        dashboardHtml.AppendLine(GenerateRealTimeCharts(reportData));

        // Status indicators
        dashboardHtml.AppendLine(GenerateStatusIndicators(reportData));

        // Quick recommendations
        dashboardHtml.AppendLine(GenerateQuickRecommendations(reportData));

        dashboardHtml.AppendLine("</div>");
        dashboardHtml.AppendLine(GetDashboardHtmlFooter());
        dashboardHtml.AppendLine("</body>");
        dashboardHtml.AppendLine("</html>");

        await File.WriteAllTextAsync(outputPath, dashboardHtml.ToString());
        _logger.LogInformation("Performance dashboard generated: {OutputPath}", outputPath);
    }

    /// <summary>
    /// Generates performance charts and saves them as image files.
    /// </summary>
    /// <param name="reportData">Data to visualize.</param>
    /// <param name="outputDirectory">Directory where to save the charts.</param>
    /// <returns>Dictionary mapping chart names to file paths.</returns>
    public async Task<Dictionary<string, string>> GeneratePerformanceChartsAsync(PerformanceReportData reportData, string outputDirectory)
    {
        _logger.LogInformation("Generating performance charts in {OutputDirectory}", outputDirectory);

        Directory.CreateDirectory(outputDirectory);
        var chartPaths = new Dictionary<string, string>();

        // Benchmark performance chart
        if (reportData.BenchmarkResults.Count > 0)
        {
            var benchmarkChart = await GenerateBenchmarkPerformanceChartAsync(reportData.BenchmarkResults);
            var benchmarkPath = Path.Combine(outputDirectory, "benchmark_performance.png");
            benchmarkChart.SavePng(benchmarkPath, 800, 600);
            chartPaths["BenchmarkPerformance"] = benchmarkPath;
        }

        // Memory usage over time chart
        if (reportData.MemoryAnalysis != null)
        {
            var memoryChart = await GenerateMemoryUsageChartAsync(reportData.MemoryAnalysis);
            var memoryPath = Path.Combine(outputDirectory, "memory_usage.png");
            memoryChart.SavePng(memoryPath, 800, 600);
            chartPaths["MemoryUsage"] = memoryPath;
        }

        // Load test results chart
        if (reportData.LoadTestResults != null)
        {
            var loadTestChart = await GenerateLoadTestChartAsync(reportData.LoadTestResults);
            var loadTestPath = Path.Combine(outputDirectory, "load_test_results.png");
            loadTestChart.SavePng(loadTestPath, 800, 600);
            chartPaths["LoadTestResults"] = loadTestPath;
        }

        // Performance trends chart
        if (reportData.TrendAnalysis.Count > 0)
        {
            var trendsChart = await GeneratePerformanceTrendsChartAsync(reportData.TrendAnalysis);
            var trendsPath = Path.Combine(outputDirectory, "performance_trends.png");
            trendsChart.SavePng(trendsPath, 800, 600);
            chartPaths["PerformanceTrends"] = trendsPath;
        }

        _logger.LogInformation("Generated {ChartCount} performance charts", chartPaths.Count);
        return chartPaths;
    }

    private static string GetHtmlHeader()
    {
        return """
               <!DOCTYPE html>
               <html lang="en">
               <head>
                   <meta charset="UTF-8">
                   <meta name="viewport" content="width=device-width, initial-scale=1.0">
                   <title>DirectorySnapshot Performance Report</title>
                   <style>
                       body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; margin: 0; background: #f5f5f5; }
                       .container { max-width: 1200px; margin: 0 auto; background: white; padding: 20px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }
                       h1 { color: #2c3e50; border-bottom: 3px solid #3498db; padding-bottom: 10px; }
                       h2 { color: #34495e; margin-top: 30px; }
                       h3 { color: #7f8c8d; }
                       .summary-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 20px; margin: 20px 0; }
                       .metric-card { background: #ecf0f1; padding: 20px; border-radius: 8px; text-align: center; }
                       .metric-value { font-size: 2em; font-weight: bold; color: #2c3e50; }
                       .metric-label { color: #7f8c8d; margin-top: 5px; }
                       .status-good { color: #27ae60; }
                       .status-warning { color: #f39c12; }
                       .status-critical { color: #e74c3c; }
                       table { width: 100%; border-collapse: collapse; margin: 20px 0; }
                       th, td { padding: 12px; text-align: left; border-bottom: 1px solid #ddd; }
                       th { background-color: #3498db; color: white; }
                       .recommendation { background: #d5dbdb; padding: 15px; margin: 10px 0; border-left: 4px solid #3498db; }
                       .chart-container { text-align: center; margin: 20px 0; }
                       .chart-container img { max-width: 100%; height: auto; border: 1px solid #ddd; border-radius: 4px; }
                   </style>
               </head>
               """;
    }

    private static string GetDashboardHtmlHeader()
    {
        return """
               <!DOCTYPE html>
               <html lang="en">
               <head>
                   <meta charset="UTF-8">
                   <meta name="viewport" content="width=device-width, initial-scale=1.0">
                   <title>DirectorySnapshot Performance Dashboard</title>
                   <style>
                       body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; margin: 0; background: #1a1a1a; color: #ffffff; }
                       .dashboard-container { max-width: 1400px; margin: 0 auto; padding: 20px; }
                       h1 { color: #00d4aa; text-align: center; }
                       .timestamp { text-align: center; color: #cccccc; }
                       .metrics-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; margin: 30px 0; }
                       .metric-card { background: #2a2a2a; padding: 20px; border-radius: 8px; text-align: center; border: 1px solid #444; }
                       .metric-value { font-size: 2.5em; font-weight: bold; }
                       .metric-label { color: #cccccc; margin-top: 5px; }
                       .status-good { color: #00d4aa; }
                       .status-warning { color: #ff9500; }
                       .status-critical { color: #ff3b30; }
                       .chart-section { background: #2a2a2a; padding: 20px; margin: 20px 0; border-radius: 8px; }
                       .status-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(250px, 1fr)); gap: 15px; }
                       .status-indicator { background: #2a2a2a; padding: 15px; border-radius: 8px; border-left: 4px solid; }
                       .status-indicator.good { border-left-color: #00d4aa; }
                       .status-indicator.warning { border-left-color: #ff9500; }
                       .status-indicator.critical { border-left-color: #ff3b30; }
                   </style>
                   <script>
                       function refreshDashboard() {
                           location.reload();
                       }
                       setInterval(refreshDashboard, 30000); // Refresh every 30 seconds
                   </script>
               </head>
               """;
    }

    private static string GetHtmlFooter()
    {
        return """
               <footer style="margin-top: 40px; padding-top: 20px; border-top: 1px solid #ddd; text-align: center; color: #7f8c8d;">
                   <p>Generated by DirectorySnapshot Performance Testing Suite</p>
                   <p>Report generated on: """ + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + """ UTC</p>
               </footer>
               """;
    }

    private static string GetDashboardHtmlFooter()
    {
        return """
               <footer style="margin-top: 40px; padding-top: 20px; border-top: 1px solid #444; text-align: center; color: #cccccc;">
                   <p>DirectorySnapshot Performance Dashboard - Auto-refresh every 30 seconds</p>
               </footer>
               """;
    }

    private static string GenerateReportHeader(PerformanceReportData reportData)
    {
        return $"""
                <header>
                    <h1>DirectorySnapshot Performance Analysis Report</h1>
                    <div class="summary-grid">
                        <div class="metric-card">
                            <div class="metric-value">{reportData.BenchmarkResults.Count}</div>
                            <div class="metric-label">Benchmark Tests</div>
                        </div>
                        <div class="metric-card">
                            <div class="metric-value">{(reportData.LoadTestResults?.Duration.TotalMinutes ?? 0):F1}m</div>
                            <div class="metric-label">Load Test Duration</div>
                        </div>
                        <div class="metric-card">
                            <div class="metric-value">{reportData.TrendAnalysis.Count}</div>
                            <div class="metric-label">Trend Analyses</div>
                        </div>
                        <div class="metric-card">
                            <div class="metric-value">{reportData.RegressionAnalysis.Count}</div>
                            <div class="metric-label">Regression Tests</div>
                        </div>
                    </div>
                </header>
                """;
    }

    private async Task<string> GenerateExecutiveSummaryAsync(PerformanceReportData reportData)
    {
        var recommendations = await _recommendationEngine.GenerateRecommendationsAsync(reportData);
        var overallHealth = DetermineOverallHealth(reportData);

        var healthClass = overallHealth switch
        {
            PerformanceHealth.Good => "status-good",
            PerformanceHealth.Warning => "status-warning",
            PerformanceHealth.Critical => "status-critical",
            _ => "status-good"
        };

        return $"""
                <section>
                    <h2>Executive Summary</h2>
                    <div class="metric-card">
                        <div class="metric-value {healthClass}">
                            {overallHealth}
                        </div>
                        <div class="metric-label">Overall Performance Health</div>
                    </div>

                    <h3>Key Findings</h3>
                    <ul>
                        <li>Executed {reportData.BenchmarkResults.Count} performance benchmarks</li>
                        <li>Load testing completed with {reportData.LoadTestResults?.OverallStatistics.TotalRequests ?? 0:N0} total requests</li>
                        <li>Memory analysis shows {(reportData.MemoryAnalysis?.PotentialMemoryLeaks.Count ?? 0)} potential leak indicators</li>
                        <li>Generated {recommendations.Count} performance optimization recommendations</li>
                    </ul>

                    <h3>Performance Highlights</h3>
                    <ul>
                        {GeneratePerformanceHighlights(reportData)}
                    </ul>
                </section>
                """;
    }

    private static string GeneratePerformanceHighlights(PerformanceReportData reportData)
    {
        var highlights = new List<string>();

        if (reportData.LoadTestResults != null)
        {
            var stats = reportData.LoadTestResults.OverallStatistics;
            highlights.Add($"Average response time: {stats.AverageResponseTime:F1}ms");
            highlights.Add($"95th percentile response time: {stats.P95ResponseTime:F1}ms");
            highlights.Add($"Success rate: {stats.SuccessRate:P1}");
            highlights.Add($"Throughput: {stats.ThroughputRPS:F1} requests/second");
        }

        if (reportData.MemoryAnalysis != null)
        {
            highlights.Add($"Peak memory usage: {reportData.MemoryAnalysis.PeakWorkingSet:N0} bytes");
            highlights.Add($"Memory growth trend: {reportData.MemoryAnalysis.MemoryGrowthTrend:F2}");
        }

        return string.Join("", highlights.Select(h => $"<li>{h}</li>"));
    }

    private async Task<string> GenerateBenchmarkSectionAsync(Dictionary<string, BenchmarkResult> benchmarkResults, string chartsDirectory)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Benchmark Results</h2>");

        // Generate benchmark chart
        var chartPath = await GenerateBenchmarkChartAsync(benchmarkResults, chartsDirectory);
        section.AppendLine($"""
                           <div class="chart-container">
                               <img src="{Path.GetFileName(chartPath)}" alt="Benchmark Results Chart" />
                           </div>
                           """);

        // Generate benchmark table
        section.AppendLine("<table>");
        section.AppendLine("<tr><th>Benchmark</th><th>Mean (ms)</th><th>StdDev (ms)</th><th>Memory (KB)</th><th>Allocations</th></tr>");

        foreach (var (name, result) in benchmarkResults.OrderBy(kvp => kvp.Value.MeanExecutionTime))
        {
            section.AppendLine($"""
                               <tr>
                                   <td>{name}</td>
                                   <td>{result.MeanExecutionTime:F2}</td>
                                   <td>{result.StandardDeviation:F2}</td>
                                   <td>{result.MemoryAllocated / 1024:F1}</td>
                                   <td>{result.AllocationsCount:N0}</td>
                               </tr>
                               """);
        }

        section.AppendLine("</table>");
        section.AppendLine("</section>");

        return section.ToString();
    }

    private async Task<string> GenerateLoadTestSectionAsync(LoadTestSuiteResults loadTestResults, string chartsDirectory)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Load Test Results</h2>");

        var stats = loadTestResults.OverallStatistics;

        section.AppendLine($"""
                           <div class="summary-grid">
                               <div class="metric-card">
                                   <div class="metric-value">{stats.TotalRequests:N0}</div>
                                   <div class="metric-label">Total Requests</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value {(stats.SuccessRate > 0.95 ? "status-good" : stats.SuccessRate > 0.90 ? "status-warning" : "status-critical")}">{stats.SuccessRate:P1}</div>
                                   <div class="metric-label">Success Rate</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value">{stats.AverageResponseTime:F1}ms</div>
                                   <div class="metric-label">Avg Response Time</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value">{stats.ThroughputRPS:F1}</div>
                                   <div class="metric-label">Requests/Second</div>
                               </div>
                           </div>
                           """);

        // Scenario breakdown
        section.AppendLine("<h3>Scenario Breakdown</h3>");
        section.AppendLine("<table>");
        section.AppendLine("<tr><th>Scenario</th><th>Requests</th><th>Success Rate</th><th>Avg Response Time</th><th>Throughput</th></tr>");

        foreach (var (scenario, scenarioStats) in loadTestResults.ScenarioResults)
        {
            section.AppendLine($"""
                               <tr>
                                   <td>{scenario}</td>
                                   <td>{scenarioStats.TotalRequests:N0}</td>
                                   <td class="{(scenarioStats.SuccessRate > 0.95 ? "status-good" : scenarioStats.SuccessRate > 0.90 ? "status-warning" : "status-critical")}">{scenarioStats.SuccessRate:P1}</td>
                                   <td>{scenarioStats.AverageResponseTime:F1}ms</td>
                                   <td>{scenarioStats.ThroughputRPS:F1}/s</td>
                               </tr>
                               """);
        }

        section.AppendLine("</table>");
        section.AppendLine("</section>");

        return section.ToString();
    }

    private async Task<string> GenerateMemoryAnalysisSectionAsync(MemoryAnalysisResult memoryAnalysis, string chartsDirectory)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Memory Analysis</h2>");

        section.AppendLine($"""
                           <div class="summary-grid">
                               <div class="metric-card">
                                   <div class="metric-value">{memoryAnalysis.PeakWorkingSet / (1024 * 1024):F1} MB</div>
                                   <div class="metric-label">Peak Working Set</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value">{memoryAnalysis.PeakManagedMemory / (1024 * 1024):F1} MB</div>
                                   <div class="metric-label">Peak Managed Memory</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value {(memoryAnalysis.MemoryGrowthTrend > 0.1 ? "status-critical" : memoryAnalysis.MemoryGrowthTrend > 0.05 ? "status-warning" : "status-good")}">{memoryAnalysis.MemoryGrowthTrend:F3}</div>
                                   <div class="metric-label">Growth Trend</div>
                               </div>
                               <div class="metric-card">
                                   <div class="metric-value {(memoryAnalysis.PotentialMemoryLeaks.Count > 0 ? "status-warning" : "status-good")}">{memoryAnalysis.PotentialMemoryLeaks.Count}</div>
                                   <div class="metric-label">Potential Leaks</div>
                               </div>
                           </div>
                           """);

        if (memoryAnalysis.PotentialMemoryLeaks.Count > 0)
        {
            section.AppendLine("<h3>Potential Memory Leaks</h3>");
            section.AppendLine("<ul>");
            foreach (var leak in memoryAnalysis.PotentialMemoryLeaks)
            {
                section.AppendLine($"<li>{leak}</li>");
            }
            section.AppendLine("</ul>");
        }

        section.AppendLine("</section>");
        return section.ToString();
    }

    private async Task<string> GeneratePerformanceTrendsSectionAsync(Dictionary<string, PerformanceTrendAnalysis> trendAnalysis, string chartsDirectory)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Performance Trends</h2>");

        foreach (var (testName, trend) in trendAnalysis)
        {
            if (!trend.IsValid) continue;

            section.AppendLine($"<h3>{testName}</h3>");
            section.AppendLine($"""
                               <div class="summary-grid">
                                   <div class="metric-card">
                                       <div class="metric-value">{trend.DataPoints}</div>
                                       <div class="metric-label">Data Points</div>
                                   </div>
                                   <div class="metric-card">
                                       <div class="metric-value">{trend.TimeSpan.TotalDays:F0} days</div>
                                       <div class="metric-label">Time Span</div>
                                   </div>
                                   <div class="metric-card">
                                       <div class="metric-value {(trend.ExecutionTimeTrend > 1 ? "status-critical" : trend.ExecutionTimeTrend > 0.5 ? "status-warning" : "status-good")}">{trend.ExecutionTimeTrend:F2}</div>
                                       <div class="metric-label">Execution Time Trend</div>
                                   </div>
                                   <div class="metric-card">
                                       <div class="metric-value {(trend.MemoryUsageTrend > 100000 ? "status-critical" : trend.MemoryUsageTrend > 50000 ? "status-warning" : "status-good")}">{trend.MemoryUsageTrend:F0}</div>
                                       <div class="metric-label">Memory Usage Trend</div>
                                   </div>
                               </div>
                               """);
        }

        section.AppendLine("</section>");
        return section.ToString();
    }

    private static string GenerateRegressionAnalysisSection(Dictionary<string, RegressionAnalysisResult> regressionAnalysis)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Regression Analysis</h2>");

        foreach (var (testName, regression) in regressionAnalysis)
        {
            var statusClass = regression.HasRegression ? "status-critical" : "status-good";

            section.AppendLine($"""
                               <div class="metric-card">
                                   <h3>{testName}</h3>
                                   <div class="metric-value {statusClass}">
                                       {(regression.HasRegression ? "REGRESSION DETECTED" : "NO REGRESSION")}
                                   </div>
                                   <div class="metric-label">{regression.Message}</div>
                               </div>
                               """);

            if (regression.Regressions.Count > 0)
            {
                section.AppendLine("<table>");
                section.AppendLine("<tr><th>Metric</th><th>Current</th><th>Baseline</th><th>Change</th><th>Severity</th></tr>");

                foreach (var metricRegression in regression.Regressions)
                {
                    var severityClass = metricRegression.Severity switch
                    {
                        RegressionSeverity.Critical => "status-critical",
                        RegressionSeverity.Major => "status-warning",
                        _ => "status-good"
                    };

                    section.AppendLine($"""
                                       <tr>
                                           <td>{metricRegression.MetricName}</td>
                                           <td>{metricRegression.CurrentValue:F2}</td>
                                           <td>{metricRegression.BaselineValue:F2}</td>
                                           <td class="{severityClass}">{metricRegression.PercentageChange:F1}%</td>
                                           <td class="{severityClass}">{metricRegression.Severity}</td>
                                       </tr>
                                       """);
                }

                section.AppendLine("</table>");
            }
        }

        section.AppendLine("</section>");
        return section.ToString();
    }

    private async Task<string> GenerateRecommendationsSectionAsync(PerformanceReportData reportData)
    {
        var recommendations = await _recommendationEngine.GenerateRecommendationsAsync(reportData);

        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Performance Optimization Recommendations</h2>");

        foreach (var recommendation in recommendations)
        {
            var priorityClass = recommendation.Priority switch
            {
                RecommendationPriority.Critical => "status-critical",
                RecommendationPriority.High => "status-warning",
                _ => "status-good"
            };

            section.AppendLine($"""
                               <div class="recommendation">
                                   <h3 class="{priorityClass}">{recommendation.Title} ({recommendation.Priority})</h3>
                                   <p>{recommendation.Description}</p>
                                   <h4>Implementation Steps:</h4>
                                   <ol>
                               """);

            foreach (var step in recommendation.ImplementationSteps)
            {
                section.AppendLine($"<li>{step}</li>");
            }

            section.AppendLine($"""
                                   </ol>
                                   <p><strong>Expected Impact:</strong> {recommendation.ExpectedImpact}</p>
                               </div>
                               """);
        }

        section.AppendLine("</section>");
        return section.ToString();
    }

    private async Task<string> GenerateAppendixAsync(PerformanceReportData reportData, string outputDirectory)
    {
        var section = new StringBuilder();
        section.AppendLine("<section>");
        section.AppendLine("<h2>Appendix - Raw Data</h2>");

        // Export raw data
        var csvPath = Path.Combine(outputDirectory, "raw_data.csv");
        var jsonPath = Path.Combine(outputDirectory, "raw_data.json");

        section.AppendLine($"""
                           <p>Raw performance data has been exported to:</p>
                           <ul>
                               <li><a href="{Path.GetFileName(csvPath)}">CSV Format</a></li>
                               <li><a href="{Path.GetFileName(jsonPath)}">JSON Format</a></li>
                           </ul>
                           """);

        // Environment information
        section.AppendLine("<h3>Test Environment</h3>");
        section.AppendLine($"""
                           <table>
                               <tr><th>Property</th><th>Value</th></tr>
                               <tr><td>Operating System</td><td>{Environment.OSVersion}</td></tr>
                               <tr><td>Processor Count</td><td>{Environment.ProcessorCount}</td></tr>
                               <tr><td>.NET Version</td><td>{Environment.Version}</td></tr>
                               <tr><td>Machine Name</td><td>{Environment.MachineName}</td></tr>
                               <tr><td>Working Set</td><td>{Environment.WorkingSet:N0} bytes</td></tr>
                           </table>
                           """);

        section.AppendLine("</section>");
        return section.ToString();
    }

    private static string GenerateMetricsCards(PerformanceReportData reportData)
    {
        var cards = new StringBuilder();
        cards.AppendLine("<div class='metrics-grid'>");

        if (reportData.LoadTestResults != null)
        {
            var stats = reportData.LoadTestResults.OverallStatistics;
            var successRateClass = stats.SuccessRate > 0.95 ? "status-good" : stats.SuccessRate > 0.90 ? "status-warning" : "status-critical";

            cards.AppendLine($"""
                             <div class="metric-card">
                                 <div class="metric-value {successRateClass}">{stats.SuccessRate:P1}</div>
                                 <div class="metric-label">Success Rate</div>
                             </div>
                             <div class="metric-card">
                                 <div class="metric-value">{stats.AverageResponseTime:F1}ms</div>
                                 <div class="metric-label">Avg Response Time</div>
                             </div>
                             <div class="metric-card">
                                 <div class="metric-value">{stats.ThroughputRPS:F1}</div>
                                 <div class="metric-label">Requests/Second</div>
                             </div>
                             """);
        }

        if (reportData.MemoryAnalysis != null)
        {
            var memoryStatus = reportData.MemoryAnalysis.PotentialMemoryLeaks.Count > 0 ? "status-warning" : "status-good";

            cards.AppendLine($"""
                             <div class="metric-card">
                                 <div class="metric-value {memoryStatus}">{reportData.MemoryAnalysis.PeakWorkingSet / (1024 * 1024):F1} MB</div>
                                 <div class="metric-label">Peak Memory</div>
                             </div>
                             """);
        }

        cards.AppendLine("</div>");
        return cards.ToString();
    }

    private static string GenerateRealTimeCharts(PerformanceReportData reportData)
    {
        // Placeholder for real-time charts - would integrate with actual charting library
        return """
               <div class="chart-section">
                   <h3>Real-time Performance Metrics</h3>
                   <p>Charts would be rendered here using a JavaScript charting library like Chart.js or D3.js</p>
               </div>
               """;
    }

    private static string GenerateStatusIndicators(PerformanceReportData reportData)
    {
        var indicators = new StringBuilder();
        indicators.AppendLine("<div class='status-grid'>");

        // System health indicator
        var overallHealth = DetermineOverallHealth(reportData);
        var healthClass = overallHealth.ToString().ToLower();

        indicators.AppendLine($"""
                              <div class="status-indicator {healthClass}">
                                  <h4>System Health</h4>
                                  <p>{overallHealth}</p>
                              </div>
                              """);

        // Memory status
        if (reportData.MemoryAnalysis != null)
        {
            var memoryClass = reportData.MemoryAnalysis.PotentialMemoryLeaks.Count > 0 ? "warning" : "good";
            indicators.AppendLine($"""
                                  <div class="status-indicator {memoryClass}">
                                      <h4>Memory Status</h4>
                                      <p>{reportData.MemoryAnalysis.PotentialMemoryLeaks.Count} potential leaks detected</p>
                                  </div>
                                  """);
        }

        indicators.AppendLine("</div>");
        return indicators.ToString();
    }

    private static string GenerateQuickRecommendations(PerformanceReportData reportData)
    {
        var recommendations = new List<string>();

        if (reportData.LoadTestResults?.OverallStatistics.SuccessRate < 0.95)
        {
            recommendations.Add("Investigate failed requests and improve error handling");
        }

        if (reportData.MemoryAnalysis?.PotentialMemoryLeaks.Count > 0)
        {
            recommendations.Add("Review object lifecycle management to prevent memory leaks");
        }

        if (reportData.LoadTestResults?.OverallStatistics.AverageResponseTime > 5000)
        {
            recommendations.Add("Optimize response times - current average exceeds 5 seconds");
        }

        if (recommendations.Count == 0)
        {
            recommendations.Add("System performance is within acceptable parameters");
        }

        var section = new StringBuilder();
        section.AppendLine("<div class='chart-section'>");
        section.AppendLine("<h3>Quick Recommendations</h3>");
        section.AppendLine("<ul>");

        foreach (var recommendation in recommendations.Take(5))
        {
            section.AppendLine($"<li>{recommendation}</li>");
        }

        section.AppendLine("</ul>");
        section.AppendLine("</div>");

        return section.ToString();
    }

    private static PerformanceHealth DetermineOverallHealth(PerformanceReportData reportData)
    {
        var issues = 0;

        if (reportData.LoadTestResults?.OverallStatistics.SuccessRate < 0.95) issues++;
        if (reportData.LoadTestResults?.OverallStatistics.AverageResponseTime > 5000) issues++;
        if (reportData.MemoryAnalysis?.PotentialMemoryLeaks.Count > 0) issues++;
        if (reportData.RegressionAnalysis.Values.Any(r => r.HasRegression)) issues++;

        return issues switch
        {
            0 => PerformanceHealth.Good,
            1 => PerformanceHealth.Warning,
            _ => PerformanceHealth.Critical
        };
    }

    private async Task GenerateCsvExportsAsync(PerformanceReportData reportData, string outputDirectory)
    {
        // Export benchmark data
        if (reportData.BenchmarkResults.Count > 0)
        {
            var benchmarkCsvPath = Path.Combine(outputDirectory, "benchmark_results.csv");
            using var writer = new StringWriter();
            using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

            csv.WriteField("BenchmarkName");
            csv.WriteField("MeanExecutionTime");
            csv.WriteField("StandardDeviation");
            csv.WriteField("MemoryAllocated");
            csv.WriteField("AllocationsCount");
            csv.NextRecord();

            foreach (var (name, result) in reportData.BenchmarkResults)
            {
                csv.WriteField(name);
                csv.WriteField(result.MeanExecutionTime);
                csv.WriteField(result.StandardDeviation);
                csv.WriteField(result.MemoryAllocated);
                csv.WriteField(result.AllocationsCount);
                csv.NextRecord();
            }

            await File.WriteAllTextAsync(benchmarkCsvPath, writer.ToString());
        }
    }

    private async Task GenerateJsonExportAsync(PerformanceReportData reportData, string outputDirectory)
    {
        var jsonPath = Path.Combine(outputDirectory, "performance_data.json");
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(reportData, options);
        await File.WriteAllTextAsync(jsonPath, json);
    }

    private async Task<string> GenerateBenchmarkChartAsync(Dictionary<string, BenchmarkResult> benchmarkResults, string outputDirectory)
    {
        // This would generate an actual chart using ScottPlot
        // For now, return placeholder path
        return Path.Combine(outputDirectory, "benchmark_chart.png");
    }

    private async Task<Plot> GenerateBenchmarkPerformanceChartAsync(Dictionary<string, BenchmarkResult> benchmarkResults)
    {
        var plot = new Plot();

        var names = benchmarkResults.Keys.ToArray();
        var times = benchmarkResults.Values.Select(r => r.MeanExecutionTime).ToArray();
        var positions = Enumerable.Range(0, names.Length).Select(i => (double)i).ToArray();

        plot.Add.Bars(positions, times);
        plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(positions.Zip(names, (pos, name) => new Tick(pos, name)).ToArray());
        plot.Axes.Bottom.MajorTickStyle.Length = 0;
        plot.HideGrid();

        plot.Title("Benchmark Performance Results");
        plot.YLabel.Text = "Execution Time (ms)";
        plot.XLabel.Text = "Benchmarks";

        return plot;
    }

    private async Task<Plot> GenerateMemoryUsageChartAsync(MemoryAnalysisResult memoryAnalysis)
    {
        var plot = new Plot();

        // This would create a memory usage chart
        plot.Title("Memory Usage Analysis");
        plot.YLabel.Text = "Memory (MB)";
        plot.XLabel.Text = "Time";

        return plot;
    }

    private async Task<Plot> GenerateLoadTestChartAsync(LoadTestSuiteResults loadTestResults)
    {
        var plot = new Plot();

        // This would create a load test results chart
        plot.Title("Load Test Results");
        plot.YLabel.Text = "Response Time (ms)";
        plot.XLabel.Text = "Scenario";

        return plot;
    }

    private async Task<Plot> GeneratePerformanceTrendsChartAsync(Dictionary<string, PerformanceTrendAnalysis> trendAnalysis)
    {
        var plot = new Plot();

        // This would create a performance trends chart
        plot.Title("Performance Trends Over Time");
        plot.YLabel.Text = "Performance Metric";
        plot.XLabel.Text = "Time";

        return plot;
    }
}

/// <summary>
/// Overall performance health status.
/// </summary>
public enum PerformanceHealth
{
    /// <summary>
    /// Performance is within acceptable parameters.
    /// </summary>
    Good,

    /// <summary>
    /// Performance has some issues that should be addressed.
    /// </summary>
    Warning,

    /// <summary>
    /// Performance has critical issues requiring immediate attention.
    /// </summary>
    Critical
}