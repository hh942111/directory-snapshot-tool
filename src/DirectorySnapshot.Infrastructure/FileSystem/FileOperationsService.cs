using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Hashing;
using System.Security.Cryptography;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Models;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.Logging;
using Serilog;

namespace DirectorySnapshot.Infrastructure.FileSystem
{
    /// <summary>
    /// Service for performing file and directory operations with progress reporting and error handling
    /// </summary>
    public class FileOperationsService : IFileOperationsService
    {
        private readonly ILogger<FileOperationsService> _logger;
        private const int DefaultBufferSize = 81920; // 80KB buffer
        private const int MaxRetryAttempts = 3;
        private const int RetryDelayMs = 1000;
        private static readonly int MaxConcurrentOperations = Environment.ProcessorCount * 2;

        /// <summary>
        /// Initializes a new instance of the <see cref="FileOperationsService"/> class
        /// </summary>
        /// <param name="logger">Logger instance</param>
        public FileOperationsService(ILogger<FileOperationsService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public async Task<FileOperationResult> CopyDirectoryAsync(
            string sourceDirectory,
            string destinationDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            bool overwrite = true,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory))
                throw new ArgumentException("Source directory cannot be null or whitespace.", nameof(sourceDirectory));
            if (string.IsNullOrWhiteSpace(destinationDirectory))
                throw new ArgumentException("Destination directory cannot be null or whitespace.", nameof(destinationDirectory));

            var stopwatch = Stopwatch.StartNew();
            var result = new FileOperationResult();

