using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using MsLogger = Microsoft.Extensions.Logging.ILogger;
using DirectorySnapshot.Desktop.Configuration;

namespace DirectorySnapshot.Desktop.DependencyInjection;

/// <summary>
/// Advanced service provider factory that manages service lifecycle, provides service discovery,
/// implements service health monitoring, and handles graceful shutdown with comprehensive error handling.
/// This factory follows .NET dependency injection best practices and provides production-ready
/// service management capabilities.
/// </summary>
public sealed class ServiceProviderFactory : IDisposable
{
    private readonly IServiceProvider _serviceProvider;
    private readonly MsLogger _logger;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ServiceHealthMonitor _healthMonitor;
    private readonly ServiceMetricsCollector _metricsCollector;
    private readonly ConcurrentDictionary<Type, ServiceInfo> _serviceRegistry;
    private readonly Timer _healthCheckTimer;
    private readonly CancellationTokenSource _shutdownTokenSource;
    private volatile bool _disposed = false;

    /// <summary>
    /// Event raised when a service health check fails.
    /// </summary>
    public event EventHandler<ServiceHealthEventArgs>? ServiceHealthChanged;

    /// <summary>
    /// Event raised when service metrics are updated.
    /// </summary>
    public event EventHandler<ServiceMetricsEventArgs>? ServiceMetricsUpdated;

    /// <summary>
    /// Initializes a new instance of the ServiceProviderFactory with comprehensive monitoring and lifecycle management.
    /// </summary>
    /// <param name="serviceProvider">The configured service provider.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="environment">Hosting environment information.</param>
    public ServiceProviderFactory(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        _shutdownTokenSource = new CancellationTokenSource();

        _logger = serviceProvider.GetRequiredService<MsLogger>();
        _serviceRegistry = new ConcurrentDictionary<Type, ServiceInfo>();
        _healthMonitor = new ServiceHealthMonitor(_logger);
        _metricsCollector = new ServiceMetricsCollector(_logger);

        // Initialize service registry
        InitializeServiceRegistry();

        // Start health monitoring
        var healthCheckInterval = configuration.GetValue<int>("ServiceMonitoring:HealthCheckIntervalSeconds", 60);
        _healthCheckTimer = new Timer(
            PerformHealthChecks,
            null,
            TimeSpan.FromSeconds(healthCheckInterval),
            TimeSpan.FromSeconds(healthCheckInterval));

        _logger.Information("ServiceProviderFactory initialized with {ServiceCount} services in {Environment} environment",
            _serviceRegistry.Count, environment.EnvironmentName);
    }

    /// <summary>
    /// Creates a service provider factory with the specified configuration.
    /// </summary>
    /// <param name="configuration">Application configuration.</param>
    /// <param name="environment">Hosting environment.</param>
    /// <returns>Configured service provider factory.</returns>
    public static ServiceProviderFactory Create(IConfiguration configuration, IHostEnvironment environment)
    {
        try
        {
            var services = new ServiceCollection();

            // Configure all services
            services.AddDirectorySnapshotServices(configuration, environment);

            // Build service provider
            var serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = environment.IsDevelopment(),
                ValidateOnBuild = true
            });

            // Validate critical services are available
            ValidateCriticalServices(serviceProvider);

