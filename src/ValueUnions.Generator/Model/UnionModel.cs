using System;

namespace ValueUnions.Generator.Model
{
    internal enum PayloadKind
    {
        None = 0,
        UInt32 = 1,
        UInt64 = 2,
    }

    internal enum FloatBitCastMode
    {
        UnsafeBitCast = 0,
        BitConverter = 1,
        UnsafePointer = 2,
    }

    internal enum CaseKind
    {
        Bool = 0,
        Byte = 1,
        SByte = 2,
        Char = 3,
        Int16 = 4,
        UInt16 = 5,
        Int32 = 6,
        UInt32 = 7,
        Int64 = 8,
        UInt64 = 9,
        Single = 10,
        Double = 11,
        Half = 12,
        Enum = 13,
        Reference = 14,
    }

    internal sealed class UnionModel : IEquatable<UnionModel>
    {
        public UnionModel(
            string? @namespace,
            string accessibility,
            string name,
            string hintName,
            bool isUnionMode,
            PayloadKind payloadKind,
            FloatBitCastMode singleBitCastMode,
            FloatBitCastMode doubleBitCastMode,
            bool hasNotNullWhenAttribute,
            bool hasHashCodeCombine,
            EquatableArray<CaseModel> cases)
        {
            Namespace = @namespace;
            Accessibility = accessibility;
            Name = name;
            HintName = hintName;
            IsUnionMode = isUnionMode;
            PayloadKind = payloadKind;
            SingleBitCastMode = singleBitCastMode;
            DoubleBitCastMode = doubleBitCastMode;
            HasNotNullWhenAttribute = hasNotNullWhenAttribute;
            HasHashCodeCombine = hasHashCodeCombine;
            Cases = cases;
        }

        public string? Namespace { get; }
        public string Accessibility { get; }
        public string Name { get; }
        public string HintName { get; }
        public bool IsUnionMode { get; }
        public PayloadKind PayloadKind { get; }
        public FloatBitCastMode SingleBitCastMode { get; }
        public FloatBitCastMode DoubleBitCastMode { get; }
        public bool HasNotNullWhenAttribute { get; }
        public bool HasHashCodeCombine { get; }
        public EquatableArray<CaseModel> Cases { get; }

        public bool HasFloatingPointCase
        {
            get
            {
                foreach (CaseModel c in Cases)
                {
                    if (c.IsFloatingPoint)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool HasReferenceCase
        {
            get
            {
                foreach (CaseModel c in Cases)
                {
                    if (c.IsReference)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool NeedsSingleUnsafePointerHelper
        {
            get
            {
                if (SingleBitCastMode != FloatBitCastMode.UnsafePointer)
                {
                    return false;
                }

                foreach (CaseModel c in Cases)
                {
                    if (c.Kind == CaseKind.Single)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool NeedsDoubleUnsafePointerHelper
        {
            get
            {
                if (DoubleBitCastMode != FloatBitCastMode.UnsafePointer)
                {
                    return false;
                }

                foreach (CaseModel c in Cases)
                {
                    if (c.Kind == CaseKind.Double)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool Equals(UnionModel? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return StringComparer.Ordinal.Equals(Namespace, other.Namespace)
                && StringComparer.Ordinal.Equals(Accessibility, other.Accessibility)
                && StringComparer.Ordinal.Equals(Name, other.Name)
                && StringComparer.Ordinal.Equals(HintName, other.HintName)
                && IsUnionMode == other.IsUnionMode
                && PayloadKind == other.PayloadKind
                && SingleBitCastMode == other.SingleBitCastMode
                && DoubleBitCastMode == other.DoubleBitCastMode
                && HasNotNullWhenAttribute == other.HasNotNullWhenAttribute
                && HasHashCodeCombine == other.HasHashCodeCombine
                && Cases.Equals(other.Cases);
        }

        public override bool Equals(object? obj) => Equals(obj as UnionModel);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + (Namespace is null ? 0 : StringComparer.Ordinal.GetHashCode(Namespace));
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(Accessibility);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(Name);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(HintName);
                hash = (hash * 31) + (IsUnionMode ? 1 : 0);
                hash = (hash * 31) + (int)PayloadKind;
                hash = (hash * 31) + (int)SingleBitCastMode;
                hash = (hash * 31) + (int)DoubleBitCastMode;
                hash = (hash * 31) + (HasNotNullWhenAttribute ? 1 : 0);
                hash = (hash * 31) + (HasHashCodeCombine ? 1 : 0);
                hash = (hash * 31) + Cases.GetHashCode();
                return hash;
            }
        }
    }

    internal sealed class CaseModel : IEquatable<CaseModel>
    {
        public CaseModel(
            string typeName,
            string tagName,
            string caseName,
            byte tagValue,
            CaseKind kind,
            CaseKind underlyingKind,
            int byteSize,
            bool isString = false,
            bool canHaveImplicitOperator = true)
        {
            TypeName = typeName;
            TagName = tagName;
            CaseName = caseName;
            TagValue = tagValue;
            Kind = kind;
            UnderlyingKind = underlyingKind;
            ByteSize = byteSize;
            IsString = isString;
            CanHaveImplicitOperator = canHaveImplicitOperator;
        }

        public string TypeName { get; }
        public string TagName { get; }
        public string CaseName { get; }
        public byte TagValue { get; }
        public CaseKind Kind { get; }
        public CaseKind UnderlyingKind { get; }
        public int ByteSize { get; }
        public bool IsString { get; }
        public bool CanHaveImplicitOperator { get; }

        public bool IsReference => Kind == CaseKind.Reference;
        public bool IsFloatingPoint => Kind is CaseKind.Single or CaseKind.Double or CaseKind.Half;

        public bool Equals(CaseModel? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return StringComparer.Ordinal.Equals(TypeName, other.TypeName)
                && StringComparer.Ordinal.Equals(TagName, other.TagName)
                && StringComparer.Ordinal.Equals(CaseName, other.CaseName)
                && TagValue == other.TagValue
                && Kind == other.Kind
                && UnderlyingKind == other.UnderlyingKind
                && ByteSize == other.ByteSize
                && IsString == other.IsString
                && CanHaveImplicitOperator == other.CanHaveImplicitOperator;
        }

        public override bool Equals(object? obj) => Equals(obj as CaseModel);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(TypeName);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(TagName);
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(CaseName);
                hash = (hash * 31) + TagValue;
                hash = (hash * 31) + (int)Kind;
                hash = (hash * 31) + (int)UnderlyingKind;
                hash = (hash * 31) + ByteSize;
                hash = (hash * 31) + (IsString ? 1 : 0);
                hash = (hash * 31) + (CanHaveImplicitOperator ? 1 : 0);
                return hash;
            }
        }
    }
}
