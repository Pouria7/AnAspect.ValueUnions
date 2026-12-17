using System;
using ValueUnions.Generator.Model;

namespace ValueUnions.Generator.Emission
{
    internal static class PayloadBitExpressions
    {
        public static string GetWriteExpression(CaseModel c, UnionModel model)
        {
            if (c.Kind == CaseKind.Enum)
            {
                return c.UnderlyingKind switch
                {
                    CaseKind.Byte => "(byte)value",
                    CaseKind.SByte => "(byte)value",
                    CaseKind.Int16 => "(ushort)value",
                    CaseKind.UInt16 => "(ushort)value",
                    CaseKind.Int32 => "(uint)value",
                    CaseKind.UInt32 => "(uint)value",
                    CaseKind.Int64 => "(ulong)value",
                    CaseKind.UInt64 => "(ulong)value",
                    _ => "(uint)value",
                };
            }

            if (c.Kind == CaseKind.WellKnownStruct)
            {
                return GetWellKnownStructWriteExpression(c, model);
            }

            return c.Kind switch
            {
                CaseKind.Bool => model.PayloadKind is PayloadKind.UInt64 or PayloadKind.UInt128 ? "value ? 1ul : 0ul" : "value ? 1u : 0u",
                CaseKind.Byte => "value",
                CaseKind.SByte => "(byte)value",
                CaseKind.Char => "value",
                CaseKind.Int16 => "(ushort)value",
                CaseKind.UInt16 => "value",
                CaseKind.Int32 => "(uint)value",
                CaseKind.UInt32 => "value",
                CaseKind.Int64 => "(ulong)value",
                CaseKind.UInt64 => "value",
                CaseKind.Single => model.SingleBitCastMode switch
                {
                    FloatBitCastMode.UnsafeBitCast => "global::System.Runtime.CompilerServices.Unsafe.BitCast<float, uint>(value)",
                    FloatBitCastMode.BitConverter => "(uint)global::System.BitConverter.SingleToInt32Bits(value)",
                    _ => "FloatToUInt32(value)",
                },
                CaseKind.Double => model.DoubleBitCastMode switch
                {
                    FloatBitCastMode.UnsafeBitCast => "global::System.Runtime.CompilerServices.Unsafe.BitCast<double, ulong>(value)",
                    FloatBitCastMode.BitConverter => "(ulong)global::System.BitConverter.DoubleToInt64Bits(value)",
                    _ => "DoubleToUInt64(value)",
                },
                CaseKind.Half => "global::System.Runtime.CompilerServices.Unsafe.BitCast<global::System.Half, ushort>(value)",
                _ => "value",
            };
        }

        public static string GetReadExpression(CaseModel c, string targetPrefix, UnionModel model)
        {
            if (model.PayloadKind == PayloadKind.ExplicitStruct)
            {
                return $"{targetPrefix}_payload.{c.PayloadFieldName}";
            }

            if (model.PayloadKind == PayloadKind.UInt128)
            {
                return GetReadExpressionFor128(c, targetPrefix, model);
            }

            string bitsExpr = targetPrefix + "_bits";
            if (c.Kind == CaseKind.WellKnownStruct)
            {
                return GetWellKnownStructReadExpression(c, bitsExpr, model.PayloadKind == PayloadKind.UInt64, model);
            }

            if (c.Kind == CaseKind.Enum)
            {
                string underlyingRead = GetPrimitiveReadExpression(c.UnderlyingKind, bitsExpr, is64BitSlot: model.PayloadKind == PayloadKind.UInt64, model);
                return $"({c.TypeName}){underlyingRead}";
            }

            return GetPrimitiveReadExpression(c.Kind, bitsExpr, is64BitSlot: model.PayloadKind == PayloadKind.UInt64, model);
        }

