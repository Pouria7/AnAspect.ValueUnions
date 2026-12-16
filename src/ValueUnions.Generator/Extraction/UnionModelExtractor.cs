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
        private const string NotNullWhenAttributeMetadataName = "System.Diagnostics.CodeAnalysis.NotNullWhenAttribute";
        private const string BitConverterMetadataName = "System.BitConverter";
        private const string HashCodeMetadataName = "System.HashCode";
        private const int MaxCaseCount = 254;
        private const int MinRecommendedCaseCount = 2;
        private const int MaxRecommendedCaseCount = 8;

        public static ExtractionResult Extract(GeneratorAttributeSyntaxContext context)
        {
            var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

            if (context.TargetSymbol is not INamedTypeSymbol typeSymbol ||
                context.TargetNode is not TypeDeclarationSyntax typeDecl)
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            LocationInfo targetLocation = LocationInfo.FromLocation(typeDecl.Identifier.GetLocation());

            if (!IsValidTargetStruct(typeSymbol, typeDecl))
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

            if (attribute.ConstructorArguments.Length != 1)
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            TypedConstant casesArg = attribute.ConstructorArguments[0];
            if (casesArg.Kind != TypedConstantKind.Array || casesArg.Values.IsDefault)
            {
                return new ExtractionResult(null, EquatableArray<DiagnosticInfo>.Empty);
            }

            if (casesArg.Values.Length > MaxCaseCount)
            {
                diagnostics.Add(CreateDiagnostic(
                    DiagnosticDescriptors.UnsupportedCaseType,
                    attributeLocation,
                    $"{casesArg.Values.Length} cases",
                    typeSymbol.Name,
                    $"maximum of {MaxCaseCount} case types exceeded"));
                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            Compilation compilation = context.SemanticModel.Compilation;
            INamedTypeSymbol? halfType = compilation.GetTypeByMetadataName("System.Half");

            bool isUnionMode = compilation.GetTypeByMetadataName(UnionAttributeMetadataName) is not null;
            bool hasUnsafeBitCast = HasUnsafeBitCastMethod(compilation);
            FloatBitCastMode singleBitCastMode = DetermineFloatBitCastMode(compilation, hasUnsafeBitCast, "SingleToInt32Bits", "Int32BitsToSingle");
            FloatBitCastMode doubleBitCastMode = DetermineFloatBitCastMode(compilation, hasUnsafeBitCast, "DoubleToInt64Bits", "Int64BitsToDouble");
            bool allowUnsafe = compilation.Options is CSharpCompilationOptions { AllowUnsafe: true };
            bool hasNotNullWhenAttribute = compilation.GetTypeByMetadataName(NotNullWhenAttributeMetadataName) is not null;
            bool hasHashCodeCombine = HasHashCodeCombineMethod(compilation);

            ImmutableArray<CaseModel>.Builder caseBuilder = ImmutableArray.CreateBuilder<CaseModel>(casesArg.Values.Length);
            var seenTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
            var usedTags = new HashSet<string>(StringComparer.Ordinal) { "TagEmpty" };
            int maxByteSize = 0;
            byte tag = 1;
            bool hasError = false;

            foreach (TypedConstant element in casesArg.Values)
            {
                if (element.Value is not ITypeSymbol caseType)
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

                if (TryClassifyValueCase(normalizedType, halfType, out CaseKind kind, out CaseKind underlyingKind, out int byteSize, out string typeName, out string baseTag))
                {
                    if ((kind == CaseKind.Single && singleBitCastMode == FloatBitCastMode.UnsafePointer && !allowUnsafe) ||
                        (kind == CaseKind.Double && doubleBitCastMode == FloatBitCastMode.UnsafePointer && !allowUnsafe))
                    {
                        diagnostics.Add(CreateDiagnostic(
                            DiagnosticDescriptors.UnsupportedCaseType,
                            attributeLocation,
                            typeName,
                            typeSymbol.Name,
                            "bit reinterpretation on this target framework requires AllowUnsafeBlocks=true"));
                        hasError = true;
                        continue;
                    }

                    if (byteSize > maxByteSize)
                    {
                        maxByteSize = byteSize;
                    }

                    string tagName = AllocateTagName(usedTags, baseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(typeName, tagName, caseName, tag++, kind, underlyingKind, byteSize));
                }
                else if (TryClassifyReferenceCase(normalizedType, out string refTypeName, out string refBaseTag, out bool isString, out bool canHaveImplicitOperator))
                {
                    string tagName = AllocateTagName(usedTags, refBaseTag, tag);
                    string caseName = tagName.Substring(3);
                    caseBuilder.Add(new CaseModel(refTypeName, tagName, caseName, tag++, CaseKind.Reference, CaseKind.Reference, 0, isString, canHaveImplicitOperator));
                }
                else
                {
                    diagnostics.Add(CreateDiagnostic(
                        DiagnosticDescriptors.UnsupportedCaseType,
                        attributeLocation,
                        normalizedType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                        typeSymbol.Name,
                        GetUnsupportedReason(normalizedType)));
                    hasError = true;
                }
            }

            if (hasError)
            {
                return new ExtractionResult(null, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
            }

            ImmutableArray<CaseModel> cases = caseBuilder.ToImmutable();
            PayloadKind payloadKind = maxByteSize == 0
                ? PayloadKind.None
                : (maxByteSize > 4 ? PayloadKind.UInt64 : PayloadKind.UInt32);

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
                payloadKind,
                singleBitCastMode,
                doubleBitCastMode,
                hasNotNullWhenAttribute,
                hasHashCodeCombine,
                new EquatableArray<CaseModel>(cases));

            return new ExtractionResult(model, new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
        }

        private static bool IsValidTargetStruct(INamedTypeSymbol typeSymbol, TypeDeclarationSyntax typeDecl)
        {
            if (typeDecl is not StructDeclarationSyntax structSyntax)
            {
                return false;
            }

            if (typeSymbol.IsRefLikeType || typeSymbol.IsGenericType || typeSymbol.ContainingType is not null)
            {
                return false;
            }

            return structSyntax.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
                && structSyntax.Modifiers.Any(SyntaxKind.PartialKeyword);
        }

        private static string GetUnsupportedReason(ITypeSymbol caseType)
        {
            if (caseType.TypeKind == TypeKind.Dynamic)
            {
                return "dynamic is not supported";
            }

            if (caseType.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
            {
                return "pointer types are not supported";
            }

            if (caseType.TypeKind == TypeKind.TypeParameter)
            {
                return "generic type parameters are not supported";
            }

            if (caseType.IsRefLikeType)
            {
                return "ref structs are not supported";
            }

            if (caseType is INamedTypeSymbol { IsUnboundGenericType: true })
            {
                return "unbound generic types are not supported";
            }

            if (caseType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
            {
                return "Nullable<T> is not supported (empty state is already represented by default(T))";
            }

            if (caseType.SpecialType == SpecialType.System_Decimal)
            {
                return "16-byte decimal is not supported in v0.1";
            }

            if (caseType.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr)
            {
                return "native-sized integers (nint/nuint) are not supported in v0.1";
            }

            if (caseType.TypeKind == TypeKind.Struct)
            {
                return "custom structs are not supported in v0.1";
            }

            return "case type is not supported in v0.1";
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
