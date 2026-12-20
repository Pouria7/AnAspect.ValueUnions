; Unshipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules
Rule ID | Category | Severity | Notes
--------|----------|----------|-------
VU001 | ValueUnions | Error | InvalidTargetType
VU002 | ValueUnions | Error | DuplicateCaseType
VU003 | ValueUnions | Error | UnsupportedCaseType
VU004 | ValueUnions | Warning | AllReferenceCases
VU005 | ValueUnions | Warning | CaseCountOutOfRecommendedRange
VU006 | ValueUnions | Warning | PerformanceLayoutFallback
VU007 | ValueUnions | Error | MultipleValueUnionAttributes
