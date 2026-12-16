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

            return c.Kind switch
            {
                CaseKind.Bool => model.PayloadKind == PayloadKind.UInt64 ? "value ? 1ul : 0ul" : "value ? 1u : 0u",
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

        public static string GetReadExpression(CaseModel c, string bitsExpr, UnionModel model)
        {
            if (c.Kind == CaseKind.Enum)
            {
                string underlyingRead = GetPrimitiveReadExpression(c.UnderlyingKind, bitsExpr, model);
                return $"({c.TypeName}){underlyingRead}";
            }

            return GetPrimitiveReadExpression(c.Kind, bitsExpr, model);
        }

        public static bool NeedsParenthesesForMemberAccess(string expr)
        {
            if (expr == "_bits" || expr == "other._bits")
            {
                return false;
            }

            if (expr.StartsWith("global::System.Runtime.CompilerServices.Unsafe.BitCast", StringComparison.Ordinal) ||
                expr.StartsWith("global::System.BitConverter.", StringComparison.Ordinal) ||
                expr.StartsWith("UInt32ToFloat(", StringComparison.Ordinal) ||
                expr.StartsWith("UInt64ToDouble(", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static string GetPrimitiveReadExpression(CaseKind kind, string bitsExpr, UnionModel model)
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
                    return model.PayloadKind == PayloadKind.UInt32 ? bitsExpr : $"(uint){bitsExpr}";
                case CaseKind.Int64:
                    return $"(long){bitsExpr}";
                case CaseKind.UInt64:
                    return bitsExpr;
                case CaseKind.Single:
                {
                    string uintExpr = model.PayloadKind == PayloadKind.UInt32 ? bitsExpr : $"(uint){bitsExpr}";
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
