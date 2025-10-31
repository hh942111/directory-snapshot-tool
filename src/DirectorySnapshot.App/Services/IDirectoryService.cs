using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// Service for basic directory operations required by the UI
    /// </summary>
    public interface IDirectoryService
    {
        /// <summary>
        /// Gets directory information for the specified path
        /// </summary>
        /// <param name="directoryPath">The directory path</param>
        /// <returns>Directory information</returns>
        Task<DirectoryInfo?> GetDirectoryInfoAsync(string directoryPath);

        /// <summary>
        /// Validates if a directory path exists and is accessible
        /// </summary>
        /// <param name="directoryPath">The directory path to validate</param>
        /// <returns>True if valid and accessible</returns>
        Task<bool> ValidateDirectoryAsync(string directoryPath);

        /// <summary>
        /// Gets a list of recently accessed directories
        /// </summary>
        /// <returns>List of recent directory paths</returns>
        Task<IEnumerable<string>> GetRecentDirectoriesAsync();

        /// <summary>
        /// Adds a directory to the recent directories list
        /// </summary>
        /// <param name="directoryPath">The directory path to add</param>
        Task AddToRecentDirectoriesAsync(string directoryPath);
    }
}