; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
EC0001 | EvilBrains.Style | Warning | Single-line comment should begin with a space
EC0002 | EvilBrains.Style | Warning | Single-line comment should be preceded by a blank line
EC0003 | EvilBrains.Style | Warning | Single-line comment should not be followed by a blank line
EC0004 | EvilBrains.Style | Warning | Using directives should be ordered
EC0005 | EvilBrains.Usage | Warning | ArgumentNullException.ThrowIfNull guards a non-nullable parameter
EC0006 | EvilBrains.Style | Warning | Member should have a block body
EC0007 | EvilBrains.Design | Warning | Controller must not take constructor dependencies
EC0008 | EvilBrains.Design | Warning | Action parameters must run [FromServices], [FromRoute], [FromQuery], [FromBody], CancellationToken
EC0009 | EvilBrains.Usage | Warning | Entity is reached through Set<TEntity>() instead of its typed DbSet
EC0010 | EvilBrains.Usage | Warning | Where predicate joins conditions with '&&'