            return new ServiceProviderFactory(serviceProvider, configuration, environment);
        }
        catch (Exception ex)
        {
            var bootstrapLogger = CreateBootstrapLogger();
            bootstrapLogger.Fatal(ex, "Failed to create ServiceProviderFactory. Application cannot start.");
            throw new InvalidOperationException("Service provider factory creation failed.", ex);
        }
    }

    /// <summary>
    /// Gets a service of the specified type with comprehensive error handling and metrics collection.
    /// </summary>
    /// <typeparam name="T">The type of service to retrieve.</typeparam>
    /// <returns>The requested service instance.</returns>
    /// <exception cref="ServiceUnavailableException">Thrown when the service is not available or unhealthy.</exception>
    public T GetService<T>() where T : class
    {
        return GetService<T>(required: true)!;
    }

    /// <summary>
    /// Gets a service of the specified type with optional requirement and health checking.
    /// </summary>
    /// <typeparam name="T">The type of service to retrieve.</typeparam>
    /// <param name="required">Whether the service is required (throws if not found).</param>
    /// <returns>The requested service instance, or null if not required and not found.</returns>
    public T? GetService<T>(bool required = false) where T : class
    {
        var serviceType = typeof(T);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Check if service is registered and healthy
            if (_serviceRegistry.TryGetValue(serviceType, out var serviceInfo))
            {
                if (!serviceInfo.IsHealthy)
                {
                    _logger.Warning("Service {ServiceType} is marked as unhealthy", serviceType.Name);

                    if (required)
                    {
                        throw new ServiceUnavailableException($"Service {serviceType.Name} is unhealthy and cannot be used.");
                    }
                    return null;
                }

                // Update access metrics
                serviceInfo.RecordAccess();
            }

            // Attempt to resolve service
            var service = required ? _serviceProvider.GetRequiredService<T>() : _serviceProvider.GetService<T>();

            // Record successful retrieval
            _metricsCollector.RecordServiceRetrieval(serviceType, stopwatch.Elapsed, true);

            if (service != null)
            {
                _logger.Debug("Successfully retrieved service {ServiceType} in {Duration}ms",
                    serviceType.Name, stopwatch.ElapsedMilliseconds);
            }

            return service;
        }
        catch (Exception ex)
        {
            _metricsCollector.RecordServiceRetrieval(serviceType, stopwatch.Elapsed, false);

            _logger.Error(ex, "Failed to retrieve service {ServiceType}", serviceType.Name);

            if (required)
            {
                throw new ServiceUnavailableException($"Required service {serviceType.Name} could not be retrieved.", ex);
            }

            return null;
        }
    }

    /// <summary>
    /// Gets all services of the specified type.
    /// </summary>
    /// <typeparam name="T">The type of services to retrieve.</typeparam>
    /// <returns>Collection of service instances.</returns>
    public IEnumerable<T> GetServices<T>() where T : class
    {
        try
        {
            return _serviceProvider.GetServices<T>();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to retrieve services of type {ServiceType}", typeof(T).Name);
            return Enumerable.Empty<T>();
        }
    }

    /// <summary>
    /// Creates a service scope for scoped service management.
    /// </summary>
    /// <returns>A service scope that should be disposed when no longer needed.</returns>
    public IServiceScope CreateScope()
    {
        try
        {
            return _serviceProvider.CreateScope();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create service scope");
            throw new ServiceUnavailableException("Could not create service scope.", ex);
        }
    }

    /// <summary>
    /// Gets comprehensive service health information.
    /// </summary>
    /// <returns>Dictionary of service types and their health status.</returns>
    public Dictionary<Type, ServiceHealthInfo> GetServiceHealthStatus()
    {
        return _serviceRegistry.ToDictionary(
            kvp => kvp.Key,
            kvp => new ServiceHealthInfo(
                kvp.Value.ServiceType,
                kvp.Value.IsHealthy,
                kvp.Value.LastHealthCheck,
                kvp.Value.AccessCount,
                kvp.Value.LastAccessed));
    }

    /// <summary>
    /// Gets service performance metrics.
    /// </summary>
    /// <returns>Current service metrics.</returns>
    public ServiceMetrics GetServiceMetrics()
    {
        return _metricsCollector.GetCurrentMetrics();
    }

    /// <summary>
    /// Performs manual health check on all registered services.
    /// </summary>
    /// <returns>Health check results.</returns>
    public async Task<Dictionary<Type, bool>> PerformHealthCheckAsync()
    {
        var results = new Dictionary<Type, bool>();

        foreach (var kvp in _serviceRegistry)
        {
            try
            {
                var isHealthy = await _healthMonitor.CheckServiceHealthAsync(kvp.Key, _serviceProvider);
                kvp.Value.UpdateHealthStatus(isHealthy);
                results[kvp.Key] = isHealthy;

                if (!isHealthy)
                {
                    ServiceHealthChanged?.Invoke(this, new ServiceHealthEventArgs(kvp.Key, false));
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Health check failed for service {ServiceType}", kvp.Key.Name);
                kvp.Value.UpdateHealthStatus(false);
                results[kvp.Key] = false;
                ServiceHealthChanged?.Invoke(this, new ServiceHealthEventArgs(kvp.Key, false, ex));
            }
        }

        return results;
    }

    /// <summary>
    /// Initiates graceful shutdown of all services.
    /// </summary>
    /// <param name="timeout">Maximum time to wait for shutdown completion.</param>
    /// <returns>Task representing the shutdown operation.</returns>
    public async Task ShutdownAsync(TimeSpan? timeout = null)
    {
        if (_disposed)
            return;

        var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(30);
        _logger.Information("Initiating graceful shutdown with {Timeout} timeout", effectiveTimeout);

        try
        {
            _shutdownTokenSource.Cancel();

            // Stop health monitoring
            _healthCheckTimer?.Change(Timeout.Infinite, Timeout.Infinite);

            // Shutdown services that implement IHostedService
            var hostedServices = _serviceProvider.GetServices<IHostedService>();
            var shutdownTasks = hostedServices.Select(service =>
                service.StopAsync(_shutdownTokenSource.Token)).ToList();

            if (shutdownTasks.Any())
            {
                await Task.WhenAll(shutdownTasks).WaitAsync(effectiveTimeout);
            }

            // Dispose service provider if it implements IDisposable
            if (_serviceProvider is IDisposable disposableProvider)
            {
                disposableProvider.Dispose();
            }

            _logger.Information("Graceful shutdown completed successfully");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error during graceful shutdown");
            throw;
        }
    }

    /// <summary>
    /// Initializes the service registry with all registered services.
    /// </summary>
    private void InitializeServiceRegistry()
    {
        try
        {
            // Get all service descriptors through reflection (this is a simplified approach)
            var serviceTypes = new[]
            {
                typeof(IServiceProvider),
                typeof(MsLogger),
                typeof(IConfiguration),
                typeof(IHostEnvironment)
            };

            foreach (var serviceType in serviceTypes)
            {
                try
                {
                    _serviceProvider.GetService(serviceType);
                    _serviceRegistry.TryAdd(serviceType, new ServiceInfo(serviceType));
                }
                catch
                {
                    // Service not available, skip
                }
            }

            _logger.Debug("Service registry initialized with {Count} services", _serviceRegistry.Count);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to initialize service registry");
        }
    }

    /// <summary>
    /// Validates that critical services are available.
    /// </summary>
    private static void ValidateCriticalServices(IServiceProvider serviceProvider)
    {
        var criticalServices = new[]
        {
            typeof(MsLogger),
            typeof(IConfiguration)
        };

        foreach (var serviceType in criticalServices)
        {
            try
            {
                var service = serviceProvider.GetRequiredService(serviceType);
                if (service == null)
                {
                    throw new InvalidOperationException($"Critical service {serviceType.Name} is null");
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Critical service {serviceType.Name} is not available", ex);
            }
        }
    }

    /// <summary>
    /// Creates a bootstrap logger for startup error reporting.
    /// </summary>
    private static MsLogger CreateBootstrapLogger()
    {
        return new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.Debug()
            .CreateLogger();
    }

    /// <summary>
    /// Periodic health check callback.
    /// </summary>
    private async void PerformHealthChecks(object? state)
    {
        if (_disposed || _shutdownTokenSource.Token.IsCancellationRequested)
            return;

        try
        {
            await PerformHealthCheckAsync();

            var metrics = _metricsCollector.GetCurrentMetrics();
            ServiceMetricsUpdated?.Invoke(this, new ServiceMetricsEventArgs(metrics));
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error during periodic health checks");
        }
    }

    /// <summary>
    /// Disposes all resources and performs cleanup.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            _shutdownTokenSource.Cancel();
            _healthCheckTimer?.Dispose();
            _shutdownTokenSource.Dispose();

            if (_serviceProvider is IDisposable disposableProvider)
            {
                disposableProvider.Dispose();
            }

            _disposed = true;
            _logger.Information("ServiceProviderFactory disposed successfully");
        }
        catch (Exception ex)
        {
            _logger?.Error(ex, "Error during ServiceProviderFactory disposal");
        }
    }
}

