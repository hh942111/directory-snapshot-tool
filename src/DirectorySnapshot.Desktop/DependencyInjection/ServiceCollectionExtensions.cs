using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using MsLogger = Microsoft.Extensions.Logging.ILogger;
using Serilog.Events;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Services;
using DirectorySnapshot.Infrastructure.Hotkeys;
using DirectorySnapshot.Infrastructure.FileSystem;
using DirectorySnapshot.Infrastructure.Storage;
using DirectorySnapshot.UI.Services;
using DirectorySnapshot.Desktop.ViewModels;
using DirectorySnapshot.Desktop.Services;
using DirectorySnapshot.Desktop.Configuration;

namespace DirectorySnapshot.Desktop.DependencyInjection;

/// <summary>
/// Provides comprehensive dependency injection configuration for the DirectorySnapshot Desktop application.
/// This class implements .NET dependency injection best practices including service lifecycle management,
/// configuration validation, health checks, environment-specific configurations, and performance monitoring.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds all DirectorySnapshot services to the service collection with proper lifecycle management
    /// and configuration validation.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="environment">The hosting environment information.</param>
    /// <returns>The configured service collection for method chaining.</returns>
    public static IServiceCollection AddDirectorySnapshotServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        try
        {
            // Configure and validate application settings
            services.AddApplicationConfiguration(configuration);

            // Configure Serilog logging with environment-specific settings
            services.AddSerilogLogging(configuration, environment);

            // Register core business services
            services.AddCoreServices(configuration);

            // Register infrastructure services (File system, hotkeys, storage)
            services.AddInfrastructureServices(configuration);

            // Register UI services (ViewModels, system tray, dialogs)
            services.AddUIServices();

            // Add health checks for critical dependencies
            services.AddHealthChecks(configuration);

            // Add performance monitoring and diagnostics
            services.AddPerformanceMonitoring(environment);

            // Add service discovery and auto-registration features
            services.AddServiceDiscovery();

            // Configure environment-specific services
            services.AddEnvironmentSpecificServices(environment);

            // Validate service registration completeness
            services.ValidateServiceRegistrations();

            return services;
        }
        catch (Exception ex)
        {
            var logger = CreateBootstrapLogger();
            logger.Fatal(ex, "Critical error during service configuration. Application cannot start.");
            throw new InvalidOperationException("Service configuration failed. See inner exception for details.", ex);
        }
    }

    /// <summary>
    /// Configures application settings with validation and binding.
    /// </summary>
    private static IServiceCollection AddApplicationConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind and validate application settings
        services.Configure<ApplicationSettings>(configuration.GetSection("Application"));
        services.Configure<SnapshotSettings>(configuration.GetSection("Snapshot"));
        services.Configure<HotkeySettings>(configuration.GetSection("Hotkeys"));
        services.Configure<UISettings>(configuration.GetSection("UI"));
        services.Configure<StorageSettings>(configuration.GetSection("Storage"));
        services.Configure<PerformanceSettings>(configuration.GetSection("Performance"));

        // Register configuration validation
        services.AddSingleton<IValidateOptions<ApplicationSettings>, ApplicationSettingsValidator>();
        services.AddSingleton<IValidateOptions<SnapshotSettings>, SnapshotSettingsValidator>();
        services.AddSingleton<IValidateOptions<HotkeySettings>, HotkeySettingsValidator>();

        // Add configuration change monitoring
        services.AddSingleton<IConfigurationMonitorService, ConfigurationMonitorService>();

        return services;
    }

    /// <summary>
    /// Configures Serilog logging with environment-specific settings and structured logging.
    /// </summary>
    private static IServiceCollection AddSerilogLogging(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // Create Serilog logger configuration
        var loggerConfiguration = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "DirectorySnapshot.Desktop")
            .Enrich.WithProperty("Version", Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "Unknown")
            .Enrich.WithProperty("Environment", environment.EnvironmentName)
            .Enrich.WithProperty("MachineName", Environment.MachineName)
            .Enrich.WithProperty("ProcessId", Environment.ProcessId);

        // Environment-specific logging configuration
        if (environment.IsDevelopment())
        {
            loggerConfiguration
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .WriteTo.Console(outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
                .WriteTo.Debug();
        }
        else
        {
            loggerConfiguration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Error);
        }

        // Add file logging for all environments
        var logPath = configuration.GetValue<string>("Logging:FilePath") ??
                     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                 "DirectorySnapshot", "Logs", "application-.log");

        loggerConfiguration.WriteTo.File(
            logPath,
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}");

        // Create and register logger
        var logger = loggerConfiguration.CreateLogger();
        Log.Logger = logger;

        services.AddLogging(builder => builder.ClearProviders().AddSerilog(logger));
        services.AddSingleton<MsLogger>(logger);

        return services;
    }

    /// <summary>
    /// Registers core business services with appropriate lifetimes.
    /// </summary>
    private static IServiceCollection AddCoreServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Core business services - typically scoped for WPF applications
        services.AddScoped<ISnapshotService, SnapshotService>();
        services.AddScoped<IDirectoryConfigService, DirectoryConfigService>();
        services.AddSingleton<IScreenshotService, ScreenshotService>();

        // File operations service - singleton for performance
        services.AddSingleton<IFileOperationsService, FileOperationsService>();

        // Configuration services
        // IConfigurationService is replaced with IApplicationConfigService from Core

        return services;
    }

    /// <summary>
    /// Registers infrastructure services for system-level operations.
    /// </summary>
    private static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Hotkey service - singleton as it manages global system resources
        services.AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>();
        services.AddSingleton<IHotkeyService, HotkeyService>();

        // Storage services - singleton for performance and caching
        services.AddSingleton<IJsonStorageService, JsonStorageService>();
        services.AddSingleton<IStorageService, StorageService>();

        // Screenshot capture service - singleton for resource management
        services.AddSingleton<IScreenshotCaptureService, ScreenshotCaptureService>();

        // System integration services
        services.AddSingleton<ISystemTrayService, SystemTrayService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IUpdateService, UpdateService>();

        // Add Windows-specific services
        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<IWindowsClipboardService, WindowsClipboardService>();
            services.AddSingleton<IWindowsRegistryService, WindowsRegistryService>();
        }

        return services;
    }

    /// <summary>
    /// Registers UI services including ViewModels and dialog services.
    /// </summary>
    private static IServiceCollection AddUIServices(this IServiceCollection services)
    {
        // Settings service - singleton for configuration persistence
        services.AddSingleton<ISettingsService, SettingsService>();

        // ViewModels - transient as they represent UI state
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<SnapshotListViewModel>();
        services.AddTransient<DirectoryConfigViewModel>();
        services.AddTransient<HotkeyConfigurationViewModel>();

        // Dialog services - singleton for consistent behavior
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<IMessageBoxService, MessageBoxService>();

        // UI utilities - singleton for performance
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<ILocalizationService, LocalizationService>();

        return services;
    }

    /// <summary>
    /// Adds health checks for critical application dependencies.
    /// </summary>
    private static IServiceCollection AddHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database")
            .AddCheck<FileSystemHealthCheck>("filesystem")
            .AddCheck<HotkeyServiceHealthCheck>("hotkeys")
            .AddCheck<MemoryHealthCheck>("memory");

        // Add health check UI in development
        services.AddSingleton<IHealthCheckService, HealthCheckService>();

        return services;
    }

    /// <summary>
    /// Adds performance monitoring and diagnostics support.
    /// </summary>
    private static IServiceCollection AddPerformanceMonitoring(
        this IServiceCollection services,
        IHostEnvironment environment)
    {
        // Performance counters and monitoring
        services.AddSingleton<IPerformanceMonitorService, PerformanceMonitorService>();
        services.AddSingleton<IMetricsCollectorService, MetricsCollectorService>();

        // Memory management and monitoring
        services.AddSingleton<IMemoryMonitorService, MemoryMonitorService>();
        services.AddSingleton<IGarbageCollectionService, GarbageCollectionService>();

        // Application lifetime management
        services.AddSingleton<IApplicationLifetimeService, ApplicationLifetimeService>();

        // Add development-specific diagnostics
        if (environment.IsDevelopment())
        {
            services.AddSingleton<IDevelopmentDiagnosticsService, DevelopmentDiagnosticsService>();
        }

        return services;
    }

    /// <summary>
    /// Adds service discovery and automatic registration features.
    /// </summary>
    private static IServiceCollection AddServiceDiscovery(this IServiceCollection services)
    {
        // Auto-register services from assemblies
        var assemblies = new[]
        {
            Assembly.GetExecutingAssembly(), // Desktop
            Assembly.GetAssembly(typeof(ISnapshotService)), // Core
            Assembly.GetAssembly(typeof(GlobalHotkeyService)), // Infrastructure
            Assembly.GetAssembly(typeof(ISettingsService)) // UI
        }.Where(a => a != null).Cast<Assembly>().ToArray();

        foreach (var assembly in assemblies)
        {
            services.RegisterServicesFromAssembly(assembly);
        }

        return services;
    }

    /// <summary>
    /// Configures environment-specific services.
    /// </summary>
    private static IServiceCollection AddEnvironmentSpecificServices(
        this IServiceCollection services,
        IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            // Development-specific services
            services.AddSingleton<IDeveloperToolsService, DeveloperToolsService>();
            services.AddSingleton<IDebugService, DebugService>();
        }
        else if (environment.IsProduction())
        {
            // Production-specific services
            services.AddSingleton<ITelemetryService, TelemetryService>();
            services.AddSingleton<ICrashReportingService, CrashReportingService>();
        }

        return services;
    }

    /// <summary>
    /// Automatically registers services from an assembly based on naming conventions.
    /// </summary>
    private static void RegisterServicesFromAssembly(this IServiceCollection services, Assembly assembly)
    {
        var serviceTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t => t.Name.EndsWith("Service") || t.GetInterfaces().Any(i => i.Name.EndsWith("Service")))
            .ToList();

        foreach (var serviceType in serviceTypes)
        {
            var interfaces = serviceType.GetInterfaces()
                .Where(i => i.Name.StartsWith("I") && i.Name.EndsWith("Service"))
                .ToList();

            foreach (var interfaceType in interfaces)
            {
                // Determine service lifetime based on naming convention or attributes
                var lifetime = DetermineServiceLifetime(serviceType);

                // Only register if not already registered
                if (!services.Any(d => d.ServiceType == interfaceType))
                {
                    services.Add(ServiceDescriptor.Describe(interfaceType, serviceType, lifetime));
                }
            }
        }
    }

    /// <summary>
    /// Determines the appropriate service lifetime based on type characteristics.
    /// </summary>
    private static ServiceLifetime DetermineServiceLifetime(Type serviceType)
    {
        // Check for lifetime attributes
        var lifetimeAttribute = serviceType.GetCustomAttribute<ServiceLifetimeAttribute>();
        if (lifetimeAttribute != null)
        {
            return lifetimeAttribute.Lifetime;
        }

        // Default lifetime based on naming and type conventions
        var typeName = serviceType.Name;

        // Singleton services (system resources, caches, managers)
        if (typeName.Contains("Manager") || typeName.Contains("Cache") ||
            typeName.Contains("Monitor") || typeName.Contains("Registry") ||
            typeName.Contains("Global") || typeName.Contains("System"))
        {
            return ServiceLifetime.Singleton;
        }

        // Transient services (ViewModels, factories, builders)
        if (typeName.Contains("ViewModel") || typeName.Contains("Factory") ||
            typeName.Contains("Builder") || typeName.Contains("Creator"))
        {
            return ServiceLifetime.Transient;
        }

        // Default to scoped for business services
        return ServiceLifetime.Scoped;
    }

    /// <summary>
    /// Validates that all required services are properly registered.
    /// </summary>
    private static void ValidateServiceRegistrations(this IServiceCollection services)
    {
        var requiredServices = new[]
        {
            typeof(ISnapshotService),
            typeof(IDirectoryConfigService),
            typeof(IScreenshotService),
            typeof(IHotkeyService),
            typeof(ISettingsService),
            typeof(MsLogger)
        };

        var missingServices = requiredServices
            .Where(serviceType => !services.Any(d => d.ServiceType == serviceType))
            .ToList();

        if (missingServices.Any())
        {
            var missingServiceNames = string.Join(", ", missingServices.Select(t => t.Name));
            throw new InvalidOperationException($"Required services not registered: {missingServiceNames}");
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
}

/// <summary>
/// Attribute to specify service lifetime for automatic registration.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class ServiceLifetimeAttribute : Attribute
{
    public ServiceLifetime Lifetime { get; }

    public ServiceLifetimeAttribute(ServiceLifetime lifetime)
    {
        Lifetime = lifetime;
    }
}

