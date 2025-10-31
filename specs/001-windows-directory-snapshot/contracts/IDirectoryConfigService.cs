using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for directory configuration management
    /// </summary>
    public interface IDirectoryConfigService
    {
        /// <summary>
        /// Creates a new directory configuration
        /// </summary>
        /// <param name="name">User-friendly name for the directory</param>
        /// <param name="path">Directory path to monitor</param>
        /// <param name="ignorePatterns">Optional file/folder patterns to ignore</param>
        /// <returns>Created directory configuration</returns>
        Task<DirectoryConfigResult> CreateDirectoryConfigAsync(
            string name,
            string path,
            IEnumerable<string> ignorePatterns = null);

        /// <summary>
        /// Updates an existing directory configuration
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <param name="name">New name</param>
        /// <param name="path">New path</param>
        /// <param name="ignorePatterns">New ignore patterns</param>
        /// <param name="isActive">Active status</param>
        /// <returns>Update result</returns>
        Task<DirectoryConfigResult> UpdateDirectoryConfigAsync(
            Guid id,
            string name = null,
            string path = null,
            IEnumerable<string> ignorePatterns = null,
            bool? isActive = null);

        /// <summary>
        /// Gets all directory configurations
        /// </summary>
        /// <returns>List of directory configurations</returns>
        Task<IEnumerable<DirectoryConfigInfo>> GetDirectoryConfigsAsync();

        /// <summary>
        /// Gets active directory configurations only
        /// </summary>
        /// <returns>List of active directory configurations</returns>
        Task<IEnumerable<DirectoryConfigInfo>> GetActiveDirectoryConfigsAsync();

        /// <summary>
        /// Gets a specific directory configuration by ID
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <returns>Directory configuration or null if not found</returns>
        Task<DirectoryConfigInfo> GetDirectoryConfigAsync(Guid id);

        /// <summary>
        /// Gets a directory configuration by path
        /// </summary>
        /// <param name="path">Directory path</param>
        /// <returns>Directory configuration or null if not found</returns>
        Task<DirectoryConfigInfo> GetDirectoryConfigByPathAsync(string path);

        /// <summary>
        /// Deletes a directory configuration and all its snapshots
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <returns>True if successfully deleted</returns>
        Task<bool> DeleteDirectoryConfigAsync(Guid id);

        /// <summary>
        /// Validates if a directory path is accessible and valid for configuration
        /// </summary>
        /// <param name="path">Directory path to validate</param>
        /// <returns>Validation result</returns>
        Task<ValidationResult> ValidateDirectoryPathAsync(string path);

        /// <summary>
        /// Validates ignore patterns for syntax correctness
        /// </summary>
        /// <param name="patterns">Patterns to validate</param>
        /// <returns>Validation result</returns>
        ValidationResult ValidateIgnorePatterns(IEnumerable<string> patterns);

        /// <summary>
        /// Activates or deactivates a directory configuration
        /// </summary>
        /// <param name="id">Configuration ID</param>
        /// <param name="isActive">Active status</param>
        /// <returns>True if successfully updated</returns>
        Task<bool> SetDirectoryActiveStatusAsync(Guid id, bool isActive);
    }

    public class DirectoryConfigResult
    {
        public bool Success { get; set; }
        public DirectoryConfigInfo DirectoryConfig { get; set; }
        public string ErrorMessage { get; set; }
        public Exception Exception { get; set; }
    }

    public class DirectoryConfigInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public bool IsActive { get; set; }
        public IEnumerable<string> IgnorePatterns { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastSnapshotAt { get; set; }
        public int SnapshotCount { get; set; }
        public long TotalSnapshotSize { get; set; }
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
        public IEnumerable<string> Warnings { get; set; }
    }
}