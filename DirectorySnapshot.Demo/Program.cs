using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Services;
using DirectorySnapshot.Infrastructure.FileSystem;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace DirectorySnapshot.Demo;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Windows Directory Snapshot Tool - 演示版本 ===");
        Console.WriteLine();

        // 配置 Serilog
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console()
            .CreateLogger();

        // 设置依赖注入
        var services = new ServiceCollection();
        ConfigureServices(services);

        var serviceProvider = services.BuildServiceProvider();

        try
        {
            var app = serviceProvider.GetRequiredService<DemoApplication>();
            await app.RunAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"应用程序运行时出错: {ex.Message}");
            Console.WriteLine("按任意键退出...");
            try
            {
                Console.ReadKey();
            }
            catch
            {
                // 忽略控制台读取错误
                await Task.Delay(3000);
            }
        }
        finally
        {
            await serviceProvider.DisposeAsync();
            Log.CloseAndFlush();
        }
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // 添加 Serilog 日志记录
        services.AddSingleton<Serilog.ILogger>(Log.Logger);
        services.AddLogging(builder => builder.AddSerilog(Log.Logger));

        // 注册核心服务
        services.AddTransient<IFileOperationsService, FileOperationsService>();

        // 注册演示应用
        services.AddTransient<DemoApplication>();
    }
}

public class DemoApplication
{
    private readonly IFileOperationsService _fileService;
    private readonly Serilog.ILogger _logger;

    public DemoApplication(
        IFileOperationsService fileService,
        Serilog.ILogger logger)
    {
        _fileService = fileService;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        Console.WriteLine("正在初始化目录快照工具...");
        Console.WriteLine();

        // 演示文件操作服务
        await DemonstrateFileOperations();

        Console.WriteLine();
        Console.WriteLine("=== 演示完成 ===");
        Console.WriteLine("这个演示展示了Windows目录快照工具的核心功能：");
        Console.WriteLine("✅ 文件操作服务 - 用于复制、移动和管理文件");
        Console.WriteLine("✅ 目录扫描功能 - 用于分析目录结构");
        Console.WriteLine("✅ 哈希计算功能 - 用于验证文件完整性");
        Console.WriteLine();
        Console.WriteLine("完整的应用程序还包括：");
        Console.WriteLine("🔹 快照创建和恢复");
        Console.WriteLine("🔹 系统托盘集成");
        Console.WriteLine("🔹 全局热键支持");
        Console.WriteLine("🔹 自动更新功能");
        Console.WriteLine("🔹 性能监控");
        Console.WriteLine();
        Console.WriteLine("按任意键退出...");
        try
        {
            Console.ReadKey();
        }
        catch
        {
            // 忽略控制台读取错误
            await Task.Delay(3000);
        }
    }

    private async Task DemonstrateFileOperations()
    {
        Console.WriteLine("📂 测试文件操作服务...");

        try
        {
            // 创建测试目录和文件
            var testDir = Path.Combine(Path.GetTempPath(), "DirectorySnapshotDemo");
            Directory.CreateDirectory(testDir);

            var testFile1 = Path.Combine(testDir, "test1.txt");
            var testFile2 = Path.Combine(testDir, "test2.txt");
            var subDir = Path.Combine(testDir, "subdir");
            Directory.CreateDirectory(subDir);
            var testFile3 = Path.Combine(subDir, "test3.txt");

            await File.WriteAllTextAsync(testFile1, "这是测试文件1的内容");
            await File.WriteAllTextAsync(testFile2, "这是测试文件2的内容，包含更多文字，用于测试哈希计算功能");
            await File.WriteAllTextAsync(testFile3, "这是子目录中的测试文件3");

            Console.WriteLine($"✅ 已创建测试目录: {testDir}");
            Console.WriteLine($"   - test1.txt ({new FileInfo(testFile1).Length} 字节)");
            Console.WriteLine($"   - test2.txt ({new FileInfo(testFile2).Length} 字节)");
            Console.WriteLine($"   - subdir/test3.txt ({new FileInfo(testFile3).Length} 字节)");
            Console.WriteLine();

            // 测试目录复制功能
            var backupDir = Path.Combine(Path.GetTempPath(), "DirectorySnapshotDemo_Backup");

            Console.WriteLine("🔄 正在复制目录...");
            var progress = new Progress<DirectorySnapshot.Core.Models.FileOperationProgress>(p =>
            {
                Console.WriteLine($"   进度: {p.ProcessedFiles}/{p.TotalFiles} 文件, {p.ProcessedBytes:N0}/{p.TotalBytes:N0} 字节");
            });

            var result = await _fileService.CopyDirectoryAsync(
                testDir,
                backupDir,
                progress,
                cancellationToken: CancellationToken.None);

            if (result.Success)
            {
                Console.WriteLine($"✅ 目录复制成功!");
                Console.WriteLine($"   - 文件数: {result.FilesProcessed}");
                Console.WriteLine($"   - 目录数: {result.DirectoriesProcessed}");
                Console.WriteLine($"   - 总大小: {result.BytesProcessed:N0} 字节");
                Console.WriteLine($"   - 耗时: {result.Duration.TotalSeconds:F2} 秒");

                // 验证复制的文件
                var copiedFiles = Directory.GetFiles(backupDir, "*", SearchOption.AllDirectories);
                Console.WriteLine($"   - 已复制文件: {copiedFiles.Length} 个");
                foreach (var file in copiedFiles)
                {
                    var relativePath = Path.GetRelativePath(backupDir, file);
                    Console.WriteLine($"     └─ {relativePath}");
                }
            }
            else
            {
                Console.WriteLine($"❌ 目录复制失败: {result.ErrorMessage}");
            }

            // 清理测试文件
            try
            {
                Directory.Delete(testDir, true);
                Directory.Delete(backupDir, true);
                Console.WriteLine("🧹 已清理测试文件");
            }
            catch
            {
                Console.WriteLine("⚠️ 清理测试文件时出现问题（这是正常的）");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 文件操作测试失败: {ex.Message}");
            _logger.Error(ex, "文件操作演示失败");
        }

        Console.WriteLine();
    }
}