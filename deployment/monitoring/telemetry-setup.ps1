# Telemetry and Error Reporting Setup for Directory Snapshot Tool
# This script configures telemetry collection and error reporting infrastructure

param(
    [Parameter(Mandatory=$false)]
    [string]$TelemetryProvider = "applicationinsights",  # applicationinsights, custom, disabled

    [Parameter(Mandatory=$false)]
    [string]$ApplicationInsightsKey = "",

    [Parameter(Mandatory=$false)]
    [string]$CustomEndpoint = "",

    [Parameter(Mandatory=$false)]
    [switch]$EnableCrashReporting = $true,

    [Parameter(Mandatory=$false)]
    [switch]$EnableUsageTracking = $true,

    [Parameter(Mandatory=$false)]
    [switch]$EnablePerformanceTracking = $true,

    [Parameter(Mandatory=$false)]
    [string]$ConfigurationPath = "config"
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$ConfigDir = Join-Path $SolutionDir $ConfigurationPath

Write-Host "=== Directory Snapshot Tool Telemetry Setup ===" -ForegroundColor Green
Write-Host "Telemetry Provider: $TelemetryProvider"
Write-Host "Configuration Directory: $ConfigDir"
Write-Host ""

# Create configuration directory
if (-not (Test-Path $ConfigDir)) {
    New-Item -ItemType Directory -Path $ConfigDir -Force | Out-Null
}

# Function to create Application Insights configuration
function New-ApplicationInsightsConfig {
    param(
        [string]$InstrumentationKey,
        [string]$OutputPath
    )

    $appInsightsConfig = @{
        "TelemetryProvider" = "ApplicationInsights"
        "InstrumentationKey" = $InstrumentationKey
        "ConnectionString" = "InstrumentationKey=$InstrumentationKey"
        "Features" = @{
            "CrashReporting" = $EnableCrashReporting
            "UsageTracking" = $EnableUsageTracking
            "PerformanceTracking" = $EnablePerformanceTracking
            "DependencyTracking" = $true
            "RequestTracking" = $false
            "LiveMetrics" = $true
        }
        "Sampling" = @{
            "Enabled" = $true
            "MaxTelemetryItemsPerSecond" = 20
            "EvaluationInterval" = "00:00:15"
            "SamplingPercentage" = 100.0
        }
        "Collection" = @{
            "Requests" = $false
            "Dependencies" = $true
            "Exceptions" = $true
            "Events" = $true
            "Metrics" = $true
            "Traces" = @{
                "Enabled" = $true
                "MinLevel" = "Information"
            }
            "Performance" = @{
                "CollectCounters" = $true
                "CollectMemory" = $true
                "CollectCPU" = $true
            }
        }
        "Privacy" = @{
            "DataRetentionDays" = 90
            "AnonymizeUserData" = $true
            "HashUserIdentifiers" = $true
            "ExcludePersonalData" = $true
        }
        "LocalForwarding" = @{
            "Enabled" = $false
            "EndpointAddress" = ""
        }
    }

    $configPath = Join-Path $OutputPath "telemetry.json"
    $appInsightsConfig | ConvertTo-Json -Depth 10 | Out-File -FilePath $configPath -Encoding UTF8
    Write-Host "Application Insights configuration created: $configPath" -ForegroundColor Green

    return $configPath
}

# Function to create custom telemetry configuration
function New-CustomTelemetryConfig {
    param(
        [string]$Endpoint,
        [string]$OutputPath
    )

    $customConfig = @{
        "TelemetryProvider" = "Custom"
        "Endpoint" = $Endpoint
        "Authentication" = @{
            "Type" = "ApiKey"
            "ApiKey" = "{API_KEY_PLACEHOLDER}"
            "Headers" = @{
                "X-Application" = "DirectorySnapshotTool"
                "X-Version" = "1.0.0"
            }
        }
        "Features" = @{
            "CrashReporting" = $EnableCrashReporting
            "UsageTracking" = $EnableUsageTracking
            "PerformanceTracking" = $EnablePerformanceTracking
            "CustomEvents" = $true
        }
        "BatchSettings" = @{
            "MaxBatchSize" = 100
            "FlushInterval" = "00:05:00"
            "MaxRetries" = 3
            "RetryDelay" = "00:00:30"
        }
        "Collection" = @{
            "Events" = @{
                "ApplicationStart" = $true
                "ApplicationStop" = $true
                "FeatureUsage" = $true
                "UserActions" = $true
                "Errors" = $true
                "Performance" = $true
            }
            "Metrics" = @{
                "MemoryUsage" = $true
                "CPUUsage" = $true
                "DiskIO" = $true
                "ResponseTime" = $true
                "ThroughputMetrics" = $true
            }
            "CustomProperties" = @{
                "OS" = $true
                "Version" = $true
                "Culture" = $true
                "ScreenResolution" = $true
                "InstallationType" = $true
            }
        }
        "Privacy" = @{
            "UserConsentRequired" = $true
            "DataAnonymization" = $true
            "PersonalDataFiltering" = $true
            "GDPRCompliant" = $true
        }
    }

    $configPath = Join-Path $OutputPath "telemetry.json"
    $customConfig | ConvertTo-Json -Depth 10 | Out-File -FilePath $configPath -Encoding UTF8
    Write-Host "Custom telemetry configuration created: $configPath" -ForegroundColor Green

    return $configPath
}

# Function to create disabled telemetry configuration
function New-DisabledTelemetryConfig {
    param([string]$OutputPath)

    $disabledConfig = @{
        "TelemetryProvider" = "Disabled"
        "Features" = @{
            "CrashReporting" = $false
            "UsageTracking" = $false
            "PerformanceTracking" = $false
            "ErrorReporting" = $false
        }
        "Privacy" = @{
            "UserConsentRequired" = $false
            "DataCollection" = $false
            "LocalLoggingOnly" = $true
        }
        "LocalLogging" = @{
            "Enabled" = $true
            "LogLevel" = "Warning"
            "MaxLogFiles" = 5
            "MaxLogSizeKB" = 1024
        }
    }

    $configPath = Join-Path $OutputPath "telemetry.json"
    $disabledConfig | ConvertTo-Json -Depth 10 | Out-File -FilePath $configPath -Encoding UTF8
    Write-Host "Disabled telemetry configuration created: $configPath" -ForegroundColor Green

    return $configPath
}

# Function to create telemetry implementation template
function New-TelemetryImplementation {
    param([string]$OutputPath)

    $telemetryInterface = @'
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Infrastructure.Telemetry
{
    public interface ITelemetryService
    {
        Task InitializeAsync();
        void TrackEvent(string eventName, Dictionary<string, string> properties = null, Dictionary<string, double> metrics = null);
        void TrackException(Exception exception, Dictionary<string, string> properties = null);
        void TrackMetric(string metricName, double value, Dictionary<string, string> properties = null);
        void TrackTrace(string message, SeverityLevel severityLevel = SeverityLevel.Information, Dictionary<string, string> properties = null);
        void TrackPageView(string pageName, Dictionary<string, string> properties = null);
        void TrackDependency(string dependencyType, string dependencyName, string data, DateTimeOffset startTime, TimeSpan duration, bool success);
        void SetUser(string userId, string accountId = null);
        void SetSession(string sessionId);
        void Flush();
        Task FlushAsync();
    }

    public enum SeverityLevel
    {
        Verbose = 0,
        Information = 1,
        Warning = 2,
        Error = 3,
        Critical = 4
    }

    public class TelemetryConfiguration
    {
        public string Provider { get; set; }
        public string InstrumentationKey { get; set; }
        public string ConnectionString { get; set; }
        public string CustomEndpoint { get; set; }
        public TelemetryFeatures Features { get; set; } = new TelemetryFeatures();
        public PrivacySettings Privacy { get; set; } = new PrivacySettings();
    }

    public class TelemetryFeatures
    {
        public bool CrashReporting { get; set; } = true;
        public bool UsageTracking { get; set; } = true;
        public bool PerformanceTracking { get; set; } = true;
        public bool DependencyTracking { get; set; } = true;
        public bool LiveMetrics { get; set; } = false;
    }

    public class PrivacySettings
    {
        public bool UserConsentRequired { get; set; } = true;
        public bool AnonymizeUserData { get; set; } = true;
        public bool HashUserIdentifiers { get; set; } = true;
        public bool ExcludePersonalData { get; set; } = true;
        public int DataRetentionDays { get; set; } = 90;
    }
}
'@

    $applicationInsightsImplementation = @'
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Infrastructure.Telemetry
{
    public class ApplicationInsightsTelemetryService : ITelemetryService
    {
        private readonly TelemetryClient _telemetryClient;
        private readonly ILogger<ApplicationInsightsTelemetryService> _logger;
        private readonly TelemetryConfiguration _config;

        public ApplicationInsightsTelemetryService(TelemetryConfiguration config, ILogger<ApplicationInsightsTelemetryService> logger)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            var telemetryConfig = TelemetryConfiguration.CreateDefault();
            telemetryConfig.ConnectionString = config.ConnectionString;
            telemetryConfig.TelemetryInitializers.Add(new ApplicationTelemetryInitializer());

            _telemetryClient = new TelemetryClient(telemetryConfig);
        }

        public Task InitializeAsync()
        {
            try
            {
                _telemetryClient.Context.Component.Version = GetApplicationVersion();
                _telemetryClient.Context.Device.OperatingSystem = Environment.OSVersion.ToString();
                _telemetryClient.Context.Session.Id = Guid.NewGuid().ToString();

                TrackEvent("ApplicationStart", new Dictionary<string, string>
                {
                    ["Version"] = GetApplicationVersion(),
                    ["OS"] = Environment.OSVersion.ToString(),
                    ["CLR"] = Environment.Version.ToString(),
                    ["Culture"] = System.Globalization.CultureInfo.CurrentCulture.Name
                });

                _logger.LogInformation("Application Insights telemetry initialized");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to initialize Application Insights telemetry");
                return Task.FromException(ex);
            }
        }

        public void TrackEvent(string eventName, Dictionary<string, string> properties = null, Dictionary<string, double> metrics = null)
        {
            if (!_config.Features.UsageTracking) return;

            try
            {
                var sanitizedProperties = SanitizeProperties(properties);
                _telemetryClient.TrackEvent(eventName, sanitizedProperties, metrics);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track event: {EventName}", eventName);
            }
        }

        public void TrackException(Exception exception, Dictionary<string, string> properties = null)
        {
            if (!_config.Features.CrashReporting) return;

            try
            {
                var sanitizedProperties = SanitizeProperties(properties);
                _telemetryClient.TrackException(exception, sanitizedProperties);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track exception");
            }
        }

        public void TrackMetric(string metricName, double value, Dictionary<string, string> properties = null)
        {
            if (!_config.Features.PerformanceTracking) return;

            try
            {
                var sanitizedProperties = SanitizeProperties(properties);
                _telemetryClient.TrackMetric(metricName, value, sanitizedProperties);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track metric: {MetricName}", metricName);
            }
        }

        public void TrackTrace(string message, SeverityLevel severityLevel = SeverityLevel.Information, Dictionary<string, string> properties = null)
        {
            try
            {
                var sanitizedMessage = _config.Privacy.ExcludePersonalData ? SanitizeMessage(message) : message;
                var sanitizedProperties = SanitizeProperties(properties);
                var aiSeverityLevel = ConvertSeverityLevel(severityLevel);

                _telemetryClient.TrackTrace(sanitizedMessage, aiSeverityLevel, sanitizedProperties);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track trace");
            }
        }

        public void TrackPageView(string pageName, Dictionary<string, string> properties = null)
        {
            if (!_config.Features.UsageTracking) return;

            try
            {
                var sanitizedProperties = SanitizeProperties(properties);
                _telemetryClient.TrackPageView(pageName, sanitizedProperties);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track page view: {PageName}", pageName);
            }
        }

        public void TrackDependency(string dependencyType, string dependencyName, string data, DateTimeOffset startTime, TimeSpan duration, bool success)
        {
            if (!_config.Features.DependencyTracking) return;

            try
            {
                var sanitizedData = _config.Privacy.ExcludePersonalData ? SanitizeMessage(data) : data;
                _telemetryClient.TrackDependency(dependencyType, dependencyName, sanitizedData, startTime, duration, success);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track dependency: {DependencyName}", dependencyName);
            }
        }

        public void SetUser(string userId, string accountId = null)
        {
            try
            {
                var hashedUserId = _config.Privacy.HashUserIdentifiers ? HashString(userId) : userId;
                var hashedAccountId = _config.Privacy.HashUserIdentifiers && accountId != null ? HashString(accountId) : accountId;

                _telemetryClient.Context.User.Id = hashedUserId;
                _telemetryClient.Context.User.AccountId = hashedAccountId;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to set user context");
            }
        }

        public void SetSession(string sessionId)
        {
            try
            {
                _telemetryClient.Context.Session.Id = sessionId;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to set session context");
            }
        }

        public void Flush()
        {
            try
            {
                _telemetryClient.Flush();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to flush telemetry");
            }
        }

        public async Task FlushAsync()
        {
            try
            {
                _telemetryClient.Flush();
                await Task.Delay(TimeSpan.FromSeconds(2)); // Wait for flush to complete
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to flush telemetry asynchronously");
            }
        }

        private Dictionary<string, string> SanitizeProperties(Dictionary<string, string> properties)
        {
            if (properties == null || !_config.Privacy.ExcludePersonalData)
                return properties;

            var sanitized = new Dictionary<string, string>();
            foreach (var kvp in properties)
            {
                sanitized[kvp.Key] = SanitizeMessage(kvp.Value);
            }
            return sanitized;
        }

        private string SanitizeMessage(string message)
        {
            if (string.IsNullOrEmpty(message) || !_config.Privacy.ExcludePersonalData)
                return message;

            // Remove potential personal data patterns
            var sanitized = message;

            // Remove file paths
            sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, @"[A-Za-z]:\\[^\\/:*?""<>|\r\n]*", "[FILEPATH]");

            // Remove email addresses
            sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b", "[EMAIL]");

            // Remove IP addresses
            sanitized = System.Text.RegularExpressions.Regex.Replace(sanitized, @"\b(?:[0-9]{1,3}\.){3}[0-9]{1,3}\b", "[IP]");

            return sanitized;
        }

        private string HashString(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private Microsoft.ApplicationInsights.DataContracts.SeverityLevel ConvertSeverityLevel(SeverityLevel level)
        {
            return level switch
            {
                SeverityLevel.Verbose => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Verbose,
                SeverityLevel.Information => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Information,
                SeverityLevel.Warning => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Warning,
                SeverityLevel.Error => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Error,
                SeverityLevel.Critical => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Critical,
                _ => Microsoft.ApplicationInsights.DataContracts.SeverityLevel.Information
            };
        }

        private string GetApplicationVersion()
        {
            return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0";
        }
    }

    public class ApplicationTelemetryInitializer : ITelemetryInitializer
    {
        public void Initialize(ITelemetry telemetry)
        {
            telemetry.Context.Component.Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString();
            telemetry.Context.Properties["Application"] = "DirectorySnapshotTool";
        }
    }
}
'@

    # Create interface file
    $interfacePath = Join-Path $OutputPath "ITelemetryService.cs"
    $telemetryInterface | Out-File -FilePath $interfacePath -Encoding UTF8

    # Create implementation file
    $implementationPath = Join-Path $OutputPath "ApplicationInsightsTelemetryService.cs"
    $applicationInsightsImplementation | Out-File -FilePath $implementationPath -Encoding UTF8

    Write-Host "Telemetry implementation created:" -ForegroundColor Green
    Write-Host "  Interface: $interfacePath" -ForegroundColor Cyan
    Write-Host "  Implementation: $implementationPath" -ForegroundColor Cyan
}

