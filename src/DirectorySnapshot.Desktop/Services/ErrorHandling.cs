using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DirectorySnapshot.Desktop.Configuration;
using DirectorySnapshot.Desktop.DependencyInjection;

namespace DirectorySnapshot.Desktop.Services;

/// <summary>
/// Global exception handler service for comprehensive error management and reporting.
/// </summary>
public interface IGlobalExceptionHandlerService : IHostedService
{
    event EventHandler<UnhandledExceptionEventArgs>? UnhandledException;
    void RegisterException(Exception exception, string context);
    Task<ErrorReport> GenerateErrorReportAsync();
    Task SaveErrorReportAsync(ErrorReport report);
}

/// <summary>
/// Implementation of global exception handler service.
/// </summary>
public class GlobalExceptionHandlerService : BackgroundService, IGlobalExceptionHandlerService
{
    private readonly ILogger<GlobalExceptionHandlerService> _logger;
    private readonly ApplicationSettings _settings;
    private readonly ConcurrentQueue<ErrorEntry> _errorQueue;
    private readonly ConcurrentDictionary<string, int> _errorCounts;
    private readonly string _errorReportsPath;

    public event EventHandler<UnhandledExceptionEventArgs>? UnhandledException;

    public GlobalExceptionHandlerService(
        ILogger<GlobalExceptionHandlerService> logger,
        IOptions<ApplicationSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
        _errorQueue = new ConcurrentQueue<ErrorEntry>();
        _errorCounts = new ConcurrentDictionary<string, int>();

        _errorReportsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DirectorySnapshot", "ErrorReports");

        Directory.CreateDirectory(_errorReportsPath);

        // Register global exception handlers
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Global exception handler service started");
        return base.StartAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Global exception handler service stopped");
        return base.StopAsync(cancellationToken);
    }

    public void RegisterException(Exception exception, string context)
    {
        try
        {
            var errorEntry = new ErrorEntry
            {
                Id = Guid.NewGuid(),
                Timestamp = DateTime.UtcNow,
                Exception = exception,
                Context = context,
                ThreadId = Thread.CurrentThread.ManagedThreadId,
                ProcessId = Environment.ProcessId,
                MachineName = Environment.MachineName
            };

            _errorQueue.Enqueue(errorEntry);

            // Track error counts by type
            var exceptionType = exception.GetType().Name;
            _errorCounts.AddOrUpdate(exceptionType, 1, (key, count) => count + 1);

            _logger.LogError(exception, "Exception registered in context: {Context}", context);
        }
        catch (Exception ex)
        {
            // Fallback logging to prevent recursive errors
            Debug.WriteLine($"Failed to register exception: {ex.Message}");
        }
    }

    public async Task<ErrorReport> GenerateErrorReportAsync()
    {
        var allErrors = new List<ErrorEntry>();
        while (_errorQueue.TryDequeue(out var error))
        {
            allErrors.Add(error);
        }

        var report = new ErrorReport
        {
            Id = Guid.NewGuid(),
            GeneratedAt = DateTime.UtcNow,
            ApplicationVersion = _settings.Version,
            MachineName = Environment.MachineName,
            OperatingSystem = Environment.OSVersion.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            TotalMemoryGB = GC.GetTotalMemory(false) / (1024.0 * 1024.0 * 1024.0),
            Errors = allErrors,
            ErrorSummary = _errorCounts.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
        };

        await Task.CompletedTask;
        return report;
    }

    public async Task SaveErrorReportAsync(ErrorReport report)
    {
        try
        {
            var fileName = $"error_report_{report.GeneratedAt:yyyyMMdd_HHmmss}_{report.Id:N}.json";
            var filePath = Path.Combine(_errorReportsPath, fileName);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(report, options);
            await File.WriteAllTextAsync(filePath, json);

            _logger.LogInformation("Error report saved: {FilePath}", filePath);

            // Clean up old reports (keep last 30 days)
            await CleanupOldReportsAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save error report");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Process error queue periodically
                if (_errorQueue.Count > 0)
                {
                    var report = await GenerateErrorReportAsync();
                    if (report.Errors.Any())
                    {
                        await SaveErrorReportAsync(report);
                    }
                }

                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in exception handler background service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private void OnUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            RegisterException(exception, "AppDomain.UnhandledException");
            UnhandledException?.Invoke(this, new UnhandledExceptionEventArgs(exception, e.IsTerminating));

            _logger.LogCritical(exception, "Unhandled exception occurred. Terminating: {IsTerminating}", e.IsTerminating);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        if (e.Exception != null)
        {
            RegisterException(e.Exception, "TaskScheduler.UnobservedTaskException");
            _logger.LogError(e.Exception, "Unobserved task exception occurred");

            // Prevent the process from terminating
            e.SetObserved();
        }
    }

    private async Task CleanupOldReportsAsync()
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-30);
            var reportFiles = Directory.GetFiles(_errorReportsPath, "error_report_*.json");

