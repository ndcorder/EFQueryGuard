using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CartesianExplosionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.CartesianExplosion);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return;

        var methodName = memberAccess.Name.Identifier.ValueText;

        // Only trigger on materializing methods (report once when query executes)
        if (!EfCoreHelpers.IsMaterializingMethod(methodName))
            return;

        // Check if the chain starts from a DbSet
        if (!EfCoreHelpers.StartsFromDbSet(invocation, context.SemanticModel,
                out _, out var chainMethods))
            return;

        // Check if chain has AsSplitQuery
        if (chainMethods.Contains("AsSplitQuery"))
            return;

        // Count Include() calls in the chain
        int includeCount = EfCoreHelpers.CountIncludes(invocation);
        if (includeCount < 2)
            return;

        var (root, _) = EfCoreHelpers.WalkMethodChain(invocation);
        var dbSetName = EfCoreHelpers.GetDbSetPropertyName(root);

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.CartesianExplosion,
            invocation.GetLocation(),
            dbSetName));
    }
}
