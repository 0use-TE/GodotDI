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
public sealed class InjectGenerator : IIncrementalGenerator
{
    private const string InjectAttributeMetadataName = "Ouse.Godot.DependencyInjection.InjectAttribute";
    private const string InjectableInterfaceMetadataName = "global::Ouse.Godot.DependencyInjection.ISourceGeneratedInjectable";
    private const string DiInjectableInterfaceMetadataName = "global::Ouse.Godot.DependencyInjection.IDiInjectable";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                InjectAttributeMetadataName,
                static (node, _) => node is PropertyDeclarationSyntax,
                static (ctx, _) => GetInjectedProperty(ctx))
            .Where(static p => p is not null)
            .Select(static (p, _) => p!);

        var grouped = properties.Collect().Select(static (items, _) => GroupByType(items));

        context.RegisterSourceOutput(grouped, static (spc, types) =>
        {
            foreach (var type in types)
                Execute(spc, type);
        });
    }

    private static InjectedPropertyInfo? GetInjectedProperty(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not IPropertySymbol property)
            return null;

        if (property.ContainingType is null)
            return null;

        return new InjectedPropertyInfo(
            property.ContainingType,
            property.Name,
            property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            property.SetMethod is not null,
            IsPartialType(property.ContainingType),
            HasInstanceMethod(property.ContainingType, "OnInjected", parameterCount: 0));
    }

    private static bool HasInstanceMethod(INamedTypeSymbol type, string name, int parameterCount)
    {
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol method
                && !method.IsStatic
                && method.Parameters.Length == parameterCount
                && method.MethodKind == MethodKind.Ordinary)
            {
                return true;
            }
        }

        return false;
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

    private static ImmutableArray<InjectedTypeInfo> GroupByType(ImmutableArray<InjectedPropertyInfo> properties)
    {
        return properties
            .GroupBy(static p => p.ContainingType, SymbolEqualityComparer.Default)
            .Select(static g =>
            {
                var type = (INamedTypeSymbol)g.Key!;
                var first = g.First();
                return new InjectedTypeInfo(
                    type,
                    type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    type.ContainingNamespace.IsGlobalNamespace
                        ? null
                        : type.ContainingNamespace.ToDisplayString(),
                    type.Name,
                    type.IsGenericType,
                    first.IsPartialType,
                    first.HasOnInjected,
                    DistinctProperties(g).ToImmutableArray());
            })
            .ToImmutableArray();
    }

    private static IEnumerable<InjectedPropertyInfo> DistinctProperties(IEnumerable<InjectedPropertyInfo> properties)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in properties)
        {
            if (seen.Add(property.PropertyName))
                yield return property;
        }
    }

    private static void Execute(SourceProductionContext context, InjectedTypeInfo type)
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
        var hintName = $"{SanitizeFileName(type.FullyQualifiedName)}.Inject.g.cs";
        context.AddSource(hintName, SourceText.From(source, Encoding.UTF8));
    }

    private static string GenerateSource(InjectedTypeInfo type)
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

        var typeKeyword = type.TypeSymbol.TypeKind == TypeKind.Struct ? "struct" : "class";

        sb.Append("partial ").Append(typeKeyword).Append(' ').Append(type.TypeName)
            .Append(" : ").Append(InjectableInterfaceMetadataName)
            .Append(", ").Append(DiInjectableInterfaceMetadataName)
            .AppendLine();
        sb.AppendLine("{");
        sb.AppendLine("    public void InjectServices()");
        sb.AppendLine("    {");

        foreach (var property in type.Properties)
        {
            sb.Append("        this.").Append(property.PropertyName)
                .Append(" = global::Ouse.Godot.DependencyInjection.NodeServiceExtensions.GetRequiredService<")
                .Append(property.PropertyTypeDisplay)
                .AppendLine(">(this);");
        }

        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine($"    void {DiInjectableInterfaceMetadataName}.OnReady()");
        sb.AppendLine("    {");
        sb.AppendLine("        InjectServices();");
        if (type.HasOnInjected)
            sb.AppendLine("        OnInjected();");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string SanitizeFileName(string name)
        => name.Replace("global::", "").Replace('.', '_').Replace('<', '_').Replace('>', '_').Replace(',', '_');

    private sealed record InjectedPropertyInfo(
        INamedTypeSymbol ContainingType,
        string PropertyName,
        string PropertyTypeDisplay,
        bool HasSetter,
        bool IsPartialType,
        bool HasOnInjected);

    private sealed record InjectedTypeInfo(
        INamedTypeSymbol TypeSymbol,
        string FullyQualifiedName,
        string? Namespace,
        string TypeName,
        bool IsGeneric,
        bool IsPartial,
        bool HasOnInjected,
        ImmutableArray<InjectedPropertyInfo> Properties);

    private static class Diagnostics
    {
        public static readonly DiagnosticDescriptor MustBePartial = new(
            id: "OGD001",
            title: "Type with [Inject] properties must be partial",
            messageFormat: "Type '{0}' has [Inject] properties and must be declared partial for source generation",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor MustHaveSetter = new(
            id: "OGD002",
            title: "Injected property must have a setter",
            messageFormat: "Property '{0}.{1}' is marked [Inject] but has no setter",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public static readonly DiagnosticDescriptor GenericNotSupported = new(
            id: "OGD003",
            title: "Generic types are not supported for [Inject] generation",
            messageFormat: "Type '{0}' is generic; [Inject] source generation does not support open/closed generic types",
            category: "Ouse.Godot.DependencyInjection",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);
    }
}