            try
            {
                _logger.LogInformation("Starting directory copy from {Source} to {Destination}", sourceDirectory, destinationDirectory);

                // Validate source directory exists
                if (!Directory.Exists(sourceDirectory))
                {
                    result.ErrorMessage = $"Source directory does not exist: {sourceDirectory}";
                    return result;
                }

                // Create destination directory if it doesn't exist
                Directory.CreateDirectory(destinationDirectory);

                // Setup file matching
                var matcher = CreateMatcher(ignorePatterns);

                // Scan source directory first to get totals
                var progressData = new FileOperationProgress
                {
                    OperationType = FileOperationType.Copy,
                    Phase = "Scanning"
                };
                progress?.Report(progressData);

                var scanResult = await ScanDirectoryAsync(sourceDirectory, matcher, cancellationToken);
                progressData.TotalFiles = scanResult.FileCount;
                progressData.TotalBytes = scanResult.TotalSize;
                progressData.TotalDirectories = scanResult.DirectoryCount;
                progressData.Phase = "Copying";
                progress?.Report(progressData);

                // Perform the copy operation
                await CopyDirectoryRecursiveAsync(
                    sourceDirectory,
                    destinationDirectory,
                    matcher,
                    progressData,
                    progress,
                    overwrite,
                    cancellationToken);

                result.Success = true;
                result.FilesProcessed = progressData.ProcessedFiles;
                result.DirectoriesProcessed = progressData.ProcessedDirectories;
                result.BytesProcessed = progressData.ProcessedBytes;

                _logger.LogInformation("Directory copy completed successfully. Files: {Files}, Directories: {Directories}, Bytes: {Bytes}",
                    result.FilesProcessed, result.DirectoriesProcessed, result.BytesProcessed);
            }
            catch (OperationCanceledException)
            {
                result.ErrorMessage = "Operation was cancelled.";
                _logger.LogWarning("Directory copy operation was cancelled");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Exception = ex;
                _logger.LogError(ex, "Error occurred during directory copy operation");
            }
            finally
            {
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<FileOperationResult> DeleteDirectoryAsync(
            string directoryPath,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
                throw new ArgumentException("Directory path cannot be null or whitespace.", nameof(directoryPath));

            var stopwatch = Stopwatch.StartNew();
            var result = new FileOperationResult();

            try
            {
                _logger.LogInformation("Starting directory deletion: {Directory}", directoryPath);

                if (!Directory.Exists(directoryPath))
                {
                    result.Success = true; // Already deleted
                    _logger.LogInformation("Directory does not exist, nothing to delete: {Directory}", directoryPath);
                    return result;
                }

                var matcher = CreateMatcher(ignorePatterns);

                // Scan directory first to get totals
                var progressData = new FileOperationProgress
                {
                    OperationType = FileOperationType.Delete,
                    Phase = "Scanning"
                };
                progress?.Report(progressData);

                var scanResult = await ScanDirectoryAsync(directoryPath, matcher, cancellationToken);
                progressData.TotalFiles = scanResult.FileCount;
                progressData.TotalBytes = scanResult.TotalSize;
                progressData.TotalDirectories = scanResult.DirectoryCount;
                progressData.Phase = "Deleting";
                progress?.Report(progressData);

                // Perform the delete operation
                await DeleteDirectoryRecursiveAsync(
                    directoryPath,
                    matcher,
                    progressData,
                    progress,
                    cancellationToken);

                result.Success = true;
                result.FilesProcessed = progressData.ProcessedFiles;
                result.DirectoriesProcessed = progressData.ProcessedDirectories;
                result.BytesProcessed = progressData.ProcessedBytes;

                _logger.LogInformation("Directory deletion completed successfully. Files: {Files}, Directories: {Directories}",
                    result.FilesProcessed, result.DirectoriesProcessed);
            }
            catch (OperationCanceledException)
            {
                result.ErrorMessage = "Operation was cancelled.";
                _logger.LogWarning("Directory deletion operation was cancelled");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Exception = ex;
                _logger.LogError(ex, "Error occurred during directory deletion");
            }
            finally
            {
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<DirectorySizeResult> CalculateDirectorySizeAsync(
            string directoryPath,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
                throw new ArgumentException("Directory path cannot be null or whitespace.", nameof(directoryPath));

            var stopwatch = Stopwatch.StartNew();
            var result = new DirectorySizeResult();

            try
            {
                _logger.LogInformation("Starting directory size calculation: {Directory}", directoryPath);

                if (!Directory.Exists(directoryPath))
                {
                    result.ErrorMessage = $"Directory does not exist: {directoryPath}";
                    return result;
                }

                var matcher = CreateMatcher(ignorePatterns);

                var progressData = new FileOperationProgress
                {
                    OperationType = FileOperationType.CalculateSize,
                    Phase = "Calculating"
                };
                progress?.Report(progressData);

                var scanResult = await ScanDirectoryAsync(directoryPath, matcher, cancellationToken, progress);

                result.Success = true;
                result.TotalSize = scanResult.TotalSize;
                result.FileCount = scanResult.FileCount;
                result.DirectoryCount = scanResult.DirectoryCount;
                result.FilesProcessed = scanResult.FileCount;
                result.DirectoriesProcessed = scanResult.DirectoryCount;
                result.BytesProcessed = scanResult.TotalSize;

                _logger.LogInformation("Directory size calculation completed. Size: {Size} bytes, Files: {Files}, Directories: {Directories}",
                    result.TotalSize, result.FileCount, result.DirectoryCount);
            }
            catch (OperationCanceledException)
            {
                result.ErrorMessage = "Operation was cancelled.";
                _logger.LogWarning("Directory size calculation was cancelled");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Exception = ex;
                _logger.LogError(ex, "Error occurred during directory size calculation");
            }
            finally
            {
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<FileOperationResult> CreateDirectoryStructureAsync(
            string sourceDirectory,
            string destinationDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory))
                throw new ArgumentException("Source directory cannot be null or whitespace.", nameof(sourceDirectory));
            if (string.IsNullOrWhiteSpace(destinationDirectory))
                throw new ArgumentException("Destination directory cannot be null or whitespace.", nameof(destinationDirectory));

            var stopwatch = Stopwatch.StartNew();
            var result = new FileOperationResult();

            try
            {
                _logger.LogInformation("Starting directory structure creation from {Source} to {Destination}", sourceDirectory, destinationDirectory);

                if (!Directory.Exists(sourceDirectory))
                {
                    result.ErrorMessage = $"Source directory does not exist: {sourceDirectory}";
                    return result;
                }

                var matcher = CreateMatcher(ignorePatterns);

                var progressData = new FileOperationProgress
                {
                    OperationType = FileOperationType.CreateStructure,
                    Phase = "Creating Structure"
                };
                progress?.Report(progressData);

                // Get all directories that match the pattern
                var directories = GetMatchingDirectories(sourceDirectory, matcher);
                progressData.TotalDirectories = directories.Count;
                progress?.Report(progressData);

                // Create destination root if it doesn't exist
                Directory.CreateDirectory(destinationDirectory);
                progressData.ProcessedDirectories++;
                progressData.CurrentDirectory = destinationDirectory;
                progress?.Report(progressData);

                // Create all subdirectories
                foreach (var dir in directories)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var relativePath = Path.GetRelativePath(sourceDirectory, dir);
                    var targetPath = Path.Combine(destinationDirectory, relativePath);

                    if (!Directory.Exists(targetPath))
                    {
                        Directory.CreateDirectory(targetPath);
                        progressData.ProcessedDirectories++;
                        progressData.CurrentDirectory = targetPath;
                        progress?.Report(progressData);

                        _logger.LogDebug("Created directory: {Directory}", targetPath);
                    }

                    await Task.Delay(1, cancellationToken); // Allow cancellation
                }

                result.Success = true;
                result.DirectoriesProcessed = progressData.ProcessedDirectories;

                _logger.LogInformation("Directory structure creation completed. Directories: {Directories}", result.DirectoriesProcessed);
            }
            catch (OperationCanceledException)
            {
                result.ErrorMessage = "Operation was cancelled.";
                _logger.LogWarning("Directory structure creation was cancelled");
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Exception = ex;
                _logger.LogError(ex, "Error occurred during directory structure creation");
            }
            finally
            {
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<AccessValidationResult> ValidateDirectoryAccessAsync(
            string directoryPath,
            bool requireWrite = false,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directoryPath))
                throw new ArgumentException("Directory path cannot be null or whitespace.", nameof(directoryPath));

            var result = new AccessValidationResult();

            try
            {
                _logger.LogDebug("Validating directory access: {Directory}, RequireWrite: {RequireWrite}", directoryPath, requireWrite);

                result.DirectoryExists = Directory.Exists(directoryPath);

                if (!result.DirectoryExists)
                {
                    result.ErrorMessage = $"Directory does not exist: {directoryPath}";
                    return result;
                }

                // Test read access
                try
                {
                    await Task.Run(() => Directory.GetFiles(directoryPath, "*", SearchOption.TopDirectoryOnly), cancellationToken);
                    result.CanRead = true;
                }
                catch (UnauthorizedAccessException)
                {
                    result.CanRead = false;
                    result.ErrorMessage = "Read access denied.";
                }
                catch (Exception ex)
                {
                    result.CanRead = false;
                    result.ErrorMessage = $"Error testing read access: {ex.Message}";
                    result.Exception = ex;
                }

                // Test write access if required
                if (requireWrite && result.CanRead)
                {
                    try
                    {
                        var testFile = Path.Combine(directoryPath, $"test_write_{Guid.NewGuid()}.tmp");
                        await File.WriteAllTextAsync(testFile, "test", cancellationToken);
                        File.Delete(testFile);
                        result.CanWrite = true;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        result.CanWrite = false;
                        if (string.IsNullOrEmpty(result.ErrorMessage))
                            result.ErrorMessage = "Write access denied.";
                    }
                    catch (Exception ex)
                    {
                        result.CanWrite = false;
                        result.ErrorMessage = $"Error testing write access: {ex.Message}";
                        result.Exception = ex;
                    }
                }
                else if (!requireWrite)
                {
                    result.CanWrite = true; // Not required, assume true
                }

                result.HasAccess = result.CanRead && (!requireWrite || result.CanWrite);

                _logger.LogDebug("Directory access validation completed. HasAccess: {HasAccess}, CanRead: {CanRead}, CanWrite: {CanWrite}",
                    result.HasAccess, result.CanRead, result.CanWrite);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = ex.Message;
                result.Exception = ex;
                _logger.LogError(ex, "Error occurred during directory access validation");
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<string> GetFileChecksumAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or whitespace.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"File not found: {filePath}");

            _logger.LogDebug("Calculating checksum for file: {File}", filePath);

            using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
            using var sha256 = SHA256.Create();

            var buffer = new byte[DefaultBufferSize];
            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
                cancellationToken.ThrowIfCancellationRequested();
            }

            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            var hash = sha256.Hash;
            var result = Convert.ToHexString(hash ?? Array.Empty<byte>()).ToLowerInvariant();

            _logger.LogDebug("Checksum calculated for {File}: {Checksum}", filePath, result);
            return result;
        }

        /// <inheritdoc />
        public async Task<BackupResult> BackupDirectoryAsync(
            string sourceDirectory,
            string backupDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory))
                throw new ArgumentException("Source directory cannot be null or whitespace.", nameof(sourceDirectory));
            if (string.IsNullOrWhiteSpace(backupDirectory))
                throw new ArgumentException("Backup directory cannot be null or whitespace.", nameof(backupDirectory));

