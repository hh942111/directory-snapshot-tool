// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Represents a configured target directory for snapshot management.
/// This class supports MVVM patterns through INotifyPropertyChanged and includes
/// comprehensive validation for directory paths and ignore patterns.
/// </summary>
public sealed class DirectoryConfiguration : INotifyPropertyChanged, IEquatable<DirectoryConfiguration>
{
    private Guid _id;
    private string _name = string.Empty;
    private string _path = string.Empty;
    private bool _isActive = true;
    private List<string> _ignorePatterns = new();
    private DateTime _createdAt;
    private DateTime? _lastSnapshotAt;

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfiguration"/> class.
    /// </summary>
    public DirectoryConfiguration()
    {
        _id = Guid.NewGuid();
        _createdAt = DateTime.UtcNow;
        _ignorePatterns = new List<string>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfiguration"/> class with specified parameters.
    /// </summary>
    /// <param name="name">The user-friendly name for the directory configuration.</param>
    /// <param name="path">The absolute path to the directory to monitor.</param>
    /// <param name="isActive">A value indicating whether the directory is currently monitored.</param>
    /// <param name="ignorePatterns">Optional collection of file/folder patterns to ignore.</param>
    /// <exception cref="ArgumentException">Thrown when name or path is null or empty.</exception>
    public DirectoryConfiguration(string name, string path, bool isActive = true, IEnumerable<string>? ignorePatterns = null)
        : this()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _name = name.Trim();
        _path = NormalizePath(path);
        _isActive = isActive;

        if (ignorePatterns != null)
        {
            _ignorePatterns = ignorePatterns.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        }
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets or sets the unique identifier for this directory configuration.
    /// </summary>
    [JsonPropertyName("id")]
    public Guid Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    /// <summary>
    /// Gets or sets the user-friendly name for this directory configuration.
    /// Must not be empty and cannot exceed 100 characters.
    /// </summary>
    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 100 characters.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value?.Trim() ?? string.Empty);
    }

    /// <summary>
    /// Gets or sets the absolute path to the directory to monitor.
    /// Must exist, be accessible, and be an absolute path.
    /// </summary>
    [JsonPropertyName("path")]
    [Required(ErrorMessage = "Path is required.")]
    [PathExists(RequireAbsolute = true, RequireDirectory = true)]
    public string Path
    {
        get => _path;
        set => SetProperty(ref _path, NormalizePath(value ?? string.Empty));
    }

    /// <summary>
    /// Gets or sets a value indicating whether this directory is currently being monitored.
    /// </summary>
    [JsonPropertyName("isActive")]
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    /// <summary>
    /// Gets or sets the list of file/folder patterns to ignore during snapshots.
    /// Patterns can be glob patterns (e.g., "*.tmp", "bin/*") or regular expressions.
    /// </summary>
    [JsonPropertyName("ignorePatterns")]
    [ValidIgnorePatterns(AllowGlob = true, AllowRegex = true)]
    public List<string> IgnorePatterns
    {
        get => _ignorePatterns;
        set => SetProperty(ref _ignorePatterns, value ?? new List<string>());
    }

    /// <summary>
    /// Gets or sets the UTC timestamp when this configuration was created.
    /// </summary>
    [JsonPropertyName("createdAt")]
    [Required]
    public DateTime CreatedAt
    {
        get => _createdAt;
        set => SetProperty(ref _createdAt, value);
    }

    /// <summary>
    /// Gets or sets the UTC timestamp of the most recent snapshot taken for this directory.
    /// Null if no snapshots have been taken yet.
    /// </summary>
    [JsonPropertyName("lastSnapshotAt")]
    public DateTime? LastSnapshotAt
    {
        get => _lastSnapshotAt;
        set => SetProperty(ref _lastSnapshotAt, value);
    }

    /// <summary>
    /// Gets a value indicating whether this directory configuration has any snapshots.
    /// </summary>
    [JsonIgnore]
    public bool HasSnapshots => LastSnapshotAt.HasValue;

    /// <summary>
    /// Gets the display name for this configuration, combining the name and path.
    /// </summary>
    [JsonIgnore]
    public string DisplayName => $"{Name} ({Path})";

    /// <summary>
    /// Adds a new ignore pattern to the collection if it's not already present.
    /// </summary>
    /// <param name="pattern">The pattern to add. Must not be null or whitespace.</param>
    /// <returns><c>true</c> if the pattern was added; <c>false</c> if it already exists.</returns>
    /// <exception cref="ArgumentException">Thrown when pattern is null or whitespace.</exception>
    public bool AddIgnorePattern(string pattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        var trimmedPattern = pattern.Trim();
        if (_ignorePatterns.Contains(trimmedPattern, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        _ignorePatterns.Add(trimmedPattern);
        OnPropertyChanged(nameof(IgnorePatterns));
        return true;
    }

    /// <summary>
    /// Removes an ignore pattern from the collection.
    /// </summary>
    /// <param name="pattern">The pattern to remove.</param>
    /// <returns><c>true</c> if the pattern was removed; <c>false</c> if it wasn't found.</returns>
    public bool RemoveIgnorePattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return false;
        }

        var trimmedPattern = pattern.Trim();
        var removed = false;

        // Remove all matching patterns (case-insensitive)
        for (int i = _ignorePatterns.Count - 1; i >= 0; i--)
        {
            if (string.Equals(_ignorePatterns[i], trimmedPattern, StringComparison.OrdinalIgnoreCase))
            {
                _ignorePatterns.RemoveAt(i);
                removed = true;
            }
        }

        if (removed)
        {
            OnPropertyChanged(nameof(IgnorePatterns));
        }

        return removed;
    }

    /// <summary>
    /// Clears all ignore patterns from the collection.
    /// </summary>
    public void ClearIgnorePatterns()
    {
        if (_ignorePatterns.Count > 0)
        {
            _ignorePatterns.Clear();
            OnPropertyChanged(nameof(IgnorePatterns));
        }
    }

    /// <summary>
    /// Updates the last snapshot timestamp to the current UTC time.
    /// </summary>
    public void UpdateLastSnapshotTime()
    {
        LastSnapshotAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Determines whether the specified object is equal to the current object.
    /// </summary>
    /// <param name="obj">The object to compare with the current object.</param>
    /// <returns><c>true</c> if the specified object is equal to the current object; otherwise, <c>false</c>.</returns>
    public override bool Equals(object? obj)
    {
        return Equals(obj as DirectoryConfiguration);
    }

    /// <summary>
    /// Indicates whether the current object is equal to another object of the same type.
    /// </summary>
    /// <param name="other">An object to compare with this object.</param>
    /// <returns><c>true</c> if the current object is equal to the other parameter; otherwise, <c>false</c>.</returns>
    public bool Equals(DirectoryConfiguration? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Id == other.Id &&
               string.Equals(Name, other.Name, StringComparison.Ordinal) &&
               string.Equals(Path, other.Path, StringComparison.OrdinalIgnoreCase) &&
               IsActive == other.IsActive &&
               IgnorePatterns.SequenceEqual(other.IgnorePatterns, StringComparer.OrdinalIgnoreCase) &&
               CreatedAt == other.CreatedAt &&
               LastSnapshotAt == other.LastSnapshotAt;
    }

    /// <summary>
    /// Returns a hash code for this instance.
    /// </summary>
    /// <returns>A hash code for this instance, suitable for use in hashing algorithms and data structures like a hash table.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Id);
        hash.Add(Name, StringComparer.Ordinal);
        hash.Add(Path, StringComparer.OrdinalIgnoreCase);
        hash.Add(IsActive);

        // Include ignore patterns in hash calculation
        foreach (var pattern in IgnorePatterns.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            hash.Add(pattern, StringComparer.OrdinalIgnoreCase);
        }

        hash.Add(CreatedAt);
        hash.Add(LastSnapshotAt);

        return hash.ToHashCode();
    }

    /// <summary>
    /// Returns a string that represents the current object.
    /// </summary>
    /// <returns>A string that represents the current object.</returns>
    public override string ToString()
    {
        var status = IsActive ? "Active" : "Inactive";
        var snapshotInfo = HasSnapshots ? $", Last Snapshot: {LastSnapshotAt:yyyy-MM-dd HH:mm:ss} UTC" : ", No Snapshots";
        var patternCount = IgnorePatterns.Count;
        var patternInfo = patternCount > 0 ? $", {patternCount} Ignore Pattern{(patternCount == 1 ? "" : "s")}" : "";

        return $"DirectoryConfiguration: {Name} [{status}] - {Path}{snapshotInfo}{patternInfo}";
    }

    /// <summary>
    /// Creates a shallow copy of the current DirectoryConfiguration.
    /// </summary>
    /// <returns>A shallow copy of the current DirectoryConfiguration.</returns>
    public DirectoryConfiguration Clone()
    {
        return new DirectoryConfiguration(Name, Path, IsActive, IgnorePatterns)
        {
            Id = Id,
            CreatedAt = CreatedAt,
            LastSnapshotAt = LastSnapshotAt
        };
    }

    /// <summary>
    /// Normalizes the specified path by converting it to an absolute path and standardizing path separators.
    /// </summary>
    /// <param name="path">The path to normalize.</param>
    /// <returns>The normalized absolute path.</returns>
    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return System.IO.Path.GetFullPath(path.Trim());
        }
        catch
        {
            // If path normalization fails, return the original trimmed path
            return path.Trim();
        }
    }

    /// <summary>
    /// Sets the property value and raises the PropertyChanged event if the value has changed.
    /// </summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="field">The field backing the property.</param>
    /// <param name="value">The new value.</param>
    /// <param name="propertyName">The name of the property. This is automatically provided by the compiler.</param>
    /// <returns><c>true</c> if the property value was changed; otherwise, <c>false</c>.</returns>
    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>
    /// Raises the PropertyChanged event.
    /// </summary>
    /// <param name="propertyName">The name of the property that changed.</param>
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