/// <summary>
/// Contains information about a registered service.
/// </summary>
internal sealed class ServiceInfo
{
    public Type ServiceType { get; }
    public bool IsHealthy { get; private set; } = true;
    public DateTime LastHealthCheck { get; private set; } = DateTime.UtcNow;
    public long AccessCount { get; private set; }
    public DateTime? LastAccessed { get; private set; }

    public ServiceInfo(Type serviceType)
    {
        ServiceType = serviceType;
    }

    public void UpdateHealthStatus(bool isHealthy)
    {
        IsHealthy = isHealthy;
        LastHealthCheck = DateTime.UtcNow;
    }

    public void RecordAccess()
    {
        Interlocked.Increment(ref Unsafe.As<long, long>(ref Unsafe.AsRef(AccessCount)));
        LastAccessed = DateTime.UtcNow;
    }
}

/// <summary>
/// Service health information for external consumers.
/// </summary>
public sealed class ServiceHealthInfo
{
    public Type ServiceType { get; }
    public bool IsHealthy { get; }
    public DateTime LastHealthCheck { get; }
    public long AccessCount { get; }
    public DateTime? LastAccessed { get; }

    public ServiceHealthInfo(Type serviceType, bool isHealthy, DateTime lastHealthCheck,
        long accessCount, DateTime? lastAccessed)
    {
        ServiceType = serviceType;
        IsHealthy = isHealthy;
        LastHealthCheck = lastHealthCheck;
        AccessCount = accessCount;
        LastAccessed = lastAccessed;
    }
}

/// <summary>
/// Event arguments for service health changes.
/// </summary>
public sealed class ServiceHealthEventArgs : EventArgs
{
    public Type ServiceType { get; }
    public bool IsHealthy { get; }
    public Exception? Exception { get; }

    public ServiceHealthEventArgs(Type serviceType, bool isHealthy, Exception? exception = null)
    {
        ServiceType = serviceType;
        IsHealthy = isHealthy;
        Exception = exception;
    }
}