            var timestamp = DateTime.Now;
            var backupName = $"backup_{timestamp:yyyyMMdd_HHmmss}";
            var backupPath = Path.Combine(backupDirectory, backupName);

            _logger.LogInformation("Starting backup from {Source} to {Backup}", sourceDirectory, backupPath);

            var copyResult = await CopyDirectoryAsync(sourceDirectory, backupPath, progress, ignorePatterns, true, cancellationToken);

            var result = new BackupResult
            {
                Success = copyResult.Success,
                FilesProcessed = copyResult.FilesProcessed,
                DirectoriesProcessed = copyResult.DirectoriesProcessed,
                BytesProcessed = copyResult.BytesProcessed,
                ErrorMessage = copyResult.ErrorMessage,
                Exception = copyResult.Exception,
                Duration = copyResult.Duration,
                Warnings = copyResult.Warnings,
                BackupPath = copyResult.Success ? backupPath : null,
                BackupTimestamp = timestamp
            };

            if (result.Success)
            {
                _logger.LogInformation("Backup completed successfully to: {BackupPath}", backupPath);
            }

            return result;
        }

        /// <inheritdoc />
        public async Task<FileOperationResult> RestoreDirectoryAsync(
            string backupPath,
            string targetDirectory,
            IProgress<FileOperationProgress>? progress = null,
            bool overwrite = true,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(backupPath))
                throw new ArgumentException("Backup path cannot be null or whitespace.", nameof(backupPath));
            if (string.IsNullOrWhiteSpace(targetDirectory))
                throw new ArgumentException("Target directory cannot be null or whitespace.", nameof(targetDirectory));

