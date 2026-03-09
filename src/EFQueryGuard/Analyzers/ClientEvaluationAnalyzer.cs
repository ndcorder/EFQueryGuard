using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace EFQueryGuard.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClientEvaluationAnalyzer : DiagnosticAnalyzer
{
    private static readonly HashSet<string> QueryFilterMethods = new()
    {
        "Where", "Select", "OrderBy", "OrderByDescending",
        "ThenBy", "ThenByDescending", "GroupBy"
    };

    // Methods on common types that EF Core can translate to SQL
    private static readonly HashSet<string> TranslatableMethodNames = new()
    {
        // String methods
        "Contains", "StartsWith", "EndsWith", "ToLower", "ToUpper",
        "Trim", "TrimStart", "TrimEnd", "Substring", "Replace",
        "IndexOf", "Concat", "IsNullOrEmpty", "IsNullOrWhiteSpace",
        // Math methods
        "Abs", "Ceiling", "Floor", "Round", "Pow", "Sqrt",
        "Max", "Min", "Log", "Log10",
        // Enumerable/LINQ methods inside expressions
        "Any", "All", "Count", "Sum", "Average", "Min", "Max",
        "Contains", "Select", "Where",
        // DateTime methods
        "AddDays", "AddHours", "AddMinutes", "AddSeconds",
        // Conversion
        "ToString", "Parse", "TryParse",
        // EF functions
        "Like", "FreeText"
    };

    // Namespaces whose methods are generally SQL-translatable
    private static readonly HashSet<string> TranslatableNamespaces = new()
    {
        "System", "System.Linq", "System.Math",
        "System.String", "Microsoft.EntityFrameworkCore"
    };

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(DiagnosticDescriptors.ClientEvaluation);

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

        // Only check Where/Select/OrderBy etc. on IQueryable chains
        if (!QueryFilterMethods.Contains(methodName))
            return;

        // Check if the chain starts from a DbSet
        if (!EfCoreHelpers.StartsFromDbSet(invocation, context.SemanticModel, out _, out _))
            return;

        // Check the lambda argument for non-translatable method calls
        if (invocation.ArgumentList.Arguments.Count == 0)
            return;

        var lambdaArg = invocation.ArgumentList.Arguments[0].Expression;
        ExpressionSyntax lambdaBody;

        if (lambdaArg is SimpleLambdaExpressionSyntax simpleLambda)
            lambdaBody = simpleLambda.Body as ExpressionSyntax;
        else if (lambdaArg is ParenthesizedLambdaExpressionSyntax parenLambda)
            lambdaBody = parenLambda.Body as ExpressionSyntax;
        else
            return;

        if (lambdaBody == null)
            return;

        // Find method calls inside the lambda body
        var innerInvocations = lambdaBody.DescendantNodesAndSelf()
            .OfType<InvocationExpressionSyntax>();

        foreach (var innerCall in innerInvocations)
        {
            if (!IsTranslatableCall(innerCall, context.SemanticModel))
            {
                var callName = GetMethodCallName(innerCall);
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.ClientEvaluation,
                    innerCall.GetLocation(),
                    callName));
            }
        }
    }

    private static bool IsTranslatableCall(InvocationExpressionSyntax invocation, SemanticModel model)
    {
        var symbolInfo = model.GetSymbolInfo(invocation);
        var symbol = symbolInfo.Symbol as IMethodSymbol;

        if (symbol == null)
            return true; // Can't resolve — give benefit of the doubt

        // Check if it's a known translatable method name
        if (TranslatableMethodNames.Contains(symbol.Name))
            return true;

        // Check if it's from a known translatable namespace
        var containingNamespace = symbol.ContainingType?.ContainingNamespace?.ToDisplayString();
        if (containingNamespace != null && TranslatableNamespaces.Any(ns => containingNamespace.StartsWith(ns)))
            return true;

        // Check if it's a LINQ extension method
        if (symbol.IsExtensionMethod)
        {
            var reducedFrom = symbol.ReducedFrom ?? symbol;
            var extNamespace = reducedFrom.ContainingType?.ContainingNamespace?.ToDisplayString();
            if (extNamespace != null && TranslatableNamespaces.Any(ns => extNamespace.StartsWith(ns)))
                return true;
        }

        // Property getters are fine (they map to columns)
        if (symbol.MethodKind == MethodKind.PropertyGet)
            return true;

        // Operators are translatable
        if (symbol.MethodKind == MethodKind.BuiltinOperator || symbol.MethodKind == MethodKind.UserDefinedOperator)
            return true;

        // Constructor calls (new DateTime(...), etc.) — generally translatable
        if (symbol.MethodKind == MethodKind.Constructor)
            return true;

        return false;
    }

    private static string GetMethodCallName(InvocationExpressionSyntax invocation)
    {
        if (invocation.Expression is MemberAccessExpressionSyntax ma)
            return ma.Name.Identifier.ValueText;
        if (invocation.Expression is IdentifierNameSyntax id)
            return id.Identifier.ValueText;
        return invocation.Expression.ToString();
    }
}