# Function to create telemetry usage examples
function New-TelemetryUsageExamples {
    param([string]$OutputPath)

    $usageExamples = @'
using DirectorySnapshot.Infrastructure.Telemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DirectorySnapshot.Examples
{
    public class TelemetryUsageExamples
    {
        private readonly ITelemetryService _telemetry;
        private readonly ILogger<TelemetryUsageExamples> _logger;

        public TelemetryUsageExamples(ITelemetryService telemetry, ILogger<TelemetryUsageExamples> logger)
        {
            _telemetry = telemetry;
            _logger = logger;
        }

        public async Task ApplicationStartupExample()
        {
            try
            {
                // Initialize telemetry
                await _telemetry.InitializeAsync();

                // Track application startup
                _telemetry.TrackEvent("ApplicationStartup", new Dictionary<string, string>
                {
                    ["StartupMethod"] = "Normal",
                    ["CommandLineArgs"] = GetSanitizedCommandLine(),
                    ["WorkingDirectory"] = "[REDACTED]"
                });

                // Set user context (anonymized)
                _telemetry.SetUser(GetAnonymizedUserId());

                // Track feature usage
                TrackFeatureUsage("MainWindow", "Opened");
            }
            catch (Exception ex)
            {
                _telemetry.TrackException(ex, new Dictionary<string, string>
                {
                    ["Context"] = "ApplicationStartup"
                });
            }
        }

        public void TrackSnapshotOperation(string operationType, string directoryPath, int fileCount, TimeSpan duration)
        {
            try
            {
                // Track the operation
                _telemetry.TrackEvent("SnapshotOperation",
                    properties: new Dictionary<string, string>
                    {
                        ["OperationType"] = operationType,
                        ["Success"] = "true",
                        ["DirectoryType"] = GetDirectoryType(directoryPath)
                    },
                    metrics: new Dictionary<string, double>
                    {
                        ["FileCount"] = fileCount,
                        ["DurationMs"] = duration.TotalMilliseconds
                    });

                // Track performance metrics
                _telemetry.TrackMetric("SnapshotDuration", duration.TotalMilliseconds, new Dictionary<string, string>
                {
                    ["OperationType"] = operationType
                });

                _telemetry.TrackMetric("FilesProcessed", fileCount, new Dictionary<string, string>
                {
                    ["OperationType"] = operationType
                });
            }
            catch (Exception ex)
            {
                _telemetry.TrackException(ex);
            }
        }

        public void TrackUserAction(string action, string context = null)
        {
            try
            {
                _telemetry.TrackEvent("UserAction", new Dictionary<string, string>
                {
                    ["Action"] = action,
                    ["Context"] = context ?? "Unknown",
                    ["Timestamp"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track user action: {Action}", action);
            }
        }

        public void TrackPerformanceMetrics()
        {
            try
            {
                var process = Process.GetCurrentProcess();

                // Track memory usage
                _telemetry.TrackMetric("MemoryUsageMB", process.WorkingSet64 / 1024.0 / 1024.0);

                // Track CPU time
                _telemetry.TrackMetric("CPUTimeMs", process.TotalProcessorTime.TotalMilliseconds);

                // Track handle count
                _telemetry.TrackMetric("HandleCount", process.HandleCount);

                // Track thread count
                _telemetry.TrackMetric("ThreadCount", process.Threads.Count);

                // Track GC metrics
                _telemetry.TrackMetric("Gen0Collections", GC.CollectionCount(0));
                _telemetry.TrackMetric("Gen1Collections", GC.CollectionCount(1));
                _telemetry.TrackMetric("Gen2Collections", GC.CollectionCount(2));
                _telemetry.TrackMetric("TotalMemoryKB", GC.GetTotalMemory(false) / 1024.0);
            }
            catch (Exception ex)
            {
                _telemetry.TrackException(ex, new Dictionary<string, string>
                {
                    ["Context"] = "PerformanceMetrics"
                });
            }
        }

        public async Task TrackDependencyCallAsync(string dependencyName, Func<Task> operation)
        {
            var stopwatch = Stopwatch.StartNew();
            var success = false;

            try
            {
                await operation();
                success = true;
            }
            catch (Exception ex)
            {
                _telemetry.TrackException(ex, new Dictionary<string, string>
                {
                    ["DependencyName"] = dependencyName
                });
                throw;
            }
            finally
            {
                stopwatch.Stop();
                _telemetry.TrackDependency("External", dependencyName, "", DateTimeOffset.UtcNow.Subtract(stopwatch.Elapsed), stopwatch.Elapsed, success);
            }
        }

        public void TrackFeatureUsage(string featureName, string action)
        {
            try
            {
                _telemetry.TrackEvent("FeatureUsage", new Dictionary<string, string>
                {
                    ["FeatureName"] = featureName,
                    ["Action"] = action,
                    ["UserId"] = GetAnonymizedUserId()
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to track feature usage: {FeatureName}", featureName);
            }
        }

        public void TrackError(Exception exception, string context)
        {
            try
            {
                _telemetry.TrackException(exception, new Dictionary<string, string>
                {
                    ["Context"] = context,
                    ["ErrorType"] = exception.GetType().Name,
                    ["Severity"] = GetErrorSeverity(exception)
                });

                _telemetry.TrackTrace($"Error in {context}: {exception.Message}", SeverityLevel.Error, new Dictionary<string, string>
                {
                    ["Context"] = context
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to track error");
            }
        }

        public async Task FlushTelemetryOnShutdown()
        {
            try
            {
                _telemetry.TrackEvent("ApplicationShutdown", new Dictionary<string, string>
                {
                    ["ShutdownTime"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    ["GracefulShutdown"] = "true"
                });

                await _telemetry.FlushAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to flush telemetry on shutdown");
            }
        }

        private string GetAnonymizedUserId()
        {
            // Create anonymized user ID based on machine characteristics
            var machineId = Environment.MachineName + Environment.UserName + Environment.OSVersion;
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(machineId));
                return Convert.ToBase64String(hashedBytes).Substring(0, 16);
            }
        }

        private string GetSanitizedCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            // Remove any potential file paths or sensitive information
            return args.Length > 1 ? "[ARGS_PROVIDED]" : "[NO_ARGS]";
        }

        private string GetDirectoryType(string path)
        {
            if (string.IsNullOrEmpty(path))
                return "Unknown";

            if (path.StartsWith("C:\\Program Files"))
                return "ProgramFiles";
            if (path.StartsWith("C:\\Windows"))
                return "System";
            if (path.Contains("AppData"))
                return "AppData";
            if (path.StartsWith("\\\\"))
                return "Network";

            return "UserDirectory";
        }

        private string GetErrorSeverity(Exception exception)
        {
            return exception switch
            {
                OutOfMemoryException => "Critical",
                StackOverflowException => "Critical",
                AccessViolationException => "Critical",
                ArgumentNullException => "Low",
                ArgumentException => "Low",
                InvalidOperationException => "Medium",
                UnauthorizedAccessException => "Medium",
                _ => "Medium"
            };
        }
    }

    // Example of dependency injection configuration
    public static class TelemetryServiceCollectionExtensions
    {
        public static IServiceCollection AddTelemetry(this IServiceCollection services, TelemetryConfiguration config)
        {
            services.AddSingleton(config);

            switch (config.Provider.ToLowerInvariant())
            {
                case "applicationinsights":
                    services.AddSingleton<ITelemetryService, ApplicationInsightsTelemetryService>();
                    break;
                case "disabled":
                    services.AddSingleton<ITelemetryService, DisabledTelemetryService>();
                    break;
                default:
                    services.AddSingleton<ITelemetryService, CustomTelemetryService>();
                    break;
            }

            return services;
        }
    }

    public class DisabledTelemetryService : ITelemetryService
    {
        public Task InitializeAsync() => Task.CompletedTask;
        public void TrackEvent(string eventName, Dictionary<string, string> properties = null, Dictionary<string, double> metrics = null) { }
        public void TrackException(Exception exception, Dictionary<string, string> properties = null) { }
        public void TrackMetric(string metricName, double value, Dictionary<string, string> properties = null) { }
        public void TrackTrace(string message, SeverityLevel severityLevel = SeverityLevel.Information, Dictionary<string, string> properties = null) { }
        public void TrackPageView(string pageName, Dictionary<string, string> properties = null) { }
        public void TrackDependency(string dependencyType, string dependencyName, string data, DateTimeOffset startTime, TimeSpan duration, bool success) { }
        public void SetUser(string userId, string accountId = null) { }
        public void SetSession(string sessionId) { }
        public void Flush() { }
        public Task FlushAsync() => Task.CompletedTask;
    }
}
'@

    $examplesPath = Join-Path $OutputPath "TelemetryUsageExamples.cs"
    $usageExamples | Out-File -FilePath $examplesPath -Encoding UTF8
    Write-Host "Telemetry usage examples created: $examplesPath" -ForegroundColor Green
}

# Function to create privacy compliance documentation
function New-PrivacyComplianceDoc {
    param([string]$OutputPath)

    $privacyDoc = @'
# Directory Snapshot Tool - Telemetry Privacy Compliance

## Overview
This document outlines the privacy compliance measures implemented in the Directory Snapshot Tool's telemetry system to ensure user privacy and regulatory compliance.

## Data Collection Principles

### 1. Data Minimization
- Only essential telemetry data is collected
- Personal identifiable information (PII) is excluded by default
- File paths and user data are sanitized or hashed
- Optional data collection requires explicit user consent

### 2. Purpose Limitation
- Telemetry data is used solely for:
  - Application performance monitoring
  - Error diagnosis and bug fixing
  - Feature usage analytics
  - Product improvement planning

### 3. Transparency
- Users are informed about data collection practices
- Clear opt-in/opt-out mechanisms provided
- Privacy policy clearly explains data usage
- Regular privacy impact assessments conducted

## GDPR Compliance

### Legal Basis for Processing
- **Legitimate Interest**: Performance monitoring and error reporting
- **Consent**: Usage analytics and feature tracking
- **Contract**: Service improvement for licensed users

### User Rights Implementation
- **Right to Information**: Privacy policy and data collection notice
- **Right of Access**: User can request their telemetry data
- **Right to Rectification**: Data correction mechanisms
- **Right to Erasure**: Data deletion on user request
- **Right to Portability**: Data export in standard formats
- **Right to Object**: Opt-out mechanisms for all telemetry

### Data Protection Measures
- **Encryption**: All telemetry data encrypted in transit and at rest
- **Anonymization**: User identifiers are hashed with SHA-256
- **Pseudonymization**: Session IDs replace user identifiers
- **Access Controls**: Limited access to telemetry data
- **Retention Limits**: Data automatically deleted after 90 days

## CCPA Compliance

### Consumer Rights
- **Right to Know**: What personal information is collected
- **Right to Delete**: Request deletion of personal information
- **Right to Opt-Out**: Disable data collection entirely
- **Right to Non-Discrimination**: No service restrictions for opting out

### Data Categories
- **Identifiers**: Hashed user IDs, session IDs
- **Usage Data**: Feature usage, performance metrics
- **Technical Data**: OS version, application version, error logs
- **No Sale**: Personal information is never sold to third parties

## Implementation Details

### Data Anonymization
```csharp
// User ID hashing
private string HashUserId(string userId)
{
    using (var sha256 = SHA256.Create())
    {
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(userId + SALT));
        return Convert.ToBase64String(hashedBytes);
    }
}

// File path sanitization
private string SanitizeFilePath(string path)
{
    if (string.IsNullOrEmpty(path)) return path;

    // Replace actual paths with generic markers
    return Regex.Replace(path, @"[A-Za-z]:\\[^\\/:*?""<>|\r\n]*", "[FILEPATH]");
}
```

### Consent Management
```csharp
public class ConsentManager
{
    public bool HasConsent(ConsentType type) { ... }
    public void GrantConsent(ConsentType type) { ... }
    public void RevokeConsent(ConsentType type) { ... }
    public void RecordConsentChange(ConsentType type, bool granted) { ... }
}

public enum ConsentType
{
    ErrorReporting,
    UsageAnalytics,
    PerformanceMetrics,
    FeatureTracking
}
```

### Data Retention
- **Error Reports**: 30 days
- **Performance Metrics**: 90 days
- **Usage Analytics**: 90 days
- **Crash Reports**: 30 days
- **User Preferences**: Until user deletion request

## Security Measures

### Transport Security
- TLS 1.2+ for all data transmission
- Certificate pinning for API endpoints
- Request signing for data integrity

### Storage Security
- AES-256 encryption for stored data
- Key rotation every 90 days
- Secure key management service

### Access Controls
- Role-based access to telemetry data
- Multi-factor authentication required
- Audit logging for all data access

## Monitoring and Compliance

### Regular Audits
- Quarterly privacy compliance reviews
- Annual third-party security assessments
- Continuous monitoring of data flows

### Incident Response
- Data breach notification procedures
- User notification within 72 hours
- Regulatory reporting as required

### Documentation
- Data processing activity records
- Privacy impact assessments
- User consent audit trails

## User Configuration

### Privacy Settings UI
```xml
<StackPanel>
    <CheckBox Name="EnableErrorReporting" Content="Help improve the app by sending error reports" />
    <CheckBox Name="EnableUsageAnalytics" Content="Send usage data to help improve features" />
    <CheckBox Name="EnablePerformanceMetrics" Content="Share performance data for optimization" />

    <Button Name="ViewPrivacyPolicy" Content="View Privacy Policy" />
    <Button Name="ExportMyData" Content="Export My Data" />
    <Button Name="DeleteMyData" Content="Delete My Data" />
</StackPanel>
```

### Configuration File Format
```json
{
  "privacy": {
    "userConsent": {
      "errorReporting": true,
      "usageAnalytics": false,
      "performanceMetrics": true,
      "consentDate": "2023-01-15T10:30:00Z"
    },
    "dataRetention": {
      "enabled": true,
      "retentionDays": 90,
      "autoDelete": true
    },
    "anonymization": {
      "hashUserIds": true,
      "sanitizeFilePaths": true,
      "excludePersonalData": true
    }
  }
}
```

## Contact Information

### Data Protection Officer
- Email: privacy@yourcompany.com
- Phone: +1-555-PRIVACY
- Address: [Company Address]

### User Rights Requests
- Online Form: https://yourcompany.com/privacy-request
- Email: datarights@yourcompany.com
- Response Time: Within 30 days

---

Last Updated: [Current Date]
Version: 1.0
Next Review: [Date + 6 months]
'@

    $privacyPath = Join-Path $OutputPath "PRIVACY_COMPLIANCE.md"
    $privacyDoc | Out-File -FilePath $privacyPath -Encoding UTF8
    Write-Host "Privacy compliance documentation created: $privacyPath" -ForegroundColor Green
}

# Main execution
try {
    Write-Host "Setting up telemetry configuration..." -ForegroundColor Yellow

    # Create configuration based on provider
    $configFile = switch ($TelemetryProvider.ToLower()) {
        "applicationinsights" {
            if ([string]::IsNullOrEmpty($ApplicationInsightsKey)) {
                Write-Warning "Application Insights key not provided. Using placeholder value."
                $ApplicationInsightsKey = "{YOUR_INSTRUMENTATION_KEY}"
            }
            New-ApplicationInsightsConfig -InstrumentationKey $ApplicationInsightsKey -OutputPath $ConfigDir
        }
        "custom" {
            if ([string]::IsNullOrEmpty($CustomEndpoint)) {
                Write-Warning "Custom endpoint not provided. Using placeholder value."
                $CustomEndpoint = "https://your-telemetry-endpoint.com/api/telemetry"
            }
            New-CustomTelemetryConfig -Endpoint $CustomEndpoint -OutputPath $ConfigDir
        }
        "disabled" {
            New-DisabledTelemetryConfig -OutputPath $ConfigDir
        }
        default {
            Write-Error "Unknown telemetry provider: $TelemetryProvider"
            exit 1
        }
    }

    # Create implementation files
    $srcDir = Join-Path $SolutionDir "src\DirectorySnapshot.Infrastructure\Telemetry"
    if (-not (Test-Path $srcDir)) {
        New-Item -ItemType Directory -Path $srcDir -Force | Out-Null
    }

    Write-Host ""
    Write-Host "Creating telemetry implementation..." -ForegroundColor Yellow
    New-TelemetryImplementation -OutputPath $srcDir

    # Create usage examples
    $examplesDir = Join-Path $SolutionDir "examples\Telemetry"
    if (-not (Test-Path $examplesDir)) {
        New-Item -ItemType Directory -Path $examplesDir -Force | Out-Null
    }

    Write-Host "Creating usage examples..." -ForegroundColor Yellow
    New-TelemetryUsageExamples -OutputPath $examplesDir

    # Create privacy compliance documentation
    $docsDir = Join-Path $SolutionDir "docs\Privacy"
    if (-not (Test-Path $docsDir)) {
        New-Item -ItemType Directory -Path $docsDir -Force | Out-Null
    }

    Write-Host "Creating privacy compliance documentation..." -ForegroundColor Yellow
    New-PrivacyComplianceDoc -OutputPath $docsDir

    Write-Host ""
    Write-Host "=== Telemetry Setup Complete ===" -ForegroundColor Green
    Write-Host "Configuration File: $configFile"
    Write-Host "Implementation: $srcDir"
    Write-Host "Examples: $examplesDir"
    Write-Host "Privacy Docs: $docsDir"
    Write-Host ""
    Write-Host "Next Steps:" -ForegroundColor Yellow
    Write-Host "1. Review and customize the telemetry configuration"
    Write-Host "2. Implement the ITelemetryService in your application"
    Write-Host "3. Add privacy settings to your user interface"
    Write-Host "4. Test telemetry functionality in development environment"
    Write-Host "5. Ensure compliance with applicable privacy regulations"

} catch {
    Write-Error "Telemetry setup failed: $($_.Exception.Message)"
    exit 1
}