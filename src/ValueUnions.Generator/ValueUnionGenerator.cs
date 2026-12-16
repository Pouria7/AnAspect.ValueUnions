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

            IncrementalValuesProvider<ExtractionResult> results = context.SyntaxProvider
                .ForAttributeWithMetadataName(
                    AttributeTemplate.MetadataName,
                    predicate: static (node, _) => node is TypeDeclarationSyntax,
                    transform: static (ctx, _) => UnionModelExtractor.Extract(ctx))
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
    }
}
