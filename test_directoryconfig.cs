using System;
using DirectorySnapshot.Core.Models;

// Simple test of DirectoryConfiguration functionality
var tempDir = Path.GetTempPath();
var config = new DirectoryConfiguration("Test Config", tempDir);

Console.WriteLine($"Created: {config}");
Console.WriteLine($"ID: {config.Id}");
Console.WriteLine($"Name: {config.Name}");
Console.WriteLine($"Path: {config.Path}");
Console.WriteLine($"IsActive: {config.IsActive}");
Console.WriteLine($"HasSnapshots: {config.HasSnapshots}");

// Test ignore patterns
config.AddIgnorePattern("*.tmp");
config.AddIgnorePattern("bin/*");
config.AddIgnorePattern("obj/*");

Console.WriteLine($"Ignore patterns: {string.Join(", ", config.IgnorePatterns)}");

// Test cloning
var clone = config.Clone();
Console.WriteLine($"Clone equals original: {config.Equals(clone)}");

Console.WriteLine("DirectoryConfiguration model test completed successfully!");