            _logger.LogInformation("Starting restore from {Backup} to {Target}", backupPath, targetDirectory);

            return await CopyDirectoryAsync(backupPath, targetDirectory, progress, null, overwrite, cancellationToken);
        }

        #region Private Helper Methods

        private static Matcher CreateMatcher(IEnumerable<string>? ignorePatterns)
        {
            var matcher = new Matcher();
            matcher.AddInclude("**/*");

            if (ignorePatterns != null)
            {
                foreach (var pattern in ignorePatterns)
                {
                    if (!string.IsNullOrWhiteSpace(pattern))
                    {
                        matcher.AddExclude(pattern);
                    }
                }
            }

            return matcher;
        }

        private async Task<(long TotalSize, long FileCount, long DirectoryCount)> ScanDirectoryAsync(
            string directoryPath,
            Matcher matcher,
            CancellationToken cancellationToken,
            IProgress<FileOperationProgress>? progress = null)
        {
            long totalSize = 0;
            long fileCount = 0;
            long directoryCount = 0;

            var queue = new Queue<string>();
            queue.Enqueue(directoryPath);

            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var currentDir = queue.Dequeue();
                directoryCount++;

                try
                {
                    var relativePath = Path.GetRelativePath(directoryPath, currentDir);
                    if (relativePath == ".")
                        relativePath = string.Empty;

                    var matchResult = matcher.Match(relativePath);
                    if (matchResult.HasMatches || string.IsNullOrEmpty(relativePath))
                    {
                        // Scan files in current directory
                        var files = Directory.GetFiles(currentDir);
                        foreach (var file in files)
                        {
                            var fileRelativePath = Path.GetRelativePath(directoryPath, file);
                            if (matcher.Match(fileRelativePath).HasMatches)
                            {
                                var fileInfo = new FileInfo(file);
                                totalSize += fileInfo.Length;
                                fileCount++;

                                if (progress != null && fileCount % 100 == 0)
                                {
                                    progress.Report(new FileOperationProgress
                                    {
                                        OperationType = FileOperationType.Scan,
                                        CurrentFile = file,
                                        ProcessedFiles = fileCount,
                                        ProcessedBytes = totalSize,
                                        ProcessedDirectories = directoryCount,
                                        Phase = "Scanning"
                                    });
                                }
                            }
                        }

                        // Add subdirectories to queue
                        var subdirs = Directory.GetDirectories(currentDir);
                        foreach (var subdir in subdirs)
                        {
                            queue.Enqueue(subdir);
                        }
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.LogWarning("Access denied to directory: {Directory}. {Error}", currentDir, ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error scanning directory: {Directory}", currentDir);
                }

                await Task.Yield(); // Allow other tasks to run
            }

            return (totalSize, fileCount, directoryCount);
        }

        private async Task CopyDirectoryRecursiveAsync(
            string sourceDir,
            string destDir,
            Matcher matcher,
            FileOperationProgress progressData,
            IProgress<FileOperationProgress>? progress,
            bool overwrite,
            CancellationToken cancellationToken)
        {
            var semaphore = new SemaphoreSlim(MaxConcurrentOperations, MaxConcurrentOperations);
            var tasks = new List<Task>();

            await CopyDirectoryRecursiveInternalAsync(sourceDir, destDir, sourceDir, matcher, progressData, progress, overwrite, semaphore, tasks, cancellationToken);

            await Task.WhenAll(tasks);
        }

        private async Task CopyDirectoryRecursiveInternalAsync(
            string sourceDir,
            string destDir,
            string rootSourceDir,
            Matcher matcher,
            FileOperationProgress progressData,
            IProgress<FileOperationProgress>? progress,
            bool overwrite,
            SemaphoreSlim semaphore,
            List<Task> tasks,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var relativePath = Path.GetRelativePath(rootSourceDir, sourceDir);
                if (relativePath == ".")
                    relativePath = string.Empty;

                // Check if directory should be included
                var matchResult = matcher.Match(relativePath);
                if (!matchResult.HasMatches && !string.IsNullOrEmpty(relativePath))
                {
                    return;
                }

                // Create destination directory
                Directory.CreateDirectory(destDir);
                progressData.ProcessedDirectories++;
                progressData.CurrentDirectory = destDir;

                // Copy files in current directory
                var files = Directory.GetFiles(sourceDir);
                foreach (var file in files)
                {
                    var fileRelativePath = Path.GetRelativePath(rootSourceDir, file);
                    if (matcher.Match(fileRelativePath).HasMatches)
                    {
                        var destFile = Path.Combine(destDir, Path.GetFileName(file));

                        var copyTask = CopyFileWithRetryAsync(file, destFile, overwrite, progressData, progress, semaphore, cancellationToken);
                        tasks.Add(copyTask);

                        // Limit concurrent operations
                        if (tasks.Count >= MaxConcurrentOperations * 2)
                        {
                            await Task.WhenAny(tasks);
                            tasks.RemoveAll(t => t.IsCompleted);
                        }
                    }
                }

                // Process subdirectories
                var subdirs = Directory.GetDirectories(sourceDir);
                foreach (var subdir in subdirs)
                {
                    var destSubdir = Path.Combine(destDir, Path.GetFileName(subdir));
                    await CopyDirectoryRecursiveInternalAsync(subdir, destSubdir, rootSourceDir, matcher, progressData, progress, overwrite, semaphore, tasks, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error copying directory: {Directory}", sourceDir);
                progressData.ErrorMessage = ex.Message;
                progress?.Report(progressData);
            }
        }

        private async Task CopyFileWithRetryAsync(
            string sourceFile,
            string destFile,
            bool overwrite,
            FileOperationProgress progressData,
            IProgress<FileOperationProgress>? progress,
            SemaphoreSlim semaphore,
            CancellationToken cancellationToken)
        {
            await semaphore.WaitAsync(cancellationToken);

            try
            {
                var attempt = 0;
                while (attempt < MaxRetryAttempts)
                {
                    try
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        progressData.CurrentFile = sourceFile;
                        progress?.Report(progressData);

                        if (File.Exists(destFile) && !overwrite)
                        {
                            _logger.LogDebug("Skipping existing file: {File}", destFile);
                            return;
                        }

                        await CopyFileAsync(sourceFile, destFile, progressData, cancellationToken);

                        progressData.ProcessedFiles++;
                        var fileInfo = new FileInfo(sourceFile);
                        progressData.ProcessedBytes += fileInfo.Length;

                        progress?.Report(progressData);
                        return;
                    }
                    catch (IOException ex) when (attempt < MaxRetryAttempts - 1)
                    {
                        _logger.LogWarning("Retry {Attempt} for file copy: {File}. Error: {Error}", attempt + 1, sourceFile, ex.Message);
                        await Task.Delay(RetryDelayMs * (attempt + 1), cancellationToken);
                        attempt++;
                    }
                }
            }
            finally
            {
                semaphore.Release();
            }
        }

        private static async Task CopyFileAsync(string sourceFile, string destFile, FileOperationProgress progressData, CancellationToken cancellationToken)
        {
            using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultBufferSize, FileOptions.SequentialScan);
            using var destStream = new FileStream(destFile, FileMode.Create, FileAccess.Write, FileShare.None, DefaultBufferSize, FileOptions.WriteThrough);

            await sourceStream.CopyToAsync(destStream, DefaultBufferSize, cancellationToken);
        }

        private async Task DeleteDirectoryRecursiveAsync(
            string directoryPath,
            Matcher matcher,
            FileOperationProgress progressData,
            IProgress<FileOperationProgress>? progress,
            CancellationToken cancellationToken)
        {
            var directoriesToDelete = new Stack<string>();
            var queue = new Queue<string>();
            queue.Enqueue(directoryPath);

            // First pass: delete files and collect directories
            while (queue.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var currentDir = queue.Dequeue();
                directoriesToDelete.Push(currentDir);

                try
                {
                    var relativePath = Path.GetRelativePath(directoryPath, currentDir);
                    if (relativePath == ".")
                        relativePath = string.Empty;

                    var matchResult = matcher.Match(relativePath);
                    if (matchResult.HasMatches || string.IsNullOrEmpty(relativePath))
                    {
                        // Delete files in current directory
                        var files = Directory.GetFiles(currentDir);
                        foreach (var file in files)
                        {
                            var fileRelativePath = Path.GetRelativePath(directoryPath, file);
                            if (matcher.Match(fileRelativePath).HasMatches)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                progressData.CurrentFile = file;
                                progress?.Report(progressData);

                                await DeleteFileWithRetryAsync(file);

                                progressData.ProcessedFiles++;
                                var fileInfo = new FileInfo(file);
                                progressData.ProcessedBytes += fileInfo.Exists ? fileInfo.Length : 0;

                                progress?.Report(progressData);
                            }
                        }

                        // Add subdirectories to queue
                        var subdirs = Directory.GetDirectories(currentDir);
                        foreach (var subdir in subdirs)
                        {
                            queue.Enqueue(subdir);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error deleting files in directory: {Directory}", currentDir);
                }

                await Task.Yield();
            }

            // Second pass: delete directories (bottom-up)
            while (directoriesToDelete.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var dir = directoriesToDelete.Pop();
                try
                {
                    if (Directory.Exists(dir))
                    {
                        progressData.CurrentDirectory = dir;
                        progress?.Report(progressData);

                        Directory.Delete(dir, false); // Don't recurse, should be empty
                        progressData.ProcessedDirectories++;
                        progress?.Report(progressData);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error deleting directory: {Directory}", dir);
                }

                await Task.Yield();
            }
        }

        private async Task DeleteFileWithRetryAsync(string filePath)
        {
            var attempt = 0;
            while (attempt < MaxRetryAttempts)
            {
                try
                {
                    File.Delete(filePath);
                    return;
                }
                catch (IOException ex) when (attempt < MaxRetryAttempts - 1)
                {
                    _logger.LogWarning("Retry {Attempt} for file deletion: {File}. Error: {Error}", attempt + 1, filePath, ex.Message);
                    await Task.Delay(RetryDelayMs * (attempt + 1));
                    attempt++;
                }
            }
        }

        private static List<string> GetMatchingDirectories(string rootDirectory, Matcher matcher)
        {
            var directories = new List<string>();
            var queue = new Queue<string>();
            queue.Enqueue(rootDirectory);

            while (queue.Count > 0)
            {
                var currentDir = queue.Dequeue();

                try
                {
                    var relativePath = Path.GetRelativePath(rootDirectory, currentDir);
                    if (relativePath == ".")
                        relativePath = string.Empty;

                    var matchResult = matcher.Match(relativePath);
                    if (matchResult.HasMatches || string.IsNullOrEmpty(relativePath))
                    {
                        if (!string.IsNullOrEmpty(relativePath))
                        {
                            directories.Add(currentDir);
                        }

                        var subdirs = Directory.GetDirectories(currentDir);
                        foreach (var subdir in subdirs)
                        {
                            queue.Enqueue(subdir);
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    // Skip directories we can't access
                }
                catch (Exception)
                {
                    // Skip directories with other errors
                }
            }

            return directories;
        }

        #endregion
    }
}