            foreach (var file in reportFiles)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.CreationTimeUtc < cutoffDate)
                {
                    File.Delete(file);
                    _logger.LogDebug("Deleted old error report: {FilePath}", file);
                }
            }

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cleanup old error reports");
        }
    }
}

/// <summary>
/// Service for production crash reporting and telemetry.
/// </summary>
public interface ICrashReportingService
{
    Task ReportCrashAsync(Exception exception, string context);
    Task<bool> SendCrashReportAsync(CrashReport report);
}

/// <summary>
/// Implementation of crash reporting service.
/// </summary>
public class CrashReportingService : ICrashReportingService
{
    private readonly ILogger<CrashReportingService> _logger;
    private readonly ApplicationSettings _settings;

    public CrashReportingService(
        ILogger<CrashReportingService> logger,
        IOptions<ApplicationSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    public async Task ReportCrashAsync(Exception exception, string context)
    {
        try
        {
            var crashReport = new CrashReport
            {
                Id = Guid.NewGuid(),
                Timestamp = DateTime.UtcNow,
                ApplicationVersion = _settings.Version,
                Exception = exception.ToString(),
                Context = context,
                StackTrace = exception.StackTrace ?? string.Empty,
                MachineName = Environment.MachineName,
                OperatingSystem = Environment.OSVersion.ToString(),
                ProcessorCount = Environment.ProcessorCount,
                MemoryUsage = GC.GetTotalMemory(false)
            };

            await SendCrashReportAsync(crashReport);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to report crash");
        }
    }

    public async Task<bool> SendCrashReportAsync(CrashReport report)
    {
        try
        {
            // In a real implementation, this would send the report to a crash reporting service
            // For now, we'll save it locally
            var reportsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DirectorySnapshot", "CrashReports");

            Directory.CreateDirectory(reportsPath);

            var fileName = $"crash_report_{report.Timestamp:yyyyMMdd_HHmmss}_{report.Id:N}.json";
            var filePath = Path.Combine(reportsPath, fileName);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(report, options);
            await File.WriteAllTextAsync(filePath, json);

            _logger.LogInformation("Crash report saved locally: {FilePath}", filePath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send crash report");
            return false;
        }
    }
}

/// <summary>
/// Service for application telemetry collection.
/// </summary>
public interface ITelemetryService : IHostedService
{
    void TrackEvent(string eventName, Dictionary<string, string>? properties = null);
    void TrackMetric(string metricName, double value, Dictionary<string, string>? properties = null);
    void TrackException(Exception exception, Dictionary<string, string>? properties = null);
    Task FlushAsync();
}

/// <summary>
/// Implementation of telemetry service.
/// </summary>
public class TelemetryService : BackgroundService, ITelemetryService
{
    private readonly ILogger<TelemetryService> _logger;
    private readonly ConcurrentQueue<TelemetryEvent> _eventQueue;
    private readonly Timer _flushTimer;

    public TelemetryService(ILogger<TelemetryService> logger)
    {
        _logger = logger;
        _eventQueue = new ConcurrentQueue<TelemetryEvent>();
        _flushTimer = new Timer(FlushCallback, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    public void TrackEvent(string eventName, Dictionary<string, string>? properties = null)
    {
        var telemetryEvent = new TelemetryEvent
        {
            Type = TelemetryEventType.Event,
            Name = eventName,
            Timestamp = DateTime.UtcNow,
            Properties = properties ?? new Dictionary<string, string>()
        };

        _eventQueue.Enqueue(telemetryEvent);
        _logger.LogDebug("Telemetry event tracked: {EventName}", eventName);
    }

    public void TrackMetric(string metricName, double value, Dictionary<string, string>? properties = null)
    {
        var telemetryEvent = new TelemetryEvent
        {
            Type = TelemetryEventType.Metric,
            Name = metricName,
            Timestamp = DateTime.UtcNow,
            Value = value,
            Properties = properties ?? new Dictionary<string, string>()
        };

        _eventQueue.Enqueue(telemetryEvent);
        _logger.LogDebug("Telemetry metric tracked: {MetricName} = {Value}", metricName, value);
    }

    public void TrackException(Exception exception, Dictionary<string, string>? properties = null)
    {
        var telemetryEvent = new TelemetryEvent
        {
            Type = TelemetryEventType.Exception,
            Name = exception.GetType().Name,
            Timestamp = DateTime.UtcNow,
            Properties = properties ?? new Dictionary<string, string>(),
            Exception = exception.ToString()
        };

        _eventQueue.Enqueue(telemetryEvent);
        _logger.LogDebug("Telemetry exception tracked: {ExceptionType}", exception.GetType().Name);
    }

    public async Task FlushAsync()
    {
        var events = new List<TelemetryEvent>();
        while (_eventQueue.TryDequeue(out var telemetryEvent))
        {
            events.Add(telemetryEvent);
        }

        if (events.Any())
        {
            await SendTelemetryAsync(events);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Telemetry service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                await FlushAsync();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in telemetry service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private async void FlushCallback(object? state)
    {
        try
        {
            await FlushAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during telemetry flush");
        }
    }

    private async Task SendTelemetryAsync(List<TelemetryEvent> events)
    {
        try
        {
            // In a real implementation, this would send telemetry to a service like Application Insights
            // For now, we'll save it locally for debugging
            var telemetryPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DirectorySnapshot", "Telemetry");

            Directory.CreateDirectory(telemetryPath);

            var fileName = $"telemetry_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
            var filePath = Path.Combine(telemetryPath, fileName);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var json = JsonSerializer.Serialize(events, options);
            await File.WriteAllTextAsync(filePath, json);

            _logger.LogDebug("Telemetry data saved: {EventCount} events to {FilePath}", events.Count, filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send telemetry data");
        }
    }

    public override void Dispose()
    {
        _flushTimer?.Dispose();
        base.Dispose();
    }
}

// Data models

public record ErrorEntry
{
    public Guid Id { get; init; }
    public DateTime Timestamp { get; init; }
    public Exception Exception { get; init; } = null!;
    public string Context { get; init; } = string.Empty;
    public int ThreadId { get; init; }
    public int ProcessId { get; init; }
    public string MachineName { get; init; } = string.Empty;
}

public record ErrorReport
{
    public Guid Id { get; init; }
    public DateTime GeneratedAt { get; init; }
    public string ApplicationVersion { get; init; } = string.Empty;
    public string MachineName { get; init; } = string.Empty;
    public string OperatingSystem { get; init; } = string.Empty;
    public int ProcessorCount { get; init; }
    public double TotalMemoryGB { get; init; }
    public List<ErrorEntry> Errors { get; init; } = new();
    public Dictionary<string, int> ErrorSummary { get; init; } = new();
}

public record CrashReport
{
    public Guid Id { get; init; }
    public DateTime Timestamp { get; init; }
    public string ApplicationVersion { get; init; } = string.Empty;
    public string Exception { get; init; } = string.Empty;
    public string Context { get; init; } = string.Empty;
    public string StackTrace { get; init; } = string.Empty;
    public string MachineName { get; init; } = string.Empty;
    public string OperatingSystem { get; init; } = string.Empty;
    public int ProcessorCount { get; init; }
    public long MemoryUsage { get; init; }
}

public record TelemetryEvent
{
    public TelemetryEventType Type { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; }
    public double? Value { get; init; }
    public Dictionary<string, string> Properties { get; init; } = new();
    public string? Exception { get; init; }
}

public enum TelemetryEventType
{
    Event,
    Metric,
    Exception
}

public class UnhandledExceptionEventArgs : EventArgs
{
    public Exception Exception { get; }
    public bool IsTerminating { get; }

    public UnhandledExceptionEventArgs(Exception exception, bool isTerminating)
    {
        Exception = exception;
        IsTerminating = isTerminating;
    }
}