using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using EFQueryGuard.Tests.Helpers;

namespace EFQueryGuard.Tests.Verifiers;

public static class CSharpAnalyzerVerifier<TAnalyzer>
    where TAnalyzer : DiagnosticAnalyzer, new()
{
    public static DiagnosticResult Diagnostic(DiagnosticDescriptor descriptor)
        => new DiagnosticResult(descriptor);

    public static async Task VerifyAnalyzerAsync(string source, params DiagnosticResult[] expected)
    {
        var test = new Test
        {
            TestCode = source,
        };
        test.TestState.Sources.Add(("EfCoreStubs.cs", EfCoreStubs.Source));
        test.ExpectedDiagnostics.AddRange(expected);
        await test.RunAsync(CancellationToken.None);
    }

    public static async Task VerifyNoDiagnosticAsync(string source)
    {
        var test = new Test
        {
            TestCode = source,
        };
        test.TestState.Sources.Add(("EfCoreStubs.cs", EfCoreStubs.Source));
        await test.RunAsync(CancellationToken.None);
    }

    public class Test : CSharpAnalyzerTest<TAnalyzer, CustomVerifier>
    {
        public Test()
        {
            TestBehaviors |= TestBehaviors.SkipGeneratedCodeCheck;
        }

        protected override CompilationOptions CreateCompilationOptions()
        {
            var options = base.CreateCompilationOptions();
            return options.WithSpecificDiagnosticOptions(
                options.SpecificDiagnosticOptions
                    .Add("CS8019", ReportDiagnostic.Suppress)
                    .Add("CS0162", ReportDiagnostic.Suppress)
                    .Add("CS8600", ReportDiagnostic.Suppress)
                    .Add("CS8602", ReportDiagnostic.Suppress)
                    .Add("CS8603", ReportDiagnostic.Suppress)
                    .Add("CS8604", ReportDiagnostic.Suppress)
                    .Add("CS8618", ReportDiagnostic.Suppress)
                    .Add("CS8625", ReportDiagnostic.Suppress));
        }
    }
}