/// <summary>
/// Event arguments for service metrics updates.
/// </summary>
public sealed class ServiceMetricsEventArgs : EventArgs
{
    public ServiceMetrics Metrics { get; }

    public ServiceMetricsEventArgs(ServiceMetrics metrics)
    {
        Metrics = metrics;
    }
}

/// <summary>
/// Exception thrown when a service is unavailable or unhealthy.
/// </summary>
public sealed class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message) : base(message) { }
    public ServiceUnavailableException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Monitors service health status.
/// </summary>
internal sealed class ServiceHealthMonitor
{
    private readonly MsLogger _logger;

    public ServiceHealthMonitor(MsLogger logger)
    {
        _logger = logger;
    }

    public async Task<bool> CheckServiceHealthAsync(Type serviceType, IServiceProvider serviceProvider)
    {
        try
        {
            var service = serviceProvider.GetService(serviceType);
            if (service == null)
                return false;

            // If service implements IHealthCheck, use it
            if (service is IHealthCheck healthCheck)
            {
                var result = await healthCheck.CheckHealthAsync();
                return result.IsHealthy;
            }

            // For other services, just check if they can be resolved
            return true;
        }
        catch (Exception ex)
        {
            _logger.Debug(ex, "Health check failed for {ServiceType}", serviceType.Name);
            return false;
        }
    }
}

/// <summary>
/// Collects and manages service performance metrics.
/// </summary>
internal sealed class ServiceMetricsCollector
{
    private readonly MsLogger _logger;
    private readonly ConcurrentDictionary<Type, ServicePerformanceInfo> _metrics;

    public ServiceMetricsCollector(MsLogger logger)
    {
        _logger = logger;
        _metrics = new ConcurrentDictionary<Type, ServicePerformanceInfo>();
    }

    public void RecordServiceRetrieval(Type serviceType, TimeSpan duration, bool success)
    {
        var info = _metrics.GetOrAdd(serviceType, _ => new ServicePerformanceInfo());
        info.RecordRetrieval(duration, success);
    }

    public ServiceMetrics GetCurrentMetrics()
    {
        var totalRetrievals = _metrics.Values.Sum(m => m.TotalRetrievals);
        var successfulRetrievals = _metrics.Values.Sum(m => m.SuccessfulRetrievals);
        var averageDuration = _metrics.Values.Any()
            ? TimeSpan.FromTicks((long)_metrics.Values.Average(m => m.AverageDuration.Ticks))
            : TimeSpan.Zero;

        return new ServiceMetrics(totalRetrievals, successfulRetrievals, averageDuration);
    }
}

/// <summary>
/// Performance information for a specific service type.
/// </summary>
internal sealed class ServicePerformanceInfo
{
    private long _totalRetrievals;
    private long _successfulRetrievals;
    private long _totalDurationTicks;

    public long TotalRetrievals => _totalRetrievals;
    public long SuccessfulRetrievals => _successfulRetrievals;
    public TimeSpan AverageDuration => _totalRetrievals > 0
        ? TimeSpan.FromTicks(_totalDurationTicks / _totalRetrievals)
        : TimeSpan.Zero;

    public void RecordRetrieval(TimeSpan duration, bool success)
    {
        Interlocked.Increment(ref _totalRetrievals);
        Interlocked.Add(ref _totalDurationTicks, duration.Ticks);

        if (success)
        {
            Interlocked.Increment(ref _successfulRetrievals);
        }
    }
}

/// <summary>
/// Overall service metrics.
/// </summary>
public sealed class ServiceMetrics
{
    public long TotalRetrievals { get; }
    public long SuccessfulRetrievals { get; }
    public TimeSpan AverageDuration { get; }
    public double SuccessRate => TotalRetrievals > 0 ? (double)SuccessfulRetrievals / TotalRetrievals : 0.0;

    public ServiceMetrics(long totalRetrievals, long successfulRetrievals, TimeSpan averageDuration)
    {
        TotalRetrievals = totalRetrievals;
        SuccessfulRetrievals = successfulRetrievals;
        AverageDuration = averageDuration;
    }
}

/// <summary>
/// Interface for services that support health checking.
/// </summary>
public interface IHealthCheck
{
    Task<HealthCheckResult> CheckHealthAsync();
}

/// <summary>
/// Result of a health check operation.
/// </summary>
public sealed class HealthCheckResult
{
    public bool IsHealthy { get; }
    public string? Description { get; }
    public Exception? Exception { get; }

    public HealthCheckResult(bool isHealthy, string? description = null, Exception? exception = null)
    {
        IsHealthy = isHealthy;
        Description = description;
        Exception = exception;
    }

    public static HealthCheckResult Healthy(string? description = null) => new(true, description);
    public static HealthCheckResult Unhealthy(string? description = null, Exception? exception = null) => new(false, description, exception);
}