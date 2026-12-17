using System.Text;
using ValueUnions.Generator.Model;

namespace ValueUnions.Generator.Emission
{
    internal static class ClassicMemberEmitter
    {
        public static void Emit(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            EmitImplicitOperators(sb, model, bodyIndent);
            EmitIsProperties(sb, model, bodyIndent);
            EmitTryGetNamedMethods(sb, model, bodyIndent);
            EmitMatchGeneric(sb, model, bodyIndent);
            EmitMatchVoid(sb, model, bodyIndent);
        }

        private static void EmitImplicitOperators(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            foreach (CaseModel c in model.Cases)
            {
                if (!c.CanHaveImplicitOperator)
                {
                    continue;
                }

                sb.AppendLine();
                sb.Append(bodyIndent).AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
                sb.Append(bodyIndent).Append("public static implicit operator ").Append(model.Name)
                    .Append('(').Append(c.TypeName).Append(" value) => new ").Append(model.Name).AppendLine("(value);");
            }
        }

        private static void EmitIsProperties(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            foreach (CaseModel c in model.Cases)
            {
                sb.AppendLine();
                sb.Append(bodyIndent).Append("public bool Is").AppendLine(c.CaseName);
                sb.Append(bodyIndent).AppendLine("{");
                sb.Append(bodyIndent).AppendLine("    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");
                sb.Append(bodyIndent).Append("    get => _tag == ").Append(c.TagName).AppendLine(";");
                sb.Append(bodyIndent).AppendLine("}");
            }
        }

        private static void EmitTryGetNamedMethods(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            foreach (CaseModel c in model.Cases)
            {
                sb.AppendLine();
                sb.Append(bodyIndent).AppendLine("[global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]");

                if (c.IsReference)
                {
                    string notNullAttr = model.HasNotNullWhenAttribute
                        ? "[global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] "
                        : string.Empty;
                    sb.Append(bodyIndent).Append("public bool TryGet").Append(c.CaseName)
                        .Append('(').Append(notNullAttr).Append("out ").Append(c.TypeName).AppendLine("? value) => TryGetValue(out value);");
                }
                else
                {
                    sb.Append(bodyIndent).Append("public bool TryGet").Append(c.CaseName)
                        .Append("(out ").Append(c.TypeName).AppendLine(" value) => TryGetValue(out value);");
                }
            }
        }

        private static void EmitMatchGeneric(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            sb.AppendLine();
            sb.Append(bodyIndent).AppendLine("public TResult Match<TResult>(");
            foreach (CaseModel c in model.Cases)
            {
                sb.Append(bodyIndent).Append("    global::System.Func<").Append(c.TypeName).Append(", TResult> on").Append(c.CaseName).AppendLine(",");
            }
            sb.Append(bodyIndent).AppendLine("    global::System.Func<TResult>? onEmpty = null)");
            sb.Append(bodyIndent).AppendLine("{");
            sb.Append(bodyIndent).AppendLine("    switch (_tag)");
            sb.Append(bodyIndent).AppendLine("    {");

            foreach (CaseModel c in model.Cases)
            {
                string valueExpr = c.IsReference
                    ? $"({c.TypeName})_ref!"
                    : PayloadBitExpressions.GetReadExpression(c, string.Empty, model);
                sb.Append(bodyIndent).Append("        case ").Append(c.TagName).AppendLine(":");
                sb.Append(bodyIndent).Append("            return on").Append(c.CaseName).Append('(').Append(valueExpr).AppendLine(");");
            }

            sb.Append(bodyIndent).AppendLine("        default:");
            sb.Append(bodyIndent).AppendLine("            if (onEmpty is not null)");
            sb.Append(bodyIndent).AppendLine("            {");
            sb.Append(bodyIndent).AppendLine("                return onEmpty();");
            sb.Append(bodyIndent).AppendLine("            }");
            sb.AppendLine();
            sb.Append(bodyIndent).AppendLine("            throw new global::System.InvalidOperationException(\"Union has no value.\");");
            sb.Append(bodyIndent).AppendLine("    }");
            sb.Append(bodyIndent).AppendLine("}");
        }

        private static void EmitMatchVoid(StringBuilder sb, UnionModel model, string bodyIndent)
        {
            sb.AppendLine();
            sb.Append(bodyIndent).AppendLine("public void Match(");
            foreach (CaseModel c in model.Cases)
            {
                sb.Append(bodyIndent).Append("    global::System.Action<").Append(c.TypeName).Append("> on").Append(c.CaseName).AppendLine(",");
            }
            sb.Append(bodyIndent).AppendLine("    global::System.Action? onEmpty = null)");
            sb.Append(bodyIndent).AppendLine("{");
            sb.Append(bodyIndent).AppendLine("    switch (_tag)");
            sb.Append(bodyIndent).AppendLine("    {");

            foreach (CaseModel c in model.Cases)
            {
                string valueExpr = c.IsReference
                    ? $"({c.TypeName})_ref!"
                    : PayloadBitExpressions.GetReadExpression(c, string.Empty, model);
                sb.Append(bodyIndent).Append("        case ").Append(c.TagName).AppendLine(":");
                sb.Append(bodyIndent).Append("            on").Append(c.CaseName).Append('(').Append(valueExpr).AppendLine(");");
                sb.Append(bodyIndent).AppendLine("            return;");
            }

            sb.Append(bodyIndent).AppendLine("        default:");
            sb.Append(bodyIndent).AppendLine("            if (onEmpty is not null)");
            sb.Append(bodyIndent).AppendLine("            {");
            sb.Append(bodyIndent).AppendLine("                onEmpty();");
            sb.Append(bodyIndent).AppendLine("                return;");
            sb.Append(bodyIndent).AppendLine("            }");
            sb.AppendLine();
            sb.Append(bodyIndent).AppendLine("            throw new global::System.InvalidOperationException(\"Union has no value.\");");
            sb.Append(bodyIndent).AppendLine("    }");
            sb.Append(bodyIndent).AppendLine("}");
        }
    }
}
