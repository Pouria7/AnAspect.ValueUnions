using Microsoft.CodeAnalysis;

namespace ValueUnions.Generator.Diagnostics
{
    internal static class DiagnosticDescriptors
    {
        private const string Category = "ValueUnions";
        private const string HelpLinkBase = "https://github.com/Pouria7/AnAspect.ValueUnions#";

        public static readonly DiagnosticDescriptor InvalidTargetType = new DiagnosticDescriptor(
            id: "VU001",
            title: "Invalid ValueUnion target declaration",
            messageFormat: "Type '{0}' must be a non-generic, non-nested readonly partial struct",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Types annotated with [ValueUnion] must be top-level, non-generic readonly partial structs (ref structs are not supported).",
            helpLinkUri: HelpLinkBase + "vu001");

        public static readonly DiagnosticDescriptor DuplicateCaseType = new DiagnosticDescriptor(
            id: "VU002",
            title: "Duplicate ValueUnion case type",
            messageFormat: "Duplicate case type '{0}' in [ValueUnion] on '{1}'",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "Each case type in a [ValueUnion] declaration must be distinct.",
            helpLinkUri: HelpLinkBase + "vu002");

        public static readonly DiagnosticDescriptor UnsupportedCaseType = new DiagnosticDescriptor(
            id: "VU003",
            title: "Unsupported ValueUnion case type",
            messageFormat: "Case type '{0}' on '{1}' is unsupported: {2}",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "ValueUnions supports unmanaged primitives, enums, bool, char, Half, unmanaged structs, and reference types (string, classes, interfaces, arrays, delegates). Managed structs, ref structs, Nullable<T>, pointers, dynamic, and unbound generics are not supported.",
            helpLinkUri: HelpLinkBase + "vu003");

        public static readonly DiagnosticDescriptor AllReferenceCases = new DiagnosticDescriptor(
            id: "VU004",
            title: "All ValueUnion cases are reference types",
            messageFormat: "All case types on '{0}' are reference types; the built-in C# 15 'union' is already optimal",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "When every case is a reference type, a single object? reference union avoids the extra _tag byte and padding.",
            helpLinkUri: HelpLinkBase + "vu004");

        public static readonly DiagnosticDescriptor CaseCountOutOfRecommendedRange = new DiagnosticDescriptor(
            id: "VU005",
            title: "ValueUnion case count outside recommended range",
            messageFormat: "Union '{0}' has {1} case(s); 2 to 8 cases are recommended",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A union should typically declare between 2 and 8 case types.",
            helpLinkUri: HelpLinkBase + "vu005");

        public static readonly DiagnosticDescriptor PerformanceLayoutFallback = new DiagnosticDescriptor(
            id: "VU006",
            title: "Union uses larger or explicit-layout storage",
            messageFormat: "Union '{0}' uses {1} due to case type(s): {2}. {3} Set SuppressPerformanceWarnings = true on [ValueUnion] to suppress this warning.",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "Unions containing unknown custom unmanaged structs fall back to a nested LayoutKind.Explicit Payload (inhibiting JIT struct promotion), and unions with >8-byte value payloads require a wider 16-byte+ payload (increasing copy/ABI cost).",
            helpLinkUri: HelpLinkBase + "vu006");

        public static readonly DiagnosticDescriptor MultipleValueUnionAttributes = new DiagnosticDescriptor(
            id: "VU007",
            title: "Multiple ValueUnion attributes",
            messageFormat: "Type '{0}' has more than one [ValueUnion] attribute; use either [ValueUnion(typeof(...))] or [ValueUnion<...>], not both",
            category: Category,
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: "A union struct must declare its case types with exactly one [ValueUnion] attribute (either the typeof form or the generic form).",
            helpLinkUri: HelpLinkBase + "vu007");
    }
}
