using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace ValueUnions.Generator.Model
{
    internal readonly struct LocationInfo : IEquatable<LocationInfo>
    {
        public LocationInfo(string filePath, TextSpan textSpan, LinePositionSpan lineSpan)
        {
            FilePath = filePath;
            TextSpan = textSpan;
            LineSpan = lineSpan;
        }

        public string FilePath { get; }
        public TextSpan TextSpan { get; }
        public LinePositionSpan LineSpan { get; }

        public static LocationInfo FromLocation(Location location)
        {
            FileLinePositionSpan mapped = location.GetLineSpan();
            return new LocationInfo(
                mapped.Path ?? string.Empty,
                location.SourceSpan,
                mapped.Span);
        }

        public Location ToLocation() =>
            string.IsNullOrEmpty(FilePath)
                ? Location.None
                : Location.Create(FilePath, TextSpan, LineSpan);

        public bool Equals(LocationInfo other) =>
            StringComparer.Ordinal.Equals(FilePath, other.FilePath)
            && TextSpan.Equals(other.TextSpan)
            && LineSpan.Equals(other.LineSpan);

        public override bool Equals(object? obj) => obj is LocationInfo other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(FilePath);
                hash = (hash * 31) + TextSpan.GetHashCode();
                hash = (hash * 31) + LineSpan.GetHashCode();
                return hash;
            }
        }
    }

    internal sealed class DiagnosticInfo : IEquatable<DiagnosticInfo>
    {
        public DiagnosticInfo(
            DiagnosticDescriptor descriptor,
            LocationInfo location,
            EquatableArray<string> messageArgs)
        {
            Descriptor = descriptor;
            Location = location;
            MessageArgs = messageArgs;
        }

        public DiagnosticDescriptor Descriptor { get; }
        public LocationInfo Location { get; }
        public EquatableArray<string> MessageArgs { get; }

        public Diagnostic ToDiagnostic()
        {
            object?[] args = new object?[MessageArgs.Count];
            for (int i = 0; i < MessageArgs.Count; i++)
            {
                args[i] = MessageArgs[i];
            }

            return Diagnostic.Create(Descriptor, Location.ToLocation(), args);
        }

        public bool Equals(DiagnosticInfo? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return ReferenceEquals(Descriptor, other.Descriptor)
                && Location.Equals(other.Location)
                && MessageArgs.Equals(other.MessageArgs);
        }

        public override bool Equals(object? obj) => Equals(obj as DiagnosticInfo);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + Descriptor.GetHashCode();
                hash = (hash * 31) + Location.GetHashCode();
                hash = (hash * 31) + MessageArgs.GetHashCode();
                return hash;
            }
        }
    }

    internal sealed class ExtractionResult : IEquatable<ExtractionResult>
    {
        public ExtractionResult(UnionModel? model, EquatableArray<DiagnosticInfo> diagnostics)
        {
            Model = model;
            Diagnostics = diagnostics;
        }

        public UnionModel? Model { get; }
        public EquatableArray<DiagnosticInfo> Diagnostics { get; }

        public bool Equals(ExtractionResult? other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return Equals(Model, other.Model) && Diagnostics.Equals(other.Diagnostics);
        }

        public override bool Equals(object? obj) => Equals(obj as ExtractionResult);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + (Model?.GetHashCode() ?? 0);
                hash = (hash * 31) + Diagnostics.GetHashCode();
                return hash;
            }
        }
    }
}
