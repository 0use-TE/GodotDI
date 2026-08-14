using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Ouse.Godot.DependencyInjection.Analyzers;

/// <summary>
/// Ensures types that use DI attributes forward Godot notifications via <c>NotifyDi</c>
/// (same idea as Chickensoft.AutoInject.Analyzers).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NotifyDiAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "OGD020";

    private static readonly DiagnosticDescriptor Rule = new(
        id: DiagnosticId,
        title: "Missing NotifyDi notification forward",
        messageFormat: "Type '{0}' uses Ouse.Godot.DependencyInjection and must override _Notification to call this.NotifyDi(what)",
        category: "Ouse.Godot.DependencyInjection",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "ServiceHost, Inject, and AutoNode hooks run only when NotifyDi is called from _Notification.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
        => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private static void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol type || type.TypeKind != TypeKind.Class)
            return;

        if (!UsesDiAttributes(type))
            return;

        if (HasNotifyDiForward(type))
            return;

        var location = type.Locations.FirstOrDefault() ?? Location.None;
        context.ReportDiagnostic(Diagnostic.Create(Rule, location, type.Name));
    }

    private static bool UsesDiAttributes(INamedTypeSymbol type)
    {
        foreach (var attr in type.GetAttributes())
        {
            var name = attr.AttributeClass?.ToDisplayString();
            if (name is "Ouse.Godot.DependencyInjection.ServiceHostAttribute")
                return true;
        }

        foreach (var member in type.GetMembers())
        {
            if (member is not IPropertySymbol property)
                continue;

            foreach (var attr in property.GetAttributes())
            {
                var name = attr.AttributeClass?.ToDisplayString();
                if (name is "Ouse.Godot.DependencyInjection.InjectAttribute"
                    or "Ouse.Godot.DependencyInjection.AutoNodeAttribute")
                    return true;
            }
        }

        return false;
    }

    private static bool HasNotifyDiForward(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers("_Notification"))
            {
                if (member is not IMethodSymbol method || method.Parameters.Length != 1)
                    continue;

                foreach (var syntaxRef in method.DeclaringSyntaxReferences)
                {
                    if (syntaxRef.GetSyntax() is not MethodDeclarationSyntax methodSyntax)
                        continue;

                    if (MethodCallsNotifyDi(methodSyntax))
                        return true;
                }
            }
        }

        return false;
    }

    private static bool MethodCallsNotifyDi(MethodDeclarationSyntax method)
    {
        foreach (var invocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            switch (invocation.Expression)
            {
                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "NotifyDi" }:
                    return true;
                case IdentifierNameSyntax { Identifier.ValueText: "NotifyDi" }:
                    return true;
            }
        }

        if (method.ExpressionBody?.Expression is InvocationExpressionSyntax exprInvoke)
        {
            switch (exprInvoke.Expression)
            {
                case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "NotifyDi" }:
                    return true;
                case IdentifierNameSyntax { Identifier.ValueText: "NotifyDi" }:
                    return true;
            }
        }

        return false;
    }
}
