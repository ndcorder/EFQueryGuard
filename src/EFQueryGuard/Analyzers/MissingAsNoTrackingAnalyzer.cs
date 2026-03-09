using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MissingAsNoTrackingAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.MissingAsNoTracking);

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

        // Only check materializing methods
        if (!EfCoreHelpers.IsMaterializingMethod(methodName))
            return;

        // Check if the chain starts from a DbSet
        if (!EfCoreHelpers.StartsFromDbSet(invocation, context.SemanticModel,
                out _, out var chainMethods))
            return;

        // Check if chain already has AsNoTracking
        if (chainMethods.Contains("AsNoTracking")
            || chainMethods.Contains("AsNoTrackingWithIdentityResolution"))
            return;

        // Check if the containing method has SaveChanges (indicates write context)
        if (EfCoreHelpers.ContainingScopeHasSaveChanges(invocation))
            return;

        var (root, _) = EfCoreHelpers.WalkMethodChain(invocation);
        var dbSetName = EfCoreHelpers.GetDbSetPropertyName(root);

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.MissingAsNoTracking,
            invocation.GetLocation(),
            dbSetName));
    }
}
