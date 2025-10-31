using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces;

/// <summary>
/// Service for directory operations and management.
/// </summary>
public interface IDirectoryService
{
    /// <summary>
    /// Gets the list of directories in the specified path.
    /// </summary>
    /// <param name="path">The directory path to scan.</param>
    /// <returns>A collection of directory paths.</returns>
    Task<IEnumerable<string>> GetDirectoriesAsync(string path);

    /// <summary>
    /// Gets the list of files in the specified directory.
    /// </summary>
    /// <param name="path">The directory path to scan.</param>
    /// <returns>A collection of file paths.</returns>
    Task<IEnumerable<string>> GetFilesAsync(string path);

    /// <summary>
    /// Checks if the specified directory exists.
    /// </summary>
    /// <param name="path">The directory path to check.</param>
    /// <returns>True if the directory exists; otherwise, false.</returns>
    bool DirectoryExists(string path);

    /// <summary>
    /// Creates a directory at the specified path.
    /// </summary>
    /// <param name="path">The directory path to create.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task CreateDirectoryAsync(string path);

    /// <summary>
    /// Gets the size of the directory in bytes.
    /// </summary>
    /// <param name="path">The directory path.</param>
    /// <returns>The directory size in bytes.</returns>
    Task<long> GetDirectorySizeAsync(string path);

    /// <summary>
    /// Gets the count of files in the directory.
    /// </summary>
    /// <param name="path">The directory path.</param>
    /// <returns>The number of files in the directory.</returns>
    Task<int> GetFileCountAsync(string path);
}