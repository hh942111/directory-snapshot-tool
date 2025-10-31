using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Serilog;

namespace DirectorySnapshot.Infrastructure.Storage
{
    /// <summary>
    /// A comprehensive JSON storage service that provides secure, atomic, and reliable persistence operations.
    /// Supports encryption, backup management, data integrity checks, and concurrent access control.
    /// </summary>
    public class JsonStorageService : IJsonStorageService
    {
        private readonly ILogger<JsonStorageService> _logger;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _fileLocks;
        private readonly SemaphoreSlim _backupSemaphore;
        private readonly string _baseDirectory;
        private readonly string _backupDirectory;
        private readonly byte[]? _encryptionKey;
        private readonly bool _enableEncryption;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the JsonStorageService class.
        /// </summary>
        /// <param name="logger">Logger instance for diagnostics</param>
        /// <param name="baseDirectory">Base directory for storage operations</param>
        /// <param name="enableEncryption">Enable encryption for sensitive data</param>
        /// <param name="encryptionKey">Optional encryption key (generated if not provided)</param>
        public JsonStorageService(
            ILogger<JsonStorageService> logger,
            string baseDirectory,
            bool enableEncryption = false,
            byte[]? encryptionKey = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _baseDirectory = baseDirectory ?? throw new ArgumentNullException(nameof(baseDirectory));
            _enableEncryption = enableEncryption;
            _encryptionKey = enableEncryption ? (encryptionKey ?? GenerateEncryptionKey()) : null;

            _fileLocks = new ConcurrentDictionary<string, SemaphoreSlim>();
            _backupSemaphore = new SemaphoreSlim(1, 1);

            _backupDirectory = Path.Combine(_baseDirectory, "backups");

            // Configure JSON serializer for human-readable output
            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            EnsureDirectoriesExist();
            _logger.LogInformation("JsonStorageService initialized with base directory: {BaseDirectory}, encryption: {EncryptionEnabled}",
                _baseDirectory, _enableEncryption);
        }

        /// <summary>
        /// Asynchronously saves an object to a JSON file with atomic write operations.
        /// Supports data integrity verification and optional encryption.
        /// </summary>
        /// <typeparam name="T">Type of object to save</typeparam>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="data">Object to serialize and save</param>
        /// <param name="createBackup">Whether to create a backup before overwriting</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if save operation succeeded, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath or data is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<bool> SaveAsync<T>(
            string filePath,
            T data,
            bool createBackup = true,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            if (data == null)
                throw new ArgumentNullException(nameof(data));

            var fullPath = GetFullPath(filePath);
            var lockKey = fullPath.ToLowerInvariant();
            var fileLock = _fileLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

            await fileLock.WaitAsync(cancellationToken);

            try
            {
                _logger.LogDebug("Starting save operation for file: {FilePath}", filePath);

                // Create backup if requested and file exists
                if (createBackup && File.Exists(fullPath))
                {
                    await CreateBackupInternal(fullPath, cancellationToken);
                }

                // Ensure directory exists
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Atomic write operation using temporary file
                var tempPath = fullPath + ".tmp";
                var content = JsonSerializer.Serialize(data, _jsonOptions);

                if (_enableEncryption && _encryptionKey != null)
                {
                    content = await EncryptContentAsync(content, cancellationToken);
                }

                // Write to temporary file first
                await File.WriteAllTextAsync(tempPath, content, Encoding.UTF8, cancellationToken);

                // Verify data integrity by reading back and comparing
                if (!await VerifyDataIntegrityAsync<T>(tempPath, data, cancellationToken))
                {
                    File.Delete(tempPath);
                    _logger.LogError("Data integrity verification failed for file: {FilePath}", filePath);
                    return false;
                }

                // Atomic move operation
                if (File.Exists(fullPath))
                {
                    File.Replace(tempPath, fullPath, null);
                }
                else
                {
                    File.Move(tempPath, fullPath);
                }

                _logger.LogInformation("Successfully saved file: {FilePath}, size: {Size} bytes",
                    filePath, new FileInfo(fullPath).Length);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save file: {FilePath}", filePath);
                return false;
            }
            finally
            {
                fileLock.Release();
            }
        }