        public static bool NeedsParenthesesForMemberAccess(string expr)
        {
            if (expr == "_bits" || expr == "other._bits" ||
                expr == "_bits0" || expr == "other._bits0" ||
                expr.StartsWith("_payload.", StringComparison.Ordinal) ||
                expr.StartsWith("other._payload.", StringComparison.Ordinal))
            {
                return false;
            }

            if (expr.StartsWith("global::System.Runtime.CompilerServices.Unsafe.BitCast", StringComparison.Ordinal) ||
                expr.StartsWith("global::System.BitConverter.", StringComparison.Ordinal) ||
                expr.StartsWith("UInt32ToFloat(", StringComparison.Ordinal) ||
                expr.StartsWith("UInt64ToDouble(", StringComparison.Ordinal) ||
                expr.StartsWith("FromUInt32<", StringComparison.Ordinal) ||
                expr.StartsWith("FromUInt64<", StringComparison.Ordinal) ||
                expr.StartsWith("FromBits128<", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static string GetWellKnownStructWriteExpression(CaseModel c, UnionModel model)
        {
            if (c.ByteSize <= 4)
            {
                return model.StructBitCastMode == StructBitCastMode.UnsafeBitCast
                    ? $"global::System.Runtime.CompilerServices.Unsafe.BitCast<{c.TypeName}, uint>(value)"
                    : $"ToUInt32(value)";
            }

            if (c.ByteSize <= 8)
            {
                return model.StructBitCastMode == StructBitCastMode.UnsafeBitCast
                    ? $"global::System.Runtime.CompilerServices.Unsafe.BitCast<{c.TypeName}, ulong>(value)"
                    : $"ToUInt64(value)";
            }

            if (c.IsExactBitCastSize && model.StructBitCastMode == StructBitCastMode.UnsafeBitCast)
            {
                return $"global::System.Runtime.CompilerServices.Unsafe.BitCast<{c.TypeName}, Bits128>(value)";
            }

            return "ToBits128(value)";
        }

        private static string GetReadExpressionFor128(CaseModel c, string targetPrefix, UnionModel model)
        {
            string bits0Expr = targetPrefix + "_bits0";
            string bits1Expr = targetPrefix + "_bits1";

            if (c.Kind == CaseKind.WellKnownStruct)
            {
                if (c.ByteSize <= 8)
                {
                    return GetWellKnownStructReadExpression(c, bits0Expr, is64BitSlot: true, model);
                }

                if (c.IsExactBitCastSize && model.StructBitCastMode == StructBitCastMode.UnsafeBitCast)
                {
                    return $"global::System.Runtime.CompilerServices.Unsafe.BitCast<Bits128, {c.TypeName}>(new Bits128({bits0Expr}, {bits1Expr}))";
                }

                return $"FromBits128<{c.TypeName}>({bits0Expr}, {bits1Expr})";
            }

            if (c.Kind == CaseKind.Enum)
            {
                string underlyingRead = GetPrimitiveReadExpression(c.UnderlyingKind, bits0Expr, is64BitSlot: true, model);
                return $"({c.TypeName}){underlyingRead}";
            }

            return GetPrimitiveReadExpression(c.Kind, bits0Expr, is64BitSlot: true, model);
        }

        private static string GetWellKnownStructReadExpression(
            CaseModel c,
            string bitsExpr,
            bool is64BitSlot,
            UnionModel model)
        {
            if (c.ByteSize <= 4)
            {
                string uintExpr = is64BitSlot ? $"(uint){bitsExpr}" : bitsExpr;
                return model.StructBitCastMode == StructBitCastMode.UnsafeBitCast
                    ? $"global::System.Runtime.CompilerServices.Unsafe.BitCast<uint, {c.TypeName}>({uintExpr})"
                    : $"FromUInt32<{c.TypeName}>({uintExpr})";
            }

            return model.StructBitCastMode == StructBitCastMode.UnsafeBitCast
                ? $"global::System.Runtime.CompilerServices.Unsafe.BitCast<ulong, {c.TypeName}>({bitsExpr})"
                : $"FromUInt64<{c.TypeName}>({bitsExpr})";
        }

        private static string GetPrimitiveReadExpression(
            CaseKind kind,
            string bitsExpr,
            bool is64BitSlot,
            UnionModel model)
        {
            switch (kind)
            {
                case CaseKind.Bool:
                    return $"{bitsExpr} != 0";
                case CaseKind.Byte:
                    return $"(byte){bitsExpr}";
                case CaseKind.SByte:
                    return $"(sbyte){bitsExpr}";
                case CaseKind.Char:
                    return $"(char){bitsExpr}";
                case CaseKind.Int16:
                    return $"(short){bitsExpr}";
                case CaseKind.UInt16:
                    return $"(ushort){bitsExpr}";
                case CaseKind.Int32:
                    return $"(int){bitsExpr}";
                case CaseKind.UInt32:
                    return !is64BitSlot ? bitsExpr : $"(uint){bitsExpr}";
                case CaseKind.Int64:
                    return $"(long){bitsExpr}";
                case CaseKind.UInt64:
                    return bitsExpr;
                case CaseKind.Single:
                {
                    string uintExpr = !is64BitSlot ? bitsExpr : $"(uint){bitsExpr}";
                    return model.SingleBitCastMode switch
                    {
                        FloatBitCastMode.UnsafeBitCast => $"global::System.Runtime.CompilerServices.Unsafe.BitCast<uint, float>({uintExpr})",
                        FloatBitCastMode.BitConverter => $"global::System.BitConverter.Int32BitsToSingle((int){uintExpr})",
                        _ => $"UInt32ToFloat({uintExpr})",
                    };
                }
                case CaseKind.Double:
                    return model.DoubleBitCastMode switch
                    {
                        FloatBitCastMode.UnsafeBitCast => $"global::System.Runtime.CompilerServices.Unsafe.BitCast<ulong, double>({bitsExpr})",
                        FloatBitCastMode.BitConverter => $"global::System.BitConverter.Int64BitsToDouble((long){bitsExpr})",
                        _ => $"UInt64ToDouble({bitsExpr})",
                    };
                case CaseKind.Half:
                    return $"global::System.Runtime.CompilerServices.Unsafe.BitCast<ushort, global::System.Half>((ushort){bitsExpr})";
                default:
                    return bitsExpr;
            }
        }
    }
}
