// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License.

using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileSystemGlobbing;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Validation attribute that ensures ignore patterns are valid regex or glob patterns.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class ValidIgnorePatternsAttribute : ValidationAttribute
{
    /// <summary>
    /// Gets or sets a value indicating whether to allow regex patterns.
    /// </summary>
    public bool AllowRegex { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to allow glob patterns.
    /// </summary>
    public bool AllowGlob { get; set; } = true;

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidIgnorePatternsAttribute"/> class.
    /// </summary>
    public ValidIgnorePatternsAttribute()
        : base("One or more ignore patterns are invalid.")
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
        if (value is null)
        {
            return ValidationResult.Success; // Allow null collections
        }

        if (value is not IEnumerable<string> patterns)
        {
            return new ValidationResult(
                "Ignore patterns must be a collection of strings.",
                new[] { validationContext.MemberName ?? string.Empty });
        }

        var patternList = patterns.ToList();
        var invalidPatterns = new List<string>();

        foreach (var pattern in patternList)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                invalidPatterns.Add("(empty pattern)");
                continue;
            }

            var trimmedPattern = pattern.Trim();

            // Check if it's a valid glob pattern
            bool isValidGlob = false;
            if (AllowGlob)
            {
                isValidGlob = IsValidGlobPattern(trimmedPattern);
            }

            // Check if it's a valid regex pattern
            bool isValidRegex = false;
            if (AllowRegex)
            {
                isValidRegex = IsValidRegexPattern(trimmedPattern);
            }

            // If neither glob nor regex validation passed, it's invalid
            if (!isValidGlob && !isValidRegex)
            {
                invalidPatterns.Add(trimmedPattern);
            }
        }

        if (invalidPatterns.Count > 0)
        {
            var errorMessage = invalidPatterns.Count == 1
                ? $"Invalid ignore pattern: '{invalidPatterns[0]}'"
                : $"Invalid ignore patterns: {string.Join(", ", invalidPatterns.Select(p => $"'{p}'"))}";

            return new ValidationResult(
                errorMessage,
                new[] { validationContext.MemberName ?? string.Empty });
        }

        return ValidationResult.Success;
    }

    /// <summary>
    /// Determines whether the specified pattern is a valid glob pattern.
    /// </summary>
    /// <param name="pattern">The pattern to validate.</param>
    /// <returns><c>true</c> if the pattern is a valid glob pattern; otherwise, <c>false</c>.</returns>
    private static bool IsValidGlobPattern(string pattern)
    {
        try
        {
            // Use Microsoft.Extensions.FileSystemGlobbing to validate glob patterns
            var matcher = new Matcher();
            matcher.AddInclude(pattern);

            // If we can create the matcher without exception, it's likely valid
            // Test with a simple path to ensure the pattern compiles correctly
            _ = matcher.Match("test/file.txt");
            return true;
        }
        catch (ArgumentException)
        {
            // Invalid glob pattern
            return false;
        }
        catch (Exception)
        {
            // Other exceptions during glob compilation
            return false;
        }
    }

    /// <summary>
    /// Determines whether the specified pattern is a valid regex pattern.
    /// </summary>
    /// <param name="pattern">The pattern to validate.</param>
    /// <returns><c>true</c> if the pattern is a valid regex pattern; otherwise, <c>false</c>.</returns>
    private static bool IsValidRegexPattern(string pattern)
    {
        try
        {
            // Try to compile the regex with a reasonable timeout
            var regex = new Regex(pattern, RegexOptions.Compiled, TimeSpan.FromMilliseconds(1000));

            // Test with a simple string to ensure the pattern works
            _ = regex.IsMatch("test");
            return true;
        }
        catch (ArgumentException)
        {
            // Invalid regex pattern
            return false;
        }
        catch (RegexMatchTimeoutException)
        {
            // Pattern is too complex or causes infinite loops
            return false;
        }
        catch (Exception)
        {
            // Other exceptions during regex compilation
            return false;
        }
    }
}
