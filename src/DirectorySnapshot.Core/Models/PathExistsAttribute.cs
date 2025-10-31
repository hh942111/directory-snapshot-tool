// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel.DataAnnotations;
using System.IO;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Validation attribute that ensures a path exists and is accessible.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class PathExistsAttribute : ValidationAttribute
{
    /// <summary>
    /// Gets or sets a value indicating whether the path must be absolute.
    /// </summary>
    public bool RequireAbsolute { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the path must be a directory.
    /// </summary>
    public bool RequireDirectory { get; set; } = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="PathExistsAttribute"/> class.
    /// </summary>
    public PathExistsAttribute()
        : base("The path '{0}' does not exist or is not accessible.")
    {
    }

    /// <summary>
    /// Validates the specified value with respect to the current validation attribute.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="validationContext">The context information about the validation operation.</param>
    /// <returns>An instance of the <see cref="ValidationResult"/> class.</returns>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null or string { Length: 0 })
        {
            return new ValidationResult("Path cannot be null or empty.", new[] { validationContext.MemberName ?? string.Empty });
        }

        if (value is not string path)
        {
            return new ValidationResult("Path must be a string.", new[] { validationContext.MemberName ?? string.Empty });
        }

        try
        {
            // Normalize the path
            path = Path.GetFullPath(path);

            // Check if absolute path is required
            if (RequireAbsolute && !Path.IsPathRooted(path))
            {
                return new ValidationResult(
                    $"The path '{path}' must be an absolute path.",
                    new[] { validationContext.MemberName ?? string.Empty });
            }

            // Check if path exists
            if (RequireDirectory)
            {
                if (!Directory.Exists(path))
                {
                    return new ValidationResult(
                        $"The directory '{path}' does not exist or is not accessible.",
                        new[] { validationContext.MemberName ?? string.Empty });
                }
            }
            else
            {
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    return new ValidationResult(
                        $"The path '{path}' does not exist or is not accessible.",
                        new[] { validationContext.MemberName ?? string.Empty });
                }
            }

            // Test accessibility by attempting to enumerate directory
            if (RequireDirectory)
            {
                try
                {
                    _ = Directory.EnumerateFileSystemEntries(path).Take(1).ToList();
                }
                catch (UnauthorizedAccessException)
                {
                    return new ValidationResult(
                        $"Access to the directory '{path}' is denied.",
                        new[] { validationContext.MemberName ?? string.Empty });
                }
                catch (DirectoryNotFoundException)
                {
                    return new ValidationResult(
                        $"The directory '{path}' does not exist.",
                        new[] { validationContext.MemberName ?? string.Empty });
                }
                catch (IOException ex)
                {
                    return new ValidationResult(
                        $"I/O error accessing directory '{path}': {ex.Message}",
                        new[] { validationContext.MemberName ?? string.Empty });
                }
            }

            return ValidationResult.Success;
        }
        catch (ArgumentException ex)
        {
            return new ValidationResult(
                $"Invalid path '{path}': {ex.Message}",
                new[] { validationContext.MemberName ?? string.Empty });
        }
        catch (NotSupportedException ex)
        {
            return new ValidationResult(
                $"Unsupported path format '{path}': {ex.Message}",
                new[] { validationContext.MemberName ?? string.Empty });
        }
        catch (Exception ex)
        {
            return new ValidationResult(
                $"Error validating path '{path}': {ex.Message}",
                new[] { validationContext.MemberName ?? string.Empty });
        }
    }
}
