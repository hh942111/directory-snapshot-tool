using BenchmarkDotNet.Running;
using DirectorySnapshot.PerformanceTests.Benchmarks;

namespace DirectorySnapshot.PerformanceTests;

/// <summary>
/// Performance test runner for DirectorySnapshot services
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Directory Snapshot Performance Tests");
        Console.WriteLine("====================================");

        if (args.Length > 0 && args[0] == "--list")
        {
            Console.WriteLine("Available benchmarks:");
            Console.WriteLine("- FileOperationsBenchmarks");
            Console.WriteLine();
            Console.WriteLine("Usage: dotnet run [benchmark_name]");
            Console.WriteLine("Example: dotnet run FileOperationsBenchmarks");
            Console.WriteLine("Run all: dotnet run");
            return;
        }

        if (args.Length > 0)
        {
            switch (args[0].ToLowerInvariant())
            {
                case "fileoperations":
                case "fileoperationsbenchmarks":
                    BenchmarkRunner.Run<FileOperationsBenchmarks>();
                    break;
                default:
                    Console.WriteLine($"Unknown benchmark: {args[0]}");
                    Console.WriteLine("Use --list to see available benchmarks");
                    break;
            }
        }
        else
        {
            // Run all benchmarks
            Console.WriteLine("Running all benchmarks...");
            BenchmarkRunner.Run<FileOperationsBenchmarks>();
        }
    }
}