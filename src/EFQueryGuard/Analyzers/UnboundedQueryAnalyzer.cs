using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnboundedQueryAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.UnboundedQuery);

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

        // Only check bulk materializing methods (ToList, ToArray, etc.)
        if (!EfCoreHelpers.IsBulkMaterializingMethod(methodName))
            return;

        // Check if the chain starts from a DbSet
        if (!EfCoreHelpers.StartsFromDbSet(invocation, context.SemanticModel,
                out _, out var chainMethods))
            return;

        // Check if chain has any bounding method
        if (chainMethods.Any(m => EfCoreHelpers.IsBoundingMethod(m)))
            return;

        var (root, _) = EfCoreHelpers.WalkMethodChain(invocation);
        var dbSetName = EfCoreHelpers.GetDbSetPropertyName(root);

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.UnboundedQuery,
            invocation.GetLocation(),
            dbSetName));
    }
}
