; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md
;
; EC1010+ are reported only by the source generator; release tracking covers DiagnosticAnalyzers.

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
EC1001 | EvilBrains.ApiClient | Error | Controller must declare a [Route] attribute
EC1002 | EvilBrains.ApiClient | Error | Action must have exactly one HTTP method attribute with a route template
EC1003 | EvilBrains.ApiClient | Error | Route template must not start with '/' or '~' and must not contain tokens, catch-all or empty placeholders
EC1004 | EvilBrains.ApiClient | Error | Route literal segments must be kebab-case
EC1005 | EvilBrains.ApiClient | Error | Action parameter must have exactly one binding attribute or be a CancellationToken
EC1006 | EvilBrains.ApiClient | Error | Controller route template must open with the 'api' segment
