// This file is used by Code Analysis to maintain SuppressMessage
// attributes that are applied to this project.
// Project-level suppressions either have no target or are given
// a specific target and scoped to a namespace, type, member, etc.

using System.Diagnostics.CodeAnalysis;

// Suppress CA1848 for logging performance in development builds
[assembly: SuppressMessage("Performance", "CA1848:Use the LoggerMessage delegates", Justification = "Acceptable in development builds", Scope = "module")]

// Suppress StyleCop rules that are causing bulk errors during TDD phase
[assembly: SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1413:Use trailing comma in multi-line initializers", Justification = "Not critical for TDD phase")]
[assembly: SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1116:Split parameters should start on line after declaration", Justification = "Not critical for TDD phase")]
[assembly: SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1117:Parameters should be on same line or separate lines", Justification = "Not critical for TDD phase")]
[assembly: SuppressMessage("StyleCop.CSharp.ReadabilityRules", "SA1118:Parameter should not span multiple lines", Justification = "Not critical for TDD phase")]
[assembly: SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1633:File should have header", Justification = "Not required for internal development")]
[assembly: SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1200:Using directives should be placed correctly", Justification = "Modern C# style preference")]