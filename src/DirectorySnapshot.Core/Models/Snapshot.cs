using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using DirectorySnapshot.Core.Enums;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Represents a complete directory state capture with metadata and screenshot.
/// This class is immutable after creation to ensure snapshot integrity.
/// </summary>
public sealed class Snapshot : INotifyPropertyChanged, IEquatable<Snapshot>
{
    private SnapshotStatus _status;
    private string? _checksum;

    /// <summary>
    /// Initializes a new instance of the <see cref="Snapshot"/> class.
    /// This constructor is for deserialization purposes only.
    /// </summary>
    [JsonConstructor]
    private Snapshot()
    {
        Id = Guid.Empty;
        Title = string.Empty;
        Description = string.Empty;
        CreatedAt = DateTime.UtcNow;
        SourceDirectoryPath = string.Empty;
        SnapshotDirectoryPath = string.Empty;
        ScreenshotPath = string.Empty;
        UserId = string.Empty;
        _status = SnapshotStatus.Pending;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Snapshot"/> class.
    /// </summary>
    /// <param name="id">The unique identifier for the snapshot.</param>
    /// <param name="title">The user-provided title for the snapshot.</param>
    /// <param name="description">The optional description for the snapshot.</param>
    /// <param name="sourceDirectoryPath">The path to the source directory.</param>
    /// <param name="snapshotDirectoryPath">The path where snapshot files are stored.</param>
    /// <param name="screenshotPath">The path to the screenshot thumbnail.</param>
    /// <param name="userId">The identifier of the user who created the snapshot.</param>
    internal Snapshot(
        Guid id,
        string title,
        string description,
        string sourceDirectoryPath,
        string snapshotDirectoryPath,
        string screenshotPath,
        string userId)
    {
        Id = id;
        Title = title;
        Description = description;
        CreatedAt = DateTime.UtcNow;
        SourceDirectoryPath = sourceDirectoryPath;
        SnapshotDirectoryPath = snapshotDirectoryPath;
        ScreenshotPath = screenshotPath;
        UserId = userId;
        FileCount = 0;
        TotalSize = 0;
        _status = SnapshotStatus.Creating;
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the unique identifier for the snapshot.
    /// </summary>
    [Required]
    public Guid Id { get; init; }

    /// <summary>
    /// Gets the user-provided title for the snapshot.
    /// </summary>
    [Required(ErrorMessage = "Title is required")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 200 characters")]
    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Gets the optional description for the snapshot.
    /// </summary>
    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters")]
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Gets the creation timestamp in UTC.
    /// </summary>
    [Required]
    [CustomValidation(typeof(Snapshot), nameof(ValidateCreatedAt))]
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Gets the path to the source directory that was captured.
    /// </summary>
    [Required(ErrorMessage = "Source directory path is required")]
    [CustomValidation(typeof(Snapshot), nameof(ValidateSourceDirectoryPath))]
    public string SourceDirectoryPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the path where the snapshot files are stored.
    /// </summary>
    [Required(ErrorMessage = "Snapshot directory path is required")]
    public string SnapshotDirectoryPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the path to the screenshot thumbnail.
    /// </summary>
    [Required(ErrorMessage = "Screenshot path is required")]
    public string ScreenshotPath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the number of files in the snapshot.
    /// </summary>
    [Range(0, int.MaxValue, ErrorMessage = "File count must be greater than or equal to 0")]
    public int FileCount { get; init; }

    /// <summary>
    /// Gets the total size of all files in bytes.
    /// </summary>
    [Range(0L, long.MaxValue, ErrorMessage = "Total size must be greater than or equal to 0")]
    public long TotalSize { get; init; }

    /// <summary>
    /// Gets the SHA-256 checksum for integrity verification.
    /// This property can be updated after creation for calculated checksums.
    /// </summary>
    [RegularExpression(@"^sha256:[a-fA-F0-9]{64}$", ErrorMessage = "Checksum must be in format 'sha256:' followed by 64 hexadecimal characters")]
    public string? Checksum
    {
        get => _checksum;
        init => _checksum = value;
    }

    /// <summary>
    /// Gets the identifier of the user who created the snapshot.
    /// </summary>
    [Required(ErrorMessage = "User ID is required")]
    public string UserId { get; init; } = string.Empty;

    /// <summary>
    /// Gets the current status of the snapshot.
    /// This property can change during the snapshot lifecycle.
    /// </summary>
    public SnapshotStatus Status
    {
        get => _status;
        private set
        {
            if (_status != value)
            {
                _status = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the snapshot is in a final state (Created or Deleted).
    /// </summary>
    [JsonIgnore]
    public bool IsImmutable => Status is SnapshotStatus.Created or SnapshotStatus.Deleted or SnapshotStatus.Failed;

    /// <summary>
    /// Gets a value indicating whether the snapshot can be restored.
    /// </summary>
    [JsonIgnore]
    public bool CanRestore => Status == SnapshotStatus.Created;

    /// <summary>
    /// Gets the formatted total size as a human-readable string.
    /// </summary>
    [JsonIgnore]
    public string FormattedSize => FormatBytes(TotalSize);

    /// <summary>
    /// Creates a new snapshot instance with the specified parameters.
    /// </summary>
    /// <param name="title">The user-provided title for the snapshot.</param>
    /// <param name="description">The optional description for the snapshot.</param>
    /// <param name="sourceDirectoryPath">The path to the source directory.</param>
    /// <param name="snapshotDirectoryPath">The path where snapshot files will be stored.</param>
    /// <param name="screenshotPath">The path where the screenshot will be saved.</param>
    /// <param name="userId">The identifier of the user creating the snapshot.</param>
    /// <returns>A new <see cref="Snapshot"/> instance in Creating status.</returns>
    /// <exception cref="ArgumentException">Thrown when any required parameter is null or invalid.</exception>
    public static Snapshot Create(
        string title,
        string description,
        string sourceDirectoryPath,
        string snapshotDirectoryPath,
        string screenshotPath,
        string? userId = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title cannot be null or whitespace", nameof(title));

        if (string.IsNullOrWhiteSpace(sourceDirectoryPath))
            throw new ArgumentException("Source directory path cannot be null or whitespace", nameof(sourceDirectoryPath));

        if (string.IsNullOrWhiteSpace(snapshotDirectoryPath))
            throw new ArgumentException("Snapshot directory path cannot be null or whitespace", nameof(snapshotDirectoryPath));

        if (string.IsNullOrWhiteSpace(screenshotPath))
            throw new ArgumentException("Screenshot path cannot be null or whitespace", nameof(screenshotPath));

        var effectiveUserId = userId ?? Environment.UserName;

        var snapshot = new Snapshot(
            Guid.NewGuid(),
            title.Trim(),
            description?.Trim() ?? string.Empty,
            sourceDirectoryPath.Trim(),
            snapshotDirectoryPath.Trim(),
            screenshotPath.Trim(),
            effectiveUserId);

        return snapshot;
    }

    /// <summary>
    /// Updates the snapshot with file count and total size information.
    /// This method can only be called on snapshots in Creating status.
    /// </summary>
    /// <param name="fileCount">The number of files in the snapshot.</param>
    /// <param name="totalSize">The total size of all files in bytes.</param>
    /// <returns>A new <see cref="Snapshot"/> instance with updated information.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the snapshot is not in Creating status.</exception>
    public Snapshot WithFileInfo(int fileCount, long totalSize)
    {
        if (Status != SnapshotStatus.Creating)
            throw new InvalidOperationException($"Cannot update file info for snapshot in {Status} status");

        if (fileCount < 0)
            throw new ArgumentException("File count must be greater than or equal to 0", nameof(fileCount));

        if (totalSize < 0)
            throw new ArgumentException("Total size must be greater than or equal to 0", nameof(totalSize));

        var updated = new Snapshot(Id, Title, Description, SourceDirectoryPath, SnapshotDirectoryPath, ScreenshotPath, UserId)
        {
            FileCount = fileCount,
            TotalSize = totalSize,
            CreatedAt = CreatedAt,
            Checksum = Checksum
        };
        updated._status = _status;
        return updated;
    }

    /// <summary>
    /// Updates the snapshot with a calculated checksum.
    /// This method can only be called on snapshots in Creating status.
    /// </summary>
    /// <param name="checksum">The SHA-256 checksum in the format 'sha256:' followed by the hash.</param>
    /// <returns>A new <see cref="Snapshot"/> instance with the checksum.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the snapshot is not in Creating status.</exception>
    /// <exception cref="ArgumentException">Thrown when the checksum format is invalid.</exception>
    public Snapshot WithChecksum(string checksum)
    {
        if (Status != SnapshotStatus.Creating)
            throw new InvalidOperationException($"Cannot update checksum for snapshot in {Status} status");

        if (string.IsNullOrWhiteSpace(checksum))
            throw new ArgumentException("Checksum cannot be null or whitespace", nameof(checksum));

        if (!checksum.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) || checksum.Length != 71)
            throw new ArgumentException("Checksum must be in format 'sha256:' followed by 64 hexadecimal characters", nameof(checksum));

        var updated = new Snapshot(Id, Title, Description, SourceDirectoryPath, SnapshotDirectoryPath, ScreenshotPath, UserId)
        {
            FileCount = FileCount,
            TotalSize = TotalSize,
            CreatedAt = CreatedAt,
            Checksum = checksum
        };
        updated._status = _status;
        return updated;
    }

    /// <summary>
    /// Marks the snapshot as successfully created.
    /// This method can only be called on snapshots in Creating status.
    /// </summary>
    /// <returns>A new <see cref="Snapshot"/> instance in Created status.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the snapshot is not in Creating status.</exception>
    public Snapshot MarkAsCreated()
    {
        if (Status != SnapshotStatus.Creating)
            throw new InvalidOperationException($"Cannot mark snapshot as created from {Status} status");

        var created = new Snapshot(Id, Title, Description, SourceDirectoryPath, SnapshotDirectoryPath, ScreenshotPath, UserId)
        {
            FileCount = FileCount,
            TotalSize = TotalSize,
            CreatedAt = CreatedAt,
            Checksum = Checksum
        };
        created._status = SnapshotStatus.Created;
        return created;
    }

    /// <summary>
    /// Marks the snapshot as failed.
    /// This method can only be called on snapshots in Creating status.
    /// </summary>
    /// <returns>A new <see cref="Snapshot"/> instance in Failed status.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the snapshot is not in Creating status.</exception>
    public Snapshot MarkAsFailed()
    {
        if (Status != SnapshotStatus.Creating)
            throw new InvalidOperationException($"Cannot mark snapshot as failed from {Status} status");

        var failed = new Snapshot(Id, Title, Description, SourceDirectoryPath, SnapshotDirectoryPath, ScreenshotPath, UserId)
        {
            FileCount = FileCount,
            TotalSize = TotalSize,
            CreatedAt = CreatedAt,
            Checksum = Checksum
        };
        failed._status = SnapshotStatus.Failed;
        return failed;
    }

    /// <summary>
    /// Marks the snapshot as deleted.
    /// This method can only be called on snapshots in Created status.
    /// </summary>
    /// <returns>A new <see cref="Snapshot"/> instance in Deleted status.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the snapshot is not in Created status.</exception>
    public Snapshot MarkAsDeleted()
    {
        if (Status != SnapshotStatus.Created)
            throw new InvalidOperationException($"Cannot delete snapshot in {Status} status");

        var deleted = new Snapshot(Id, Title, Description, SourceDirectoryPath, SnapshotDirectoryPath, ScreenshotPath, UserId)
        {
            FileCount = FileCount,
            TotalSize = TotalSize,
            CreatedAt = CreatedAt,
            Checksum = Checksum
        };
        deleted._status = SnapshotStatus.Deleted;
        return deleted;
    }

    /// <summary>
    /// Validates that the CreatedAt timestamp is not in the future.
    /// </summary>
    /// <param name="createdAt">The timestamp to validate.</param>
    /// <param name="context">The validation context.</param>
    /// <returns>A validation result indicating success or failure.</returns>
    public static ValidationResult? ValidateCreatedAt(DateTime createdAt, ValidationContext context)
    {
        if (createdAt > DateTime.UtcNow.AddMinutes(5)) // Allow 5 minutes tolerance for clock differences
        {
            return new ValidationResult("Creation time cannot be in the future");
        }

        return ValidationResult.Success;
    }

    /// <summary>
    /// Validates that the source directory path exists and is accessible.
    /// </summary>
    /// <param name="path">The directory path to validate.</param>
    /// <param name="context">The validation context.</param>
    /// <returns>A validation result indicating success or failure.</returns>
    public static ValidationResult? ValidateSourceDirectoryPath(string path, ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return new ValidationResult("Source directory path cannot be empty");
        }

        try
        {
            if (!Path.IsPathFullyQualified(path))
            {
                return new ValidationResult("Source directory path must be an absolute path");
            }

            if (!Directory.Exists(path))
            {
                return new ValidationResult($"Source directory does not exist: {path}");
            }

            // Test read access
            _ = Directory.GetDirectories(path);
        }
        catch (UnauthorizedAccessException)
        {
            return new ValidationResult($"Access denied to source directory: {path}");
        }
        catch (DirectoryNotFoundException)
        {
            return new ValidationResult($"Source directory not found: {path}");
        }
        catch (Exception ex)
        {
            return new ValidationResult($"Invalid source directory path: {ex.Message}");
        }

        return ValidationResult.Success;
    }

    /// <summary>
    /// Returns a string representation of the snapshot.
    /// </summary>
    /// <returns>A string containing the snapshot's key information.</returns>
    public override string ToString()
    {
        return $"Snapshot '{Title}' ({Status}) - {FileCount} files, {FormattedSize} - Created: {CreatedAt:yyyy-MM-dd HH:mm:ss} UTC";
    }

    /// <summary>
    /// Determines whether the specified object is equal to the current snapshot.
    /// Snapshots are considered equal if they have the same ID.
    /// </summary>
    /// <param name="obj">The object to compare with the current snapshot.</param>
    /// <returns>true if the specified object is equal to the current snapshot; otherwise, false.</returns>
    public override bool Equals(object? obj)
    {
        return Equals(obj as Snapshot);
    }

    /// <summary>
    /// Determines whether the specified snapshot is equal to the current snapshot.
    /// Snapshots are considered equal if they have the same ID.
    /// </summary>
    /// <param name="other">The snapshot to compare with the current snapshot.</param>
    /// <returns>true if the specified snapshot is equal to the current snapshot; otherwise, false.</returns>
    public bool Equals(Snapshot? other)
    {
        return other is not null && Id.Equals(other.Id);
    }

    /// <summary>
    /// Returns the hash code for the current snapshot.
    /// </summary>
    /// <returns>A hash code for the current snapshot.</returns>
    public override int GetHashCode()
    {
        return Id.GetHashCode();
    }

    /// <summary>
    /// Determines whether two snapshots are equal.
    /// </summary>
    /// <param name="left">The first snapshot to compare.</param>
    /// <param name="right">The second snapshot to compare.</param>
    /// <returns>true if the snapshots are equal; otherwise, false.</returns>
    public static bool operator ==(Snapshot? left, Snapshot? right)
    {
        return EqualityComparer<Snapshot>.Default.Equals(left, right);
    }

    /// <summary>
    /// Determines whether two snapshots are not equal.
    /// </summary>
    /// <param name="left">The first snapshot to compare.</param>
    /// <param name="right">The second snapshot to compare.</param>
    /// <returns>true if the snapshots are not equal; otherwise, false.</returns>
    public static bool operator !=(Snapshot? left, Snapshot? right)
    {
        return !(left == right);
    }

    /// <summary>
    /// Raises the PropertyChanged event.
    /// </summary>
    /// <param name="propertyName">The name of the property that changed.</param>
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Formats a byte count as a human-readable string.
    /// </summary>
    /// <param name="bytes">The number of bytes to format.</param>
    /// <returns>A formatted string representation of the byte count.</returns>
    private static string FormatBytes(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB", "TB", "PB" };
        int counter = 0;
        double number = bytes;

        while (Math.Round(number / 1024) >= 1)
        {
            number /= 1024;
            counter++;
        }

        return $"{number:N1} {suffixes[counter]}";
    }
}
