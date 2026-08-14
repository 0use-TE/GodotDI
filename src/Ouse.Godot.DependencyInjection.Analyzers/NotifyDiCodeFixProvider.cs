using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;

namespace Ouse.Godot.DependencyInjection.Analyzers;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(NotifyDiCodeFixProvider))]
[Shared]
public sealed class NotifyDiCodeFixProvider : CodeFixProvider
{
    private const string Title = "Add _Notification => NotifyDi(what)";

    public override ImmutableArray<string> FixableDiagnosticIds
        => ImmutableArray.Create(NotifyDiAnalyzer.DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
            return;

        var diagnostic = context.Diagnostics[0];
        var classDecl = root.FindToken(diagnostic.Location.SourceSpan.Start).Parent?
            .AncestorsAndSelf()
            .OfType<ClassDeclarationSyntax>()
            .FirstOrDefault();

        if (classDecl is null)
            return;

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                ct => AddNotifyDiAsync(context.Document, classDecl, ct),
                equivalenceKey: Title),
            diagnostic);
    }

    private static async Task<Document> AddNotifyDiAsync(
        Document document,
        ClassDeclarationSyntax classDecl,
        CancellationToken cancellationToken)
    {
        var editor = await DocumentEditor.CreateAsync(document, cancellationToken).ConfigureAwait(false);

        EnsureUsing(editor, "Ouse.Godot.DependencyInjection");

        var method = SyntaxFactory.ParseMemberDeclaration(
            "public override void _Notification(int what) => this.NotifyDi(what);")!;

        var newClass = classDecl.AddMembers(method.WithAdditionalAnnotations(Formatter.Annotation));

        if (!classDecl.Modifiers.Any(SyntaxKind.PartialKeyword))
            newClass = newClass.AddModifiers(SyntaxFactory.Token(SyntaxKind.PartialKeyword));

        editor.ReplaceNode(classDecl, newClass);
        return editor.GetChangedDocument();
    }

    private static void EnsureUsing(DocumentEditor editor, string namespaceName)
    {
        if (editor.OriginalRoot is not CompilationUnitSyntax unit)
            return;

        if (unit.Usings.Any(u => u.Name?.ToString() == namespaceName))
            return;

        var usingDir = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(namespaceName))
            .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed);

        editor.ReplaceNode(unit, unit.AddUsings(usingDir));
    }
}
