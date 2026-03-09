using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SyncOverAsyncAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.SyncOverAsync);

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

        // Only check synchronous materializing methods
        if (!EfCoreHelpers.IsSyncMaterializingMethod(methodName))
            return;

        // Check if we're in an async method
        if (!EfCoreHelpers.IsInAsyncMethod(invocation))
            return;

        // Check if the receiver is a DbSet or IQueryable from a DbSet chain
        var receiverExpr = memberAccess.Expression;
        var receiverType = context.SemanticModel.GetTypeInfo(receiverExpr).Type;

        if (receiverType == null)
            return;

        // Accept DbSet or IQueryable types
        if (!EfCoreHelpers.IsDbSetType(receiverType) && !EfCoreHelpers.IsQueryableType(receiverType))
            return;

        // Additionally verify the chain starts from a DbSet to avoid false positives on in-memory collections
        if (!EfCoreHelpers.StartsFromDbSet(invocation, context.SemanticModel, out _, out _))
        {
            // Also check if the direct receiver is a DbSet
            if (!EfCoreHelpers.TryGetDbSetEntityType(receiverExpr, context.SemanticModel, out _))
                return;
        }

        var asyncEquivalent = EfCoreHelpers.GetAsyncEquivalent(methodName);

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.SyncOverAsync,
            invocation.GetLocation(),
            methodName,
            asyncEquivalent));
    }
}
