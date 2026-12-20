using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ValueUnions.Generator.Diagnostics;
using ValueUnions.Generator.Model;

namespace ValueUnions.Generator.Extraction
{
    internal static class UnionModelExtractor
    {
        private const string UnionAttributeMetadataName = "System.Runtime.CompilerServices.UnionAttribute";
        private const string UnsafeMetadataName = "System.Runtime.CompilerServices.Unsafe";
        private const string MemoryMarshalMetadataName = "System.Runtime.InteropServices.MemoryMarshal";
        private const string NotNullWhenAttributeMetadataName = "System.Diagnostics.CodeAnalysis.NotNullWhenAttribute";
        private const string BitConverterMetadataName = "System.BitConverter";
        private const string HashCodeMetadataName = "System.HashCode";
        private const int MaxCaseCount = 254;
        private const int MinRecommendedCaseCount = 2;
        private const int MaxRecommendedCaseCount = 8;

        private static readonly Dictionary<string, int> WellKnownStructByteSizes = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            // 4-byte fixed-size unmanaged structs
            { "System.DateOnly", 4 },
            { "UnityEngine.Color32", 4 },

            // 8-byte fixed-size unmanaged structs
            { "System.DateTime", 8 },
            { "System.TimeSpan", 8 },
            { "System.TimeOnly", 8 },
            { "System.Numerics.Vector2", 8 },
            { "UnityEngine.Vector2", 8 },
            { "Unity.Mathematics.float2", 8 },

            // 12-byte fixed-size unmanaged structs (non-exact for Unsafe.BitCast!)
            { "System.Numerics.Vector3", 12 },
            { "UnityEngine.Vector3", 12 },
            { "Unity.Mathematics.float3", 12 },

            // 16-byte fixed-size unmanaged structs
            { "System.Guid", 16 },
            // Kept in Tier 2 for consistent layout rules and to avoid pulling mixed unions
            // (e.g. GuidOrDecimal) into Tier 3 / 32-byte alignment, despite STLF stalls on
            // isolated DecimalOrInt BitCast microbenchmarks.
            { "System.Decimal", 16 },
            { "System.DateTimeOffset", 16 },
            { "System.Int128", 16 },
            { "System.UInt128", 16 },
            { "System.Numerics.Vector4", 16 },
            { "System.Numerics.Quaternion", 16 },
            { "UnityEngine.Vector4", 16 },
            { "UnityEngine.Quaternion", 16 },
            { "UnityEngine.Color", 16 },
            { "Unity.Mathematics.float4", 16 },
            { "Unity.Mathematics.quaternion", 16 },
        };

        public static ExtractionResult Extract(GeneratorAttributeSyntaxContext context)
        {
            var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

            if (context.TargetSymbol is not INamedTypeSymbol typeSymbol ||
                context.TargetNode is not TypeDeclarationSyntax typeDecl)
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            LocationInfo targetLocation = LocationInfo.FromLocation(typeDecl.Identifier.GetLocation());

            if (!IsValidTargetStruct(typeSymbol, typeDecl, out bool isRecordStruct))
            {
                diagnostics.Add(CreateDiagnostic(DiagnosticDescriptors.InvalidTargetType, targetLocation, typeSymbol.Name));
                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            if (context.Attributes.Length == 0)
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            AttributeData attribute = context.Attributes[0];
            LocationInfo attributeLocation = LocationInfo.FromLocation(
                attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? typeDecl.Identifier.GetLocation());

            // [ValueUnion(...)] and [ValueUnion<...>] are distinct attribute classes, so both can be applied to the
            // same struct. Only the provider for the lowest arity handles the struct (and reports VU007); the others
            // bail out so the same hint name is never emitted twice.
            int unionAttributeCount = CountUnionAttributes(typeSymbol, out int lowestArity);
            if (unionAttributeCount > 1)
            {
                if (GetUnionAttributeArity(attribute) == lowestArity)
                {
                    diagnostics.Add(CreateDiagnostic(DiagnosticDescriptors.MultipleValueUnionAttributes, targetLocation, typeSymbol.Name));
                }

                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            if (!TryGetCaseTypes(attribute, out List<ITypeSymbol?> caseTypes))
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            if (caseTypes.Count > MaxCaseCount)
            {
                diagnostics.Add(CreateDiagnostic(
                    DiagnosticDescriptors.UnsupportedCaseType,
                    attributeLocation,
                    $"{caseTypes.Count} cases",
                    typeSymbol.Name,
                    $"maximum of {MaxCaseCount} case types exceeded"));
                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            bool suppressPerformanceWarnings = false;
            foreach (KeyValuePair<string, TypedConstant> namedArg in attribute.NamedArguments)
            {
                if (namedArg.Key == "SuppressPerformanceWarnings" && namedArg.Value.Value is bool suppressFlag)
                {
                    suppressPerformanceWarnings = suppressFlag;
                }
            }

            Compilation compilation = context.SemanticModel.Compilation;
            INamedTypeSymbol? halfType = compilation.GetTypeByMetadataName("System.Half");

            bool isUnionMode = compilation.GetTypeByMetadataName(UnionAttributeMetadataName) is not null;
            bool hasUnsafeBitCast = HasUnsafeBitCastMethod(compilation);
            FloatBitCastMode singleBitCastMode = DetermineFloatBitCastMode(compilation, hasUnsafeBitCast, "SingleToInt32Bits", "Int32BitsToSingle");
            FloatBitCastMode doubleBitCastMode = DetermineFloatBitCastMode(compilation, hasUnsafeBitCast, "DoubleToInt64Bits", "Int64BitsToDouble");
            StructBitCastMode structBitCastMode = DetermineStructBitCastMode(compilation, hasUnsafeBitCast);
            bool allowUnsafe = compilation.Options is CSharpCompilationOptions { AllowUnsafe: true };
            bool hasNotNullWhenAttribute = compilation.GetTypeByMetadataName(NotNullWhenAttributeMetadataName) is not null;
            bool hasHashCodeCombine = HasHashCodeCombineMethod(compilation);

            ImmutableArray<CaseModel>.Builder caseBuilder = ImmutableArray.CreateBuilder<CaseModel>(caseTypes.Count);
            var seenTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
            var usedTags = new HashSet<string>(StringComparer.Ordinal) { "TagEmpty" };
            int maxByteSize = 0;
            bool hasTier3Case = false;
            byte tag = 1;
            bool hasError = false;

            foreach (ITypeSymbol? element in caseTypes)
            {
                if (element is not ITypeSymbol caseType)
                {
                    hasError = true;
                    continue;
                }

                if (caseType.TypeKind == TypeKind.Error)
                {
                    hasError = true;
                    continue;
                }

                ITypeSymbol normalizedType = caseType.WithNullableAnnotation(NullableAnnotation.None);
                if (!seenTypes.Add(normalizedType))
                {
                    diagnostics.Add(CreateDiagnostic(
                        DiagnosticDescriptors.DuplicateCaseType,
                        attributeLocation,
                        normalizedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        typeSymbol.Name));
                    hasError = true;
                    continue;
                }

                if (IsExplicitlyUnsupportedType(normalizedType, out string unsupportedReason))
                {
                    diagnostics.Add(CreateDiagnostic(
                        DiagnosticDescriptors.UnsupportedCaseType,
                        attributeLocation,
                        normalizedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        typeSymbol.Name,
                        unsupportedReason));
                    hasError = true;
                    continue;
                }

                string displayName = normalizedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

                if (TryClassifyValueCase(normalizedType, halfType, out CaseKind kind, out CaseKind underlyingKind, out int byteSize, out string typeName, out string baseTag))
                {
                    if (byteSize > maxByteSize)
                    {
                        maxByteSize = byteSize;
                    }

                    string tagName = AllocateTagName(usedTags, baseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(typeName, displayName, tagName, caseName, "F_" + caseName, tag++, kind, underlyingKind, byteSize));
                }
                else if (TryClassifyWellKnownStructCase(normalizedType, out int structByteSize, out string structTypeName, out string structBaseTag))
                {
                    if (structByteSize > maxByteSize)
                    {
                        maxByteSize = structByteSize;
                    }

                    string tagName = AllocateTagName(usedTags, structBaseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(structTypeName, displayName, tagName, caseName, "F_" + caseName, tag++, CaseKind.WellKnownStruct, CaseKind.WellKnownStruct, structByteSize));
                }
                else if (TryClassifyCustomUnmanagedStructCase(normalizedType, out string customTypeName, out string customBaseTag))
                {
                    hasTier3Case = true;
                    string tagName = AllocateTagName(usedTags, customBaseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(customTypeName, displayName, tagName, caseName, "F_" + caseName, tag++, CaseKind.CustomUnmanagedStruct, CaseKind.CustomUnmanagedStruct, 0));
                }
                else if (TryClassifyReferenceCase(normalizedType, out string refTypeName, out string refBaseTag, out bool isString, out bool canHaveImplicitOperator))
                {
                    string tagName = AllocateTagName(usedTags, refBaseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(refTypeName, displayName, tagName, caseName, "F_" + caseName, tag++, CaseKind.Reference, CaseKind.Reference, 0, isString, canHaveImplicitOperator));
                }
                else
                {
                    diagnostics.Add(CreateDiagnostic(
                        DiagnosticDescriptors.UnsupportedCaseType,
                        attributeLocation,
                        displayName,
                        typeSymbol.Name,
                        GetFallbackUnsupportedReason(normalizedType)));
                    hasError = true;
                }
            }

            if (hasError)
            {
                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            ImmutableArray<CaseModel> cases = caseBuilder.ToImmutable();

            PayloadKind payloadKind;
            if (hasTier3Case)
            {
                payloadKind = PayloadKind.ExplicitStruct;
            }
            else if (maxByteSize == 0)
            {
                payloadKind = PayloadKind.None;
            }
            else if (maxByteSize <= 4)
            {
                payloadKind = PayloadKind.UInt32;
            }
            else if (maxByteSize <= 8)
            {
                payloadKind = PayloadKind.UInt64;
            }
            else
            {
                payloadKind = PayloadKind.UInt128;
            }

            // Validate unsafe requirements only when Tier 1 / Tier 2 bit-reinterpretation is actually emitted.
            if (payloadKind != PayloadKind.ExplicitStruct)
            {
                foreach (CaseModel c in cases)
                {
                    bool needsUnsafeFloat =
                        (c.Kind == CaseKind.Single && singleBitCastMode == FloatBitCastMode.UnsafePointer) ||
                        (c.Kind == CaseKind.Double && doubleBitCastMode == FloatBitCastMode.UnsafePointer);
                    bool needsUnsafeStruct =
                        c.Kind == CaseKind.WellKnownStruct && structBitCastMode == StructBitCastMode.UnsafePointer;

                    if ((needsUnsafeFloat || needsUnsafeStruct) && !allowUnsafe)
                    {
                        diagnostics.Add(CreateDiagnostic(
                            DiagnosticDescriptors.UnsupportedCaseType,
                            attributeLocation,
                            c.DisplayName,
                            typeSymbol.Name,
                            "bit reinterpretation on this target framework requires AllowUnsafeBlocks=true"));
                        hasError = true;
                    }
                }

                if (hasError)
                {
                    return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
                }
            }

            if (cases.Length < MinRecommendedCaseCount || cases.Length > MaxRecommendedCaseCount)
            {
                diagnostics.Add(CreateDiagnostic(
                    DiagnosticDescriptors.CaseCountOutOfRecommendedRange,
                    attributeLocation,
                    typeSymbol.Name,
                    cases.Length.ToString(CultureInfo.InvariantCulture)));
            }

            if (cases.Length >= MinRecommendedCaseCount && payloadKind == PayloadKind.None)
            {
                diagnostics.Add(CreateDiagnostic(
                    DiagnosticDescriptors.AllReferenceCases,
                    attributeLocation,
                    typeSymbol.Name));
            }

            EquatableArray<string> performanceWarningCases = CollectPerformanceWarningCases(cases, payloadKind);
            if (!suppressPerformanceWarnings && performanceWarningCases.Count > 0)
            {
                string caseList = FormatCaseList(performanceWarningCases);
                string layoutKindText = payloadKind == PayloadKind.ExplicitStruct
                    ? "Tier 3 explicit-layout Payload"
                    : "a 16-byte value payload (>8 bytes)";
                string tradeOffText = payloadKind == PayloadKind.ExplicitStruct
                    ? "LayoutKind.Explicit can inhibit JIT struct promotion/enregistration."
                    : "Payloads exceeding 8 bytes increase struct size (24+ bytes) and copy/ABI overhead.";

                diagnostics.Add(CreateDiagnostic(
                    DiagnosticDescriptors.PerformanceLayoutFallback,
                    attributeLocation,
                    typeSymbol.Name,
                    layoutKindText,
                    caseList,
                    tradeOffText));
            }

            string? ns = typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNs
                ? containingNs.ToDisplayString()
                : null;
            string accessibility = GetAccessibilityKeyword(typeSymbol.DeclaredAccessibility);
            string hintName = ns is not null ? $"{ns}.{typeSymbol.Name}" : typeSymbol.Name;

            var model = new UnionModel(
                ns,
                accessibility,
                typeSymbol.Name,
                hintName,
                isUnionMode,
                isRecordStruct,
                payloadKind,
                singleBitCastMode,
                doubleBitCastMode,
                structBitCastMode,
                hasNotNullWhenAttribute,
                hasHashCodeCombine,
                suppressPerformanceWarnings,
                performanceWarningCases,
                new EquatableArray<CaseModel>(cases));

            return new ExtractionResult(model, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
        }

        /// <summary>
        /// Reads case types from either attribute form, keeping the full <see cref="ITypeSymbol"/>:
        /// <c>[ValueUnion(typeof(A), typeof(B))]</c> (constructor <c>params Type[]</c>) or
        /// <c>[ValueUnion&lt;A, B&gt;]</c> (attribute type arguments, C# 11+).
        /// </summary>
        private static bool TryGetCaseTypes(AttributeData attribute, out List<ITypeSymbol?> caseTypes)
        {
            caseTypes = new List<ITypeSymbol?>();

            if (attribute.AttributeClass is { IsGenericType: true } genericAttribute)
            {
                foreach (ITypeSymbol typeArgument in genericAttribute.TypeArguments)
                {
                    caseTypes.Add(typeArgument);
                }

                return true;
            }

            if (attribute.ConstructorArguments.Length != 1)
            {
                return false;
            }

            TypedConstant casesArg = attribute.ConstructorArguments[0];
            if (casesArg.Kind != TypedConstantKind.Array || casesArg.Values.IsDefault)
            {
                return false;
            }

            foreach (TypedConstant element in casesArg.Values)
            {
                caseTypes.Add(element.Value as ITypeSymbol);
            }

            return true;
        }

        private static int CountUnionAttributes(INamedTypeSymbol typeSymbol, out int lowestArity)
        {
            int count = 0;
            lowestArity = int.MaxValue;
            foreach (AttributeData candidate in typeSymbol.GetAttributes())
            {
                int arity = GetUnionAttributeArity(candidate);
                if (arity < 0)
                {
                    continue;
                }

                count++;
                if (arity < lowestArity)
                {
                    lowestArity = arity;
                }
            }

            return count;
        }

        /// <summary>Returns the arity of a ValueUnionAttribute (0, 2, 3, 4), or -1 for unrelated attributes.</summary>
        private static int GetUnionAttributeArity(AttributeData attribute)
        {
            INamedTypeSymbol? attributeClass = attribute.AttributeClass;
            if (attributeClass is null ||
                attributeClass.Name != "ValueUnionAttribute" ||
                attributeClass.ContainingType is not null ||
                attributeClass.ContainingNamespace?.ToDisplayString() != "AnAspect.ValueUnions")
            {
                return -1;
            }

            return attributeClass.Arity;
        }

        private static EquatableArray<string> CollectPerformanceWarningCases(ImmutableArray<CaseModel> cases, PayloadKind payloadKind)
        {
            if (payloadKind is not (PayloadKind.ExplicitStruct or PayloadKind.UInt128))
            {
                return EquatableArray<string>.Empty;
            }

            ImmutableArray<string>.Builder builder = ImmutableArray.CreateBuilder<string>();
            foreach (CaseModel c in cases)
            {
                if (payloadKind == PayloadKind.ExplicitStruct && c.Kind == CaseKind.CustomUnmanagedStruct)
                {
                    builder.Add(c.DisplayName);
                }
                else if (payloadKind == PayloadKind.UInt128 && c.ByteSize > 8)
                {
                    builder.Add(c.DisplayName);
                }
            }

            return new EquatableArray<string>(builder.ToImmutable());
        }

        private static string FormatCaseList(EquatableArray<string> cases)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < cases.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }

                sb.Append(cases[i]);
            }

            return sb.ToString();
        }

        private static bool IsValidTargetStruct(INamedTypeSymbol typeSymbol, TypeDeclarationSyntax typeDecl, out bool isRecordStruct)
        {
            isRecordStruct = false;

            if (typeDecl is RecordDeclarationSyntax recordSyntax)
            {
                if (!recordSyntax.IsKind(SyntaxKind.RecordStructDeclaration) ||
                    recordSyntax.ParameterList is { Parameters.Count: > 0 })
                {
                    return false;
                }

                isRecordStruct = true;
            }
            else if (typeDecl is not StructDeclarationSyntax)
            {
                return false;
            }

            if (typeSymbol.IsRefLikeType || typeSymbol.IsGenericType || typeSymbol.ContainingType is not null)
            {
                return false;
            }

            return typeDecl.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
                && typeDecl.Modifiers.Any(SyntaxKind.PartialKeyword);
        }

        private static bool IsExplicitlyUnsupportedType(ITypeSymbol caseType, out string reason)
        {
            if (caseType.TypeKind == TypeKind.Dynamic)
            {
                reason = "dynamic is not supported";
                return true;
            }

            if (caseType.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
            {
                reason = "pointer types are not supported";
                return true;
            }

            if (caseType.TypeKind == TypeKind.TypeParameter)
            {
                reason = "generic type parameters are not supported";
                return true;
            }

            if (caseType.IsRefLikeType)
            {
                reason = "ref structs are not supported";
                return true;
            }

            if (caseType is INamedTypeSymbol { IsUnboundGenericType: true })
            {
                reason = "unbound generic types are not supported";
                return true;
            }

            if (caseType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            {
                reason = "Nullable<T> is not supported (empty state is already represented by default(T))";
                return true;
            }

            reason = string.Empty;
            return false;
        }

        private static string GetFallbackUnsupportedReason(ITypeSymbol caseType)
        {
            if (caseType.IsValueType && !caseType.IsUnmanagedType)
            {
                return "managed structs containing reference fields are not supported";
            }

            return "case type is not supported";
        }

        private static DiagnosticInfo CreateDiagnostic(
            DiagnosticDescriptor descriptor,
            LocationInfo location,
            params string[] args) =>
            new DiagnosticInfo(descriptor, location, new EquatableArray<string>(ImmutableArray.Create(args)));

        private static string AllocateTagName(HashSet<string> usedTags, string baseTag, byte tag)
        {
            string tagName = baseTag;
            if (!usedTags.Add(tagName))
            {
                tagName = $"{baseTag}_{tag}";
                usedTags.Add(tagName);
            }

            return tagName;
        }

        private static bool TryClassifyWellKnownStructCase(
            ITypeSymbol caseType,
            out int byteSize,
            out string typeName,
            out string baseTag)
        {
            if (caseType is INamedTypeSymbol { Arity: 0, IsValueType: true, IsUnmanagedType: true, IsRefLikeType: false } named)
            {
                string metadataName = GetFullMetadataName(named);
                if (WellKnownStructByteSizes.TryGetValue(metadataName, out byteSize))
                {
                    if (named.SpecialType == SpecialType.System_Decimal)
                    {
                        typeName = "decimal";
                        baseTag = "TagDecimal";
                    }
                    else
                    {
                        typeName = named.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                        baseTag = "Tag" + SanitizeIdentifier(named.Name);
                    }

                    return true;
                }
            }

            byteSize = 0;
            typeName = string.Empty;
            baseTag = string.Empty;
            return false;
        }

        private static bool TryClassifyCustomUnmanagedStructCase(
            ITypeSymbol caseType,
            out string typeName,
            out string baseTag)
        {
            if (caseType.IsValueType && caseType.IsUnmanagedType && !caseType.IsRefLikeType)
            {
                if (caseType.SpecialType == SpecialType.System_IntPtr)
                {
                    typeName = "nint";
                    baseTag = "TagNInt";
                    return true;
                }

                if (caseType.SpecialType == SpecialType.System_UIntPtr)
                {
                    typeName = "nuint";
                    baseTag = "TagNUInt";
                    return true;
                }

                typeName = caseType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                baseTag = "Tag" + BuildTagIdentifier(caseType);
                return true;
            }

            typeName = string.Empty;
            baseTag = string.Empty;
            return false;
        }

        private static string GetFullMetadataName(INamedTypeSymbol symbol)
        {
            var stack = new Stack<string>();
            INamedTypeSymbol? current = symbol;
            while (current is not null)
            {
                stack.Push(current.MetadataName);
                current = current.ContainingType;
            }

            var sb = new StringBuilder();
            if (symbol.ContainingNamespace is { IsGlobalNamespace: false } ns)
            {
                sb.Append(ns.ToDisplayString());
                sb.Append('.');
            }

            bool first = true;
            while (stack.Count > 0)
            {
                if (!first)
                {
                    sb.Append('+');
                }

                sb.Append(stack.Pop());
                first = false;
            }

            return sb.ToString();
        }

        private static bool TryClassifyReferenceCase(
            ITypeSymbol caseType,
            out string typeName,
            out string baseTag,
            out bool isString,
            out bool canHaveImplicitOperator)
        {
            if (caseType.TypeKind is not (TypeKind.Class or TypeKind.Interface or TypeKind.Array or TypeKind.Delegate))
            {
                typeName = string.Empty;
                baseTag = string.Empty;
                isString = false;
                canHaveImplicitOperator = false;
                return false;
            }

            if (caseType is INamedTypeSymbol { IsUnboundGenericType: true })
            {
                typeName = string.Empty;
                baseTag = string.Empty;
                isString = false;
                canHaveImplicitOperator = false;
                return false;
            }

            isString = caseType.SpecialType == SpecialType.System_String;
            typeName = isString
                ? "string"
                : caseType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            baseTag = isString ? "TagString" : "Tag" + BuildTagIdentifier(caseType);
            canHaveImplicitOperator = !(caseType.TypeKind == TypeKind.Interface || caseType.SpecialType == SpecialType.System_Object);
            return true;
        }

        private static string BuildTagIdentifier(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol arrayType)
            {
                string elem = BuildTagIdentifier(arrayType.ElementType);
                return arrayType.Rank > 1 ? $"{elem}Array{arrayType.Rank}D" : $"{elem}Array";
            }

            string raw = type.SpecialType switch
            {
                SpecialType.System_Boolean => "Bool",
                SpecialType.System_Byte => "Byte",
                SpecialType.System_SByte => "SByte",
                SpecialType.System_Char => "Char",
                SpecialType.System_Int16 => "Short",
                SpecialType.System_UInt16 => "UShort",
                SpecialType.System_Int32 => "Int",
                SpecialType.System_UInt32 => "UInt",
                SpecialType.System_Int64 => "Long",
                SpecialType.System_UInt64 => "ULong",
                SpecialType.System_Single => "Float",
                SpecialType.System_Double => "Double",
                SpecialType.System_String => "String",
                SpecialType.System_Object => "Object",
                _ => type.Name,
            };

            return SanitizeIdentifier(raw);
        }

        private static string SanitizeIdentifier(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "Case";
            }

            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char ch = name[i];
                if (char.IsLetterOrDigit(ch) || ch == '_')
                {
                    sb.Append(ch);
                }
            }

            if (sb.Length == 0 || char.IsDigit(sb[0]))
            {
                sb.Insert(0, '_');
            }

            return sb.ToString();
        }

        private static bool TryClassifyValueCase(
            ITypeSymbol caseType,
            INamedTypeSymbol? halfType,
            out CaseKind kind,
            out CaseKind underlyingKind,
            out int byteSize,
            out string typeName,
            out string baseTag)
        {
            if (TryGetPrimitiveInfo(caseType.SpecialType, out kind, out byteSize, out typeName, out baseTag))
            {
                underlyingKind = kind;
                return true;
            }

            if (halfType is not null && SymbolEqualityComparer.Default.Equals(caseType, halfType))
            {
                kind = CaseKind.Half;
                underlyingKind = CaseKind.Half;
                byteSize = 2;
                typeName = "global::System.Half";
                baseTag = "TagHalf";
                return true;
            }

            if (caseType.TypeKind == TypeKind.Enum &&
                caseType is INamedTypeSymbol enumSymbol &&
                enumSymbol.EnumUnderlyingType is not null &&
                TryGetEnumUnderlyingInfo(enumSymbol.EnumUnderlyingType.SpecialType, out underlyingKind, out byteSize))
            {
                kind = CaseKind.Enum;
                typeName = enumSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                baseTag = "Tag" + SanitizeIdentifier(enumSymbol.Name);
                return true;
            }

            kind = default;
            underlyingKind = default;
            byteSize = 0;
            typeName = string.Empty;
            baseTag = string.Empty;
            return false;
        }

        private static bool TryGetPrimitiveInfo(
            SpecialType specialType,
            out CaseKind kind,
            out int byteSize,
            out string typeName,
            out string baseTag)
        {
            switch (specialType)
            {
                case SpecialType.System_Boolean:
                    kind = CaseKind.Bool;
                    byteSize = 1;
                    typeName = "bool";
                    baseTag = "TagBool";
                    return true;
                case SpecialType.System_Byte:
                    kind = CaseKind.Byte;
                    byteSize = 1;
                    typeName = "byte";
                    baseTag = "TagByte";
                    return true;
                case SpecialType.System_SByte:
                    kind = CaseKind.SByte;
                    byteSize = 1;
                    typeName = "sbyte";
                    baseTag = "TagSByte";
                    return true;
                case SpecialType.System_Char:
                    kind = CaseKind.Char;
                    byteSize = 2;
                    typeName = "char";
                    baseTag = "TagChar";
                    return true;
                case SpecialType.System_Int16:
                    kind = CaseKind.Int16;
                    byteSize = 2;
                    typeName = "short";
                    baseTag = "TagShort";
                    return true;
                case SpecialType.System_UInt16:
                    kind = CaseKind.UInt16;
                    byteSize = 2;
                    typeName = "ushort";
                    baseTag = "TagUShort";
                    return true;
                case SpecialType.System_Int32:
                    kind = CaseKind.Int32;
                    byteSize = 4;
                    typeName = "int";
                    baseTag = "TagInt";
                    return true;
                case SpecialType.System_UInt32:
                    kind = CaseKind.UInt32;
                    byteSize = 4;
                    typeName = "uint";
                    baseTag = "TagUInt";
                    return true;
                case SpecialType.System_Int64:
                    kind = CaseKind.Int64;
                    byteSize = 8;
                    typeName = "long";
                    baseTag = "TagLong";
                    return true;
                case SpecialType.System_UInt64:
                    kind = CaseKind.UInt64;
                    byteSize = 8;
                    typeName = "ulong";
                    baseTag = "TagULong";
                    return true;
                case SpecialType.System_Single:
                    kind = CaseKind.Single;
                    byteSize = 4;
                    typeName = "float";
                    baseTag = "TagFloat";
                    return true;
                case SpecialType.System_Double:
                    kind = CaseKind.Double;
                    byteSize = 8;
                    typeName = "double";
                    baseTag = "TagDouble";
                    return true;
                default:
                    kind = default;
                    byteSize = 0;
                    typeName = string.Empty;
                    baseTag = string.Empty;
                    return false;
            }
        }

        private static bool TryGetEnumUnderlyingInfo(
            SpecialType specialType,
            out CaseKind underlyingKind,
            out int byteSize)
        {
            switch (specialType)
            {
                case SpecialType.System_Byte:
                    underlyingKind = CaseKind.Byte;
                    byteSize = 1;
                    return true;
                case SpecialType.System_SByte:
                    underlyingKind = CaseKind.SByte;
                    byteSize = 1;
                    return true;
                case SpecialType.System_Int16:
                    underlyingKind = CaseKind.Int16;
                    byteSize = 2;
                    return true;
                case SpecialType.System_UInt16:
                    underlyingKind = CaseKind.UInt16;
                    byteSize = 2;
                    return true;
                case SpecialType.System_Int32:
                    underlyingKind = CaseKind.Int32;
                    byteSize = 4;
                    return true;
                case SpecialType.System_UInt32:
                    underlyingKind = CaseKind.UInt32;
                    byteSize = 4;
                    return true;
                case SpecialType.System_Int64:
                    underlyingKind = CaseKind.Int64;
                    byteSize = 8;
                    return true;
                case SpecialType.System_UInt64:
                    underlyingKind = CaseKind.UInt64;
                    byteSize = 8;
                    return true;
                default:
                    underlyingKind = default;
                    byteSize = 0;
                    return false;
            }
        }

        private static bool HasUnsafeBitCastMethod(Compilation compilation)
        {
            INamedTypeSymbol? unsafeType = compilation.GetTypeByMetadataName(UnsafeMetadataName);
            if (unsafeType is null)
            {
                return false;
            }

            foreach (ISymbol member in unsafeType.GetMembers("BitCast"))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.TypeParameters.Length == 2)
                {
                    return true;
                }
            }

            return false;
        }

        private static StructBitCastMode DetermineStructBitCastMode(Compilation compilation, bool hasUnsafeBitCast)
        {
            bool hasUnsafeAs = HasUnsafeAsAndUnalignedMethods(compilation);
            if (hasUnsafeBitCast && hasUnsafeAs)
            {
                return StructBitCastMode.UnsafeBitCast;
            }

            if (hasUnsafeAs)
            {
                return StructBitCastMode.UnsafeAs;
            }

            INamedTypeSymbol? memoryMarshal = compilation.GetTypeByMetadataName(MemoryMarshalMetadataName);
            if (memoryMarshal is not null &&
                HasPublicStaticMethod(memoryMarshal, "Read") &&
                TryGetMemoryMarshalWriteRefKind(memoryMarshal, out RefKind writeRefKind))
            {
                return writeRefKind == RefKind.Ref
                    ? StructBitCastMode.MemoryMarshalRef
                    : StructBitCastMode.MemoryMarshalIn;
            }

            return StructBitCastMode.UnsafePointer;
        }

        private static bool HasUnsafeAsAndUnalignedMethods(Compilation compilation)
        {
            INamedTypeSymbol? unsafeType = compilation.GetTypeByMetadataName(UnsafeMetadataName);
            if (unsafeType is null)
            {
                return false;
            }

            bool hasAs = false;
            foreach (ISymbol member in unsafeType.GetMembers("As"))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.TypeParameters.Length == 2 &&
                    method.Parameters.Length == 1 &&
                    method.Parameters[0].RefKind == RefKind.Ref)
                {
                    hasAs = true;
                    break;
                }
            }

            if (!hasAs)
            {
                return false;
            }

            bool hasReadUnaligned = false;
            foreach (ISymbol member in unsafeType.GetMembers("ReadUnaligned"))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.TypeParameters.Length == 1 &&
                    method.Parameters.Length == 1 &&
                    method.Parameters[0].RefKind is RefKind.Ref or RefKind.In or RefKind.RefReadOnlyParameter)
                {
                    hasReadUnaligned = true;
                    break;
                }
            }

            if (!hasReadUnaligned)
            {
                return false;
            }

            foreach (ISymbol member in unsafeType.GetMembers("WriteUnaligned"))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.TypeParameters.Length == 1 &&
                    method.Parameters.Length == 2 &&
                    method.Parameters[0].RefKind == RefKind.Ref)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetMemoryMarshalWriteRefKind(INamedTypeSymbol memoryMarshal, out RefKind refKind)
        {
            foreach (ISymbol member in memoryMarshal.GetMembers("Write"))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public &&
                    method.TypeParameters.Length == 1 &&
                    method.Parameters.Length == 2)
                {
                    refKind = method.Parameters[1].RefKind;
                    return refKind is RefKind.Ref or RefKind.In;
                }
            }

            refKind = RefKind.None;
            return false;
        }

        private static FloatBitCastMode DetermineFloatBitCastMode(
            Compilation compilation,
            bool hasUnsafeBitCast,
            string toIntMethodName,
            string fromIntMethodName)
        {
            if (hasUnsafeBitCast)
            {
                return FloatBitCastMode.UnsafeBitCast;
            }

            INamedTypeSymbol? bitConverter = compilation.GetTypeByMetadataName(BitConverterMetadataName);
            if (bitConverter is not null &&
                HasPublicStaticMethod(bitConverter, toIntMethodName) &&
                HasPublicStaticMethod(bitConverter, fromIntMethodName))
            {
                return FloatBitCastMode.BitConverter;
            }

            return FloatBitCastMode.UnsafePointer;
        }

        private static bool HasPublicStaticMethod(INamedTypeSymbol type, string methodName)
        {
            foreach (ISymbol member in type.GetMembers(methodName))
            {
                if (member is IMethodSymbol method &&
                    method.IsStatic &&
                    method.DeclaredAccessibility == Accessibility.Public)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasHashCodeCombineMethod(Compilation compilation)
        {
            INamedTypeSymbol? hashCodeType = compilation.GetTypeByMetadataName(HashCodeMetadataName);
            return hashCodeType is not null && HasPublicStaticMethod(hashCodeType, "Combine");
        }

        private static string GetAccessibilityKeyword(Accessibility accessibility) => accessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "internal",
        };
    }
}
