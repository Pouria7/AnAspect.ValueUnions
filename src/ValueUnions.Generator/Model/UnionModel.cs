using System;

namespace ValueUnions.Generator.Model
{
    internal enum PayloadKind
    {
        None = 0,
        UInt32 = 1,
        UInt64 = 2,
        UInt128 = 3,
        ExplicitStruct = 4,
    }

    internal enum FloatBitCastMode
    {
        UnsafeBitCast = 0,
        BitConverter = 1,
        UnsafePointer = 2,
    }

    internal enum StructBitCastMode
    {
        UnsafeBitCast = 0,
        UnsafeAs = 1,
        MemoryMarshalRef = 2,
        MemoryMarshalIn = 3,
        UnsafePointer = 4,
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
        WellKnownStruct = 15,
        CustomUnmanagedStruct = 16,
    }

    internal sealed record UnionModel(
        string? Namespace,
        string Accessibility,
        string Name,
        string HintName,
        bool IsUnionMode,
        bool IsRecord,
        PayloadKind PayloadKind,
        FloatBitCastMode SingleBitCastMode,
        FloatBitCastMode DoubleBitCastMode,
        StructBitCastMode StructBitCastMode,
        bool HasNotNullWhenAttribute,
        bool HasHashCodeCombine,
        bool SuppressPerformanceWarnings,
        EquatableArray<string> PerformanceWarningCases,
        EquatableArray<CaseModel> Cases)
    {
        public bool HasPerformanceWarning => !SuppressPerformanceWarnings && PerformanceWarningCases.Count > 0;

        public bool HasFloatingPointCase
        {
            get
            {
                foreach (CaseModel c in Cases)
                {
                    if (c.IsFloatingPoint) return true;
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
                    if (c.IsReference) return true;
                }

                return false;
            }
        }

        public bool HasAnyStructCase
        {
            get
            {
                foreach (CaseModel c in Cases)
                {
                    if (c.IsStructCase) return true;
                }

                return false;
            }
        }

        public bool HasValuePayload => PayloadKind != PayloadKind.None;

        public bool NeedsEqualitySwitch =>
            HasReferenceCase || HasFloatingPointCase || HasAnyStructCase || PayloadKind == PayloadKind.ExplicitStruct;

        public bool NeedsBits128Type
        {
            get
            {
                if (PayloadKind != PayloadKind.UInt128) return false;

                foreach (CaseModel c in Cases)
                {
                    if (c.Kind == CaseKind.WellKnownStruct && c.ByteSize > 8) return true;
                }

                return false;
            }
        }

        public bool NeedsBits128Helpers
        {
            get
            {
                if (PayloadKind != PayloadKind.UInt128) return false;

                foreach (CaseModel c in Cases)
                {
                    if (c.Kind == CaseKind.WellKnownStruct && c.ByteSize > 8 &&
                        (!c.IsExactBitCastSize || StructBitCastMode != StructBitCastMode.UnsafeBitCast))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool NeedsSmallStructHelpers32 => NeedsSmallStructHelpers(4);

        public bool NeedsSmallStructHelpers64 => NeedsSmallStructHelpers(8);

        private bool NeedsSmallStructHelpers(int byteSize)
        {
            if (PayloadKind is PayloadKind.None or PayloadKind.ExplicitStruct ||
                StructBitCastMode == StructBitCastMode.UnsafeBitCast)
            {
                return false;
            }

            foreach (CaseModel c in Cases)
            {
                if (c.Kind == CaseKind.WellKnownStruct && c.ByteSize == byteSize) return true;
            }

            return false;
        }

        public bool NeedsSingleUnsafePointerHelper =>
            PayloadKind != PayloadKind.ExplicitStruct &&
            SingleBitCastMode == FloatBitCastMode.UnsafePointer &&
            HasCaseKind(CaseKind.Single);

        public bool NeedsDoubleUnsafePointerHelper =>
            PayloadKind != PayloadKind.ExplicitStruct &&
            DoubleBitCastMode == FloatBitCastMode.UnsafePointer &&
            HasCaseKind(CaseKind.Double);

        private bool HasCaseKind(CaseKind kind)
        {
            foreach (CaseModel c in Cases)
            {
                if (c.Kind == kind) return true;
            }

            return false;
        }
    }

    internal sealed record  CaseModel(
        string TypeName,
        string DisplayName,
        string TagName,
        string CaseName,
        string PayloadFieldName,
        byte TagValue,
        CaseKind Kind,
        CaseKind UnderlyingKind,
        int ByteSize,
        bool IsString = false,
        bool CanHaveImplicitOperator = true)
    {
        public bool IsReference => Kind == CaseKind.Reference;
        public bool IsFloatingPoint => Kind is CaseKind.Single or CaseKind.Double or CaseKind.Half;
        public bool IsStructCase => Kind is CaseKind.WellKnownStruct or CaseKind.CustomUnmanagedStruct;
        public bool UsesEqualityComparer => IsFloatingPoint || IsStructCase;
        public bool IsExactBitCastSize => Kind == CaseKind.WellKnownStruct && ByteSize is 4 or 8 or 16;
    }
}
