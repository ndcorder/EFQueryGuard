using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<ClientEvaluationAnalyzer>;

public class ClientEvaluationAnalyzerTests
{
    [Fact]
    public async Task CustomMethodInWhere_Reports()
    {
        var test = @"
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Product> Products { get; set; }
}

public class Test
{
    private bool IsValid(string name) => name.Length > 3;

    public void Method(TestContext ctx)
    {
        var products = ctx.Products.Where(p => {|#0:IsValid(p.Name)|}).ToList();
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.ClientEvaluation)
            .WithLocation(0)
            .WithArguments("IsValid");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task BuiltInStringMethodInWhere_NoDiagnostic()
    {
        var test = @"
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Product> Products { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        var products = ctx.Products.Where(p => p.Name.Contains(""test"")).ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task LinqMethodInWhere_NoDiagnostic()
    {
        var test = @"
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool Active { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Product> Products { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        var products = ctx.Products.Where(p => p.Active).ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task StaticCustomMethodInSelect_Reports()
    {
        var test = @"
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Product> Products { get; set; }
}

public class Test
{
    private static string FormatName(string name) => name.Trim();

    public void Method(TestContext ctx)
    {
        var names = ctx.Products.Select(p => {|#0:FormatName(p.Name)|}).ToList();
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.ClientEvaluation)
            .WithLocation(0)
            .WithArguments("FormatName");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }
}
