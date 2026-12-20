using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using ValueUnions.Generator.Emission;
using ValueUnions.Generator.Extraction;
using ValueUnions.Generator.Model;

namespace ValueUnions.Generator
{
    [Generator(LanguageNames.CSharp)]
    public sealed class ValueUnionGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterPostInitializationOutput(static ctx =>
            {
                ctx.AddSource(AttributeTemplate.HintName, SourceText.From(AttributeTemplate.Source, Encoding.UTF8));
            });

            // One provider per attribute arity: [ValueUnion(typeof(...))] and, on C# 11+, [ValueUnion<T1, ...>].
            // All forms feed the same extractor and emitter.
            IncrementalValuesProvider<ExtractionResult> classic = ForUnionAttribute(context, AttributeTemplate.MetadataName);
            IncrementalValuesProvider<ExtractionResult> generic2 = ForUnionAttribute(context, AttributeTemplate.GenericMetadataName2);
            IncrementalValuesProvider<ExtractionResult> generic3 = ForUnionAttribute(context, AttributeTemplate.GenericMetadataName3);
            IncrementalValuesProvider<ExtractionResult> generic4 = ForUnionAttribute(context, AttributeTemplate.GenericMetadataName4);

            IncrementalValuesProvider<ExtractionResult> results = classic.Collect()
                .Combine(generic2.Collect())
                .Combine(generic3.Collect())
                .Combine(generic4.Collect())
                .SelectMany(static (all, _) => all.Left.Left.Left
                    .AddRange(all.Left.Left.Right)
                    .AddRange(all.Left.Right)
                    .AddRange(all.Right))
                .WithTrackingName("ExtractUnionModel");

            context.RegisterSourceOutput(
                results,
                static (spc, result) =>
                {
                    foreach (DiagnosticInfo diagnostic in result.Diagnostics)
                    {
                        spc.ReportDiagnostic(diagnostic.ToDiagnostic());
                    }

                    if (result.Model is not null)
                    {
                        UnionSourceEmitter.Emit(spc, result.Model);
                    }
                });
        }

        private static IncrementalValuesProvider<ExtractionResult> ForUnionAttribute(
            IncrementalGeneratorInitializationContext context,
            string metadataName) =>
            context.SyntaxProvider.ForAttributeWithMetadataName(
                metadataName,
                predicate: static (node, _) => node is TypeDeclarationSyntax,
                transform: static (ctx, _) => UnionModelExtractor.Extract(ctx));
    }
}