        /// <summary>
        /// Asynchronously loads an object from a JSON file with automatic data integrity verification.
        /// Supports decryption and error recovery through backup restoration.
        /// </summary>
        /// <typeparam name="T">Type of object to deserialize</typeparam>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="defaultValue">Default value to return if file doesn't exist or loading fails</param>
        /// <param name="attemptRecovery">Whether to attempt recovery from backup on failure</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Deserialized object or default value</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<T?> LoadAsync<T>(
            string filePath,
            T? defaultValue = default,
            bool attemptRecovery = true,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            var fullPath = GetFullPath(filePath);
            var lockKey = fullPath.ToLowerInvariant();
            var fileLock = _fileLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

            await fileLock.WaitAsync(cancellationToken);

            try
            {
                if (!File.Exists(fullPath))
                {
                    _logger.LogDebug("File not found: {FilePath}, returning default value", filePath);
                    return defaultValue;
                }

                _logger.LogDebug("Loading file: {FilePath}", filePath);

                var content = await File.ReadAllTextAsync(fullPath, Encoding.UTF8, cancellationToken);

                if (_enableEncryption && _encryptionKey != null)
                {
                    content = await DecryptContentAsync(content, cancellationToken);
                }

                var result = JsonSerializer.Deserialize<T>(content, _jsonOptions);

                _logger.LogInformation("Successfully loaded file: {FilePath}", filePath);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load file: {FilePath}", filePath);

                if (attemptRecovery)
                {
                    _logger.LogInformation("Attempting recovery from backup for file: {FilePath}", filePath);
                    var recovered = await AttemptRecoveryFromBackup<T>(fullPath, cancellationToken);
                    if (recovered.HasValue)
                    {
                        return recovered.Value;
                    }
                }

                return defaultValue;
            }
            finally
            {
                fileLock.Release();
            }
        }

        /// <summary>
        /// Asynchronously deletes a JSON file and optionally creates a backup before deletion.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="createBackup">Whether to create a backup before deletion</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if deletion succeeded, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<bool> DeleteAsync(
            string filePath,
            bool createBackup = true,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            var fullPath = GetFullPath(filePath);
            var lockKey = fullPath.ToLowerInvariant();
            var fileLock = _fileLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));

            await fileLock.WaitAsync(cancellationToken);

            try
            {
                if (!File.Exists(fullPath))
                {
                    _logger.LogDebug("File not found for deletion: {FilePath}", filePath);
                    return true; // Consider non-existent file as successfully deleted
                }

                if (createBackup)
                {
                    await CreateBackupInternal(fullPath, cancellationToken);
                }

                File.Delete(fullPath);
                _logger.LogInformation("Successfully deleted file: {FilePath}", filePath);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete file: {FilePath}", filePath);
                return false;
            }
            finally
            {
                fileLock.Release();
            }
        }

        /// <summary>
        /// Asynchronously checks if a file exists in the storage system.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if file exists, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public Task<bool> ExistsAsync(string filePath, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            var fullPath = GetFullPath(filePath);
            var exists = File.Exists(fullPath);

            _logger.LogDebug("File existence check: {FilePath} = {Exists}", filePath, exists);

            return Task.FromResult(exists);
        }

        /// <summary>
        /// Creates a backup of the specified file with timestamp.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Backup file path if successful, null otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<string?> BackupAsync(string filePath, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            var fullPath = GetFullPath(filePath);

            if (!File.Exists(fullPath))
            {
                _logger.LogWarning("Cannot backup non-existent file: {FilePath}", filePath);
                return null;
            }

            await _backupSemaphore.WaitAsync(cancellationToken);

            try
            {
                return await CreateBackupInternal(fullPath, cancellationToken);
            }
            finally
            {
                _backupSemaphore.Release();
            }
        }

        /// <summary>
        /// Restores a file from its most recent backup.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="backupTimestamp">Optional specific backup timestamp to restore from</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if restoration succeeded, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when filePath is null</exception>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<bool> RestoreFromBackupAsync(
            string filePath,
            DateTime? backupTimestamp = null,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            await _backupSemaphore.WaitAsync(cancellationToken);

            try
            {
                var backupPath = FindBackupFile(filePath, backupTimestamp);

                if (backupPath == null)
                {
                    _logger.LogWarning("No backup found for file: {FilePath}", filePath);
                    return false;
                }

                var targetPath = GetFullPath(filePath);
                var directory = Path.GetDirectoryName(targetPath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.Copy(backupPath, targetPath, true);

                _logger.LogInformation("Successfully restored file from backup: {FilePath} from {BackupPath}",
                    filePath, backupPath);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restore file from backup: {FilePath}", filePath);
                return false;
            }
            finally
            {
                _backupSemaphore.Release();
            }
        }

        /// <summary>
        /// Gets storage information including disk usage and file counts.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Storage information object</returns>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<StorageInfo> GetStorageInfoAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            return await Task.Run(() =>
            {
                try
                {
                    var storageInfo = new StorageInfo
                    {
                        BaseDirectory = _baseDirectory,
                        BackupDirectory = _backupDirectory
                    };

                    if (Directory.Exists(_baseDirectory))
                    {
                        var files = Directory.GetFiles(_baseDirectory, "*.json", SearchOption.AllDirectories);
                        storageInfo.TotalFiles = files.Length;
                        storageInfo.TotalSize = files.Sum(f => new FileInfo(f).Length);
                    }

                    if (Directory.Exists(_backupDirectory))
                    {
                        var backupFiles = Directory.GetFiles(_backupDirectory, "*", SearchOption.AllDirectories);
                        storageInfo.BackupFiles = backupFiles.Length;
                        storageInfo.BackupSize = backupFiles.Sum(f => new FileInfo(f).Length);
                    }

                    var driveInfo = new DriveInfo(Path.GetPathRoot(_baseDirectory) ?? _baseDirectory);
                    storageInfo.AvailableFreeSpace = driveInfo.AvailableFreeSpace;
                    storageInfo.TotalDiskSpace = driveInfo.TotalSize;

                    _logger.LogDebug("Storage info retrieved: {Files} files, {Size} bytes total",
                        storageInfo.TotalFiles, storageInfo.TotalSize);

                    return storageInfo;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to get storage information");
                    return new StorageInfo { BaseDirectory = _baseDirectory, BackupDirectory = _backupDirectory };
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Cleans up old backup files based on retention policy.
        /// </summary>
        /// <param name="maxAge">Maximum age of backups to keep</param>
        /// <param name="maxCount">Maximum number of backups to keep per file</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Number of backup files deleted</returns>
        /// <exception cref="ObjectDisposedException">Thrown when service has been disposed</exception>
        public async Task<int> CleanupOldBackupsAsync(
            TimeSpan? maxAge = null,
            int maxCount = 10,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            maxAge ??= TimeSpan.FromDays(30); // Default: keep backups for 30 days

            await _backupSemaphore.WaitAsync(cancellationToken);

            try
            {
                if (!Directory.Exists(_backupDirectory))
                {
                    return 0;
                }

                var deletedCount = 0;
                var cutoffDate = DateTime.UtcNow - maxAge.Value;

                var backupFiles = Directory.GetFiles(_backupDirectory, "*", SearchOption.AllDirectories)
                    .Select(f => new FileInfo(f))
                    .GroupBy(f => GetOriginalFileNameFromBackup(f.Name))
                    .ToList();

                foreach (var group in backupFiles)
                {
                    var filesForOriginal = group.OrderByDescending(f => f.LastWriteTimeUtc).ToList();

                    // Remove files older than maxAge
                    var oldFiles = filesForOriginal.Where(f => f.LastWriteTimeUtc < cutoffDate).ToList();

                    // Remove excess files beyond maxCount (keep the newest ones)
                    var excessFiles = filesForOriginal.Skip(maxCount).ToList();

                    var filesToDelete = oldFiles.Union(excessFiles).ToList();

                    foreach (var file in filesToDelete)
                    {
                        try
                        {
                            file.Delete();
                            deletedCount++;
                            _logger.LogDebug("Deleted old backup file: {FileName}", file.Name);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to delete backup file: {FileName}", file.Name);
                        }
                    }
                }

                _logger.LogInformation("Cleaned up {DeletedCount} old backup files", deletedCount);
                return deletedCount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cleanup old backups");
                return 0;
            }
            finally
            {
                _backupSemaphore.Release();
            }
        }

        /// <summary>
        /// Releases all resources used by the JsonStorageService.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            _backupSemaphore?.Dispose();

            foreach (var semaphore in _fileLocks.Values)
            {
                semaphore?.Dispose();
            }

            _fileLocks.Clear();

            _logger.LogInformation("JsonStorageService disposed");
        }

        // Private helper methods continue in the next part...
        private void ThrowIfDisposed()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(JsonStorageService));
        }

        private string GetFullPath(string relativePath)
        {
            var normalizedPath = relativePath.Replace('/', Path.DirectorySeparatorChar)
                                            .Replace('\\', Path.DirectorySeparatorChar);
            return Path.Combine(_baseDirectory, normalizedPath);
        }

        private void EnsureDirectoriesExist()
        {
            try
            {
                Directory.CreateDirectory(_baseDirectory);
                Directory.CreateDirectory(_backupDirectory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create directories");
                throw;
            }
        }

        private async Task<bool> VerifyDataIntegrityAsync<T>(string filePath, T originalData, CancellationToken cancellationToken)
        {
            try
            {
                var content = await File.ReadAllTextAsync(filePath, Encoding.UTF8, cancellationToken);

                if (_enableEncryption && _encryptionKey != null)
                {
                    content = await DecryptContentAsync(content, cancellationToken);
                }

                var deserializedData = JsonSerializer.Deserialize<T>(content, _jsonOptions);

                // Simple equality check - could be enhanced with deep comparison
                var originalJson = JsonSerializer.Serialize(originalData, _jsonOptions);
                var deserializedJson = JsonSerializer.Serialize(deserializedData, _jsonOptions);

                return string.Equals(originalJson, deserializedJson, StringComparison.Ordinal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Data integrity verification failed for file: {FilePath}", filePath);
                return false;
            }
        }

        private async Task<string> CreateBackupInternal(string originalFilePath, CancellationToken cancellationToken)
        {
            var fileName = Path.GetFileName(originalFilePath);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var backupFileName = $"{Path.GetFileNameWithoutExtension(fileName)}_{timestamp}{Path.GetExtension(fileName)}";
            var backupFilePath = Path.Combine(_backupDirectory, backupFileName);

            await Task.Run(() => File.Copy(originalFilePath, backupFilePath, true), cancellationToken);

            _logger.LogDebug("Created backup: {BackupPath} for {OriginalPath}", backupFilePath, originalFilePath);

            return backupFilePath;
        }

        private async Task<(bool HasValue, T Value)> AttemptRecoveryFromBackup<T>(string originalFilePath, CancellationToken cancellationToken)
        {
            try
            {
                var fileName = Path.GetFileName(originalFilePath);
                var backupPath = FindBackupFile(Path.GetRelativePath(_baseDirectory, originalFilePath));

                if (backupPath != null)
                {
                    var content = await File.ReadAllTextAsync(backupPath, Encoding.UTF8, cancellationToken);

                    if (_enableEncryption && _encryptionKey != null)
                    {
                        content = await DecryptContentAsync(content, cancellationToken);
                    }

                    var recoveredData = JsonSerializer.Deserialize<T>(content, _jsonOptions);

                    // Restore the original file from backup
                    File.Copy(backupPath, originalFilePath, true);

                    _logger.LogInformation("Successfully recovered file from backup: {FilePath}", originalFilePath);

                    return (true, recoveredData!);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to recover from backup: {FilePath}", originalFilePath);
            }

            return (false, default(T)!);
        }

        private string? FindBackupFile(string relativePath, DateTime? specificTimestamp = null)
        {
            if (!Directory.Exists(_backupDirectory))
                return null;

            var fileName = Path.GetFileName(relativePath);
            var nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);

            var pattern = $"{nameWithoutExtension}_*{extension}";
            var backupFiles = Directory.GetFiles(_backupDirectory, pattern, SearchOption.AllDirectories);

            if (!backupFiles.Any())
                return null;

            if (specificTimestamp.HasValue)
            {
                var timestampString = specificTimestamp.Value.ToString("yyyyMMdd_HHmmss");
                var specificBackup = backupFiles.FirstOrDefault(f => f.Contains(timestampString));
                return specificBackup;
            }

            // Return the most recent backup
            return backupFiles.OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc).FirstOrDefault();
        }

        private string GetOriginalFileNameFromBackup(string backupFileName)
        {
            // Extract original filename from backup name (removes timestamp)
            var parts = Path.GetFileNameWithoutExtension(backupFileName).Split('_');
            if (parts.Length >= 3) // name_yyyyMMdd_HHmmss
            {
                return string.Join("_", parts.Take(parts.Length - 2)) + Path.GetExtension(backupFileName);
            }
            return backupFileName;
        }

        private async Task<string> EncryptContentAsync(string content, CancellationToken cancellationToken)
        {
            if (_encryptionKey == null)
                throw new InvalidOperationException("Encryption key not available");

            return await Task.Run(() =>
            {
                using var aes = Aes.Create();
                aes.Key = _encryptionKey;
                aes.GenerateIV();

                using var encryptor = aes.CreateEncryptor();
                var contentBytes = Encoding.UTF8.GetBytes(content);
                var encryptedBytes = encryptor.TransformFinalBlock(contentBytes, 0, contentBytes.Length);

                // Prepend IV to encrypted data
                var result = new byte[aes.IV.Length + encryptedBytes.Length];
                Array.Copy(aes.IV, 0, result, 0, aes.IV.Length);
                Array.Copy(encryptedBytes, 0, result, aes.IV.Length, encryptedBytes.Length);

                return Convert.ToBase64String(result);
            }, cancellationToken);
        }

        private async Task<string> DecryptContentAsync(string encryptedContent, CancellationToken cancellationToken)
        {
            if (_encryptionKey == null)
                throw new InvalidOperationException("Encryption key not available");

            return await Task.Run(() =>
            {
                var encryptedData = Convert.FromBase64String(encryptedContent);

                using var aes = Aes.Create();
                aes.Key = _encryptionKey;

                // Extract IV from the beginning of encrypted data
                var iv = new byte[aes.IV.Length];
                var encryptedBytes = new byte[encryptedData.Length - iv.Length];

                Array.Copy(encryptedData, 0, iv, 0, iv.Length);
                Array.Copy(encryptedData, iv.Length, encryptedBytes, 0, encryptedBytes.Length);

                aes.IV = iv;

                using var decryptor = aes.CreateDecryptor();
                var decryptedBytes = decryptor.TransformFinalBlock(encryptedBytes, 0, encryptedBytes.Length);

                return Encoding.UTF8.GetString(decryptedBytes);
            }, cancellationToken);
        }

        private static byte[] GenerateEncryptionKey()
        {
            using var rng = RandomNumberGenerator.Create();
            var key = new byte[32]; // 256-bit key
            rng.GetBytes(key);
            return key;
        }
    }

    /// <summary>
    /// Contains information about storage usage and capacity.
    /// </summary>
    public class StorageInfo
    {
        /// <summary>
        /// Base directory path for storage operations.
        /// </summary>
        public string BaseDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Backup directory path.
        /// </summary>
        public string BackupDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Total number of JSON files in storage.
        /// </summary>
        public int TotalFiles { get; set; }

        /// <summary>
        /// Total size of all JSON files in bytes.
        /// </summary>
        public long TotalSize { get; set; }

        /// <summary>
        /// Number of backup files.
        /// </summary>
        public int BackupFiles { get; set; }

        /// <summary>
        /// Total size of all backup files in bytes.
        /// </summary>
        public long BackupSize { get; set; }

        /// <summary>
        /// Available free space on the storage drive in bytes.
        /// </summary>
        public long AvailableFreeSpace { get; set; }

        /// <summary>
        /// Total disk space on the storage drive in bytes.
        /// </summary>
        public long TotalDiskSpace { get; set; }

        /// <summary>
        /// Percentage of disk space used.
        /// </summary>
        public double DiskUsagePercentage => TotalDiskSpace > 0
            ? (double)(TotalDiskSpace - AvailableFreeSpace) / TotalDiskSpace * 100
            : 0;
    }
}