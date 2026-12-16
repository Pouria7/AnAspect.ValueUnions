using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ValueUnions.Generator.Model;

namespace ValueUnions.Generator.Extraction
{
    internal static class UnionModelExtractor
    {
        private const string UnionAttributeMetadataName = "System.Runtime.CompilerServices.UnionAttribute";
        private const string UnsafeMetadataName = "System.Runtime.CompilerServices.Unsafe";

        public static UnionModel? Extract(GeneratorAttributeSyntaxContext context)
        {
            if (context.TargetSymbol is not INamedTypeSymbol typeSymbol)
            {
                return null;
            }

            if (context.TargetNode is not StructDeclarationSyntax structSyntax)
            {
                return null;
            }

            if (!structSyntax.Modifiers.Any(SyntaxKind.ReadOnlyKeyword) ||
                !structSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return null;
            }

            if (typeSymbol.IsGenericType || typeSymbol.ContainingType is not null)
            {
                return null;
            }

            if (context.Attributes.Length == 0)
            {
                return null;
            }

            AttributeData attribute = context.Attributes[0];
            if (attribute.ConstructorArguments.Length != 1)
            {
                return null;
            }

            TypedConstant casesArg = attribute.ConstructorArguments[0];
            if (casesArg.Kind != TypedConstantKind.Array || casesArg.Values.IsDefault)
            {
                return null;
            }

            Compilation compilation = context.SemanticModel.Compilation;
            INamedTypeSymbol? halfType = compilation.GetTypeByMetadataName("System.Half");

            ImmutableArray<CaseModel>.Builder caseBuilder = ImmutableArray.CreateBuilder<CaseModel>(casesArg.Values.Length);
            var usedTags = new HashSet<string>(StringComparer.Ordinal) { "TagEmpty" };
            int maxByteSize = 0;
            byte tag = 1;

            foreach (TypedConstant element in casesArg.Values)
            {
                if (element.Value is not ITypeSymbol caseType)
                {
                    return null;
                }

                if (!TryClassifyValueCase(caseType, halfType, out CaseKind kind, out CaseKind underlyingKind, out int byteSize, out string typeName, out string baseTag))
                {
                    return null;
                }

                if (byteSize > maxByteSize)
                {
                    maxByteSize = byteSize;
                }

                string tagName = baseTag;
                if (!usedTags.Add(tagName))
                {
                    tagName = $"{baseTag}_{tag}";
                    usedTags.Add(tagName);
                }

                caseBuilder.Add(new CaseModel(typeName, tagName, tag++, kind, underlyingKind, byteSize));
            }

            PayloadKind payloadKind = maxByteSize > 4 ? PayloadKind.UInt64 : PayloadKind.UInt32;
            bool isUnionMode = compilation.GetTypeByMetadataName(UnionAttributeMetadataName) is not null;
            bool hasUnsafeBitCast = HasUnsafeBitCastMethod(compilation);

            string? ns = typeSymbol.ContainingNamespace is { IsGlobalNamespace: false } containingNs
                ? containingNs.ToDisplayString()
                : null;
            string accessibility = GetAccessibilityKeyword(typeSymbol.DeclaredAccessibility);
            string hintName = ns is not null ? $"{ns}.{typeSymbol.Name}" : typeSymbol.Name;

            return new UnionModel(
                ns,
                accessibility,
                typeSymbol.Name,
                hintName,
                isUnionMode,
                payloadKind,
                hasUnsafeBitCast,
                new EquatableArray<CaseModel>(caseBuilder.ToImmutable()));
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
                baseTag = "Tag" + enumSymbol.Name;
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
