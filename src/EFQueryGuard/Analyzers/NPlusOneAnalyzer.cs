using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class NPlusOneAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.NPlusOne);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeForEach, SyntaxKind.ForEachStatement);
    }

    private static void AnalyzeForEach(SyntaxNodeAnalysisContext context)
    {
        var forEach = (ForEachStatementSyntax)context.Node;
        var collectionExpr = forEach.Expression;

        // Walk the expression to see if it originates from a DbSet
        if (!EfCoreHelpers.StartsFromDbSet(collectionExpr, context.SemanticModel,
                out var entityType, out var chainMethods))
            return;

        // Get the set of already-included properties
        var includedProperties = EfCoreHelpers.GetIncludedProperties(collectionExpr);

        // Get the iteration variable symbol
        var iterationSymbol = context.SemanticModel.GetDeclaredSymbol(forEach);
        if (iterationSymbol == null) return;

        // Look for member access on the iteration variable inside the loop body
        var memberAccesses = forEach.Statement.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>();

        foreach (var memberAccess in memberAccesses)
        {
            // Check if this access is on the iteration variable
            if (memberAccess.Expression is not IdentifierNameSyntax identifier)
                continue;

            var accessedSymbol = context.SemanticModel.GetSymbolInfo(identifier).Symbol;
            if (!SymbolEqualityComparer.Default.Equals(accessedSymbol, iterationSymbol))
                continue;

            // Check if the accessed member is a navigation property
            var memberSymbol = context.SemanticModel.GetSymbolInfo(memberAccess).Symbol;
            if (memberSymbol is not IPropertySymbol property)
                continue;

            if (!EfCoreHelpers.IsCollectionNavigationProperty(property))
                continue;

            // Check if this property was included
            if (includedProperties.Contains(property.Name))
                continue;

            var entityName = entityType.Name;
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.NPlusOne,
                memberAccess.GetLocation(),
                $"{entityName}.{property.Name}"));
        }
    }
}
