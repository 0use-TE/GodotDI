using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Ouse.Godot.DependencyInjection.Generators;

[Generator(LanguageNames.CSharp)]
public sealed class AutoNodeGenerator : IIncrementalGenerator
{
    private const string AutoNodeAttributeMetadataName = "Ouse.Godot.DependencyInjection.AutoNodeAttribute";
    private const string DiAutoNodeInterface = "global::Ouse.Godot.DependencyInjection.IDiAutoNode";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AutoNodeAttributeMetadataName,
                static (node, _) => node is PropertyDeclarationSyntax,
                static (ctx, _) => GetBoundProperty(ctx))
            .Where(static p => p is not null)
            .Select(static (p, _) => p!);

        var grouped = properties.Collect().Select(static (items, _) => GroupByType(items));

        context.RegisterSourceOutput(grouped, static (spc, types) =>
        {
            foreach (var type in types)
                Execute(spc, type);
        });
    }

    private static BoundPropertyInfo? GetBoundProperty(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not IPropertySymbol property || property.ContainingType is null)
            return null;

        string? path = null;
        foreach (var attr in context.Attributes)
        {
            if (attr.ConstructorArguments.Length == 1
                && attr.ConstructorArguments[0].Value is string s
                && !string.IsNullOrWhiteSpace(s))
            {
                path = s;
            }
        }

        path ??= property.Name;

        return new BoundPropertyInfo(
            property.ContainingType,
            property.Name,
            property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            path,
            property.SetMethod is not null,
            IsPartialType(property.ContainingType));
    }

    private static bool IsPartialType(INamedTypeSymbol type)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is TypeDeclarationSyntax syntax
                && syntax.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return true;
            }
        }

        return false;
    }

    private static ImmutableArray<BoundTypeInfo> GroupByType(ImmutableArray<BoundPropertyInfo> properties)
    {
        return properties
            .GroupBy(static p => p.ContainingType, SymbolEqualityComparer.Default)
            .Select(static g =>
            {
                var type = (INamedTypeSymbol)g.Key!;
                return new BoundTypeInfo(
                    type,
                    type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    type.ContainingNamespace.IsGlobalNamespace
                        ? null
                        : type.ContainingNamespace.ToDisplayString(),
                    type.Name,
                    type.IsGenericType,
                    g.First().IsPartialType,
                    DistinctProperties(g).ToImmutableArray());
            })
            .ToImmutableArray();
    }

    private static IEnumerable<BoundPropertyInfo> DistinctProperties(IEnumerable<BoundPropertyInfo> properties)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in properties)
        {
            if (seen.Add(property.PropertyName))
                yield return property;
        }
    }

    private static void Execute(SourceProductionContext context, BoundTypeInfo type)
    {
        if (type.IsGeneric)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.GenericNotSupported,
                type.TypeSymbol.Locations.FirstOrDefault(),
                type.TypeName));
            return;
        }

        if (!type.IsPartial)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Diagnostics.MustBePartial,
                type.TypeSymbol.Locations.FirstOrDefault(),
                type.TypeName));
            return;
        }

        foreach (var property in type.Properties)
        {
            if (!property.HasSetter)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.MustHaveSetter,
                    type.TypeSymbol.Locations.FirstOrDefault(),
                    type.TypeName,
                    property.PropertyName));
            }
        }

        if (type.Properties.Any(static p => !p.HasSetter))
            return;

        var source = GenerateSource(type);
        var hintName = $"{SanitizeFileName(type.FullyQualifiedName)}.AutoNode.g.cs";
        context.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
    }

    private static string GenerateSource(BoundTypeInfo type)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (type.Namespace is not null)
        {
            sb.Append("namespace ").Append(type.Namespace).AppendLine(";");
            sb.AppendLine();
        }

        sb.Append("partial class ").Append(type.TypeName)
            .Append(" : ").Append(DiAutoNodeInterface)
            .AppendLine();
        sb.AppendLine("{");
        sb.AppendLine($"    void {DiAutoNodeInterface}.ConnectNodes()");
        sb.AppendLine("    {");

        foreach (var property in type.Properties)
        {
            sb.Append("        this.").Append(property.PropertyName)
                .Append(" = global::Ouse.Godot.DependencyInjection.AutoNodeRuntime.GetRequiredNode<")
                .Append(property.PropertyTypeDisplay)
                .Append(">(this, \"")
                .Append(EscapeString(property.Path))
                .AppendLine("\");");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EscapeString(string value)
        => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string SanitizeFileName(string name)
        => name.Replace("global::", "").Replace('.', '_').Replace('<', '_').Replace('>', '_').Replace(',', '_');

    private sealed record BoundPropertyInfo(
        INamedTypeSymbol ContainingType,
        string PropertyName,
        string PropertyTypeDisplay,
        string Path,
        bool HasSetter,
        bool IsPartialType);

    private sealed record BoundTypeInfo(
        INamedTypeSymbol TypeSymbol,
        string FullyQualifiedName,
        string? Namespace,
        string TypeName,
        bool IsGeneric,
        bool IsPartial,
        ImmutableArray<BoundPropertyInfo> Properties);

    private static class Diagnostics
    {
        public static readonly DiagnosticDescriptor MustBePartial = new(
            id: "OGD030",
            title: "Type with [AutoNode] properties must be partial",
            messageFormat: "Type '{0}' has [AutoNode] properties and must be declared partial for source generation",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor MustHaveSetter = new(
            id: "OGD031",
            title: "AutoNode property must have a setter",
            messageFormat: "Property '{0}.{1}' is marked [AutoNode] but has no setter",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor GenericNotSupported = new(
            id: "OGD032",
            title: "Generic types are not supported for [AutoNode]",
            messageFormat: "Type '{0}' is generic; [AutoNode] source generation does not support generics",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);
    }
}
