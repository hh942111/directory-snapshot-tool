// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

// General suppressions for the DirectorySnapshot.Core project

// CA1031: Do not catch general exception types
[assembly: SuppressMessage("Design", "CA1031:Do not catch general exception types",
    Justification = "General exception handling is needed for robust error handling in snapshot operations")]

// CA1303: Do not pass literals as localized parameters
[assembly: SuppressMessage("Globalization", "CA1303:Do not pass literals as localized parameters",
    Justification = "This application is currently English-only and localization is not required")]

// CA1305: Specify IFormatProvider
[assembly: SuppressMessage("Globalization", "CA1305:Specify IFormatProvider",
    Justification = "Current culture formatting is acceptable for this application")]

// CA1822: Mark members as static
[assembly: SuppressMessage("Performance", "CA1822:Mark members as static",
    Justification = "Some instance methods are required for dependency injection and testability")]

// CA2007: Consider calling ConfigureAwait on the awaited task
[assembly: SuppressMessage("Reliability", "CA2007:Consider calling ConfigureAwait on the awaited task",
    Justification = "ConfigureAwait(false) is not needed in application code")]

// SA1633: File should have header
[assembly: SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1633:File should have header",
    Justification = "File headers are not required for this project")]

// SA1200: Using directives should be placed correctly
[assembly: SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1200:Using directives should be placed correctly",
    Justification = "Global usings are used in this project")]