using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<SyncOverAsyncAnalyzer>;

public class SyncOverAsyncAnalyzerTests
{
    [Fact]
    public async Task ToListInAsyncMethod_Reports()
    {
        var test = @"
using System.Linq;
using System.Threading.Tasks;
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
    public async Task Method(TestContext ctx)
    {
        var products = {|#0:ctx.Products.ToList()|};
        await Task.CompletedTask;
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.SyncOverAsync)
            .WithLocation(0)
            .WithArguments("ToList", "ToListAsync");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task ToListAsyncInAsyncMethod_NoDiagnostic()
    {
        var test = @"
using System.Linq;
using System.Threading.Tasks;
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
    public async Task Method(TestContext ctx)
    {
        var products = await ctx.Products.ToListAsync();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task ToListInNonAsyncMethod_NoDiagnostic()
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
        var products = ctx.Products.ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task FirstOrDefaultInAsyncMethod_Reports()
    {
        var test = @"
using System.Linq;
using System.Threading.Tasks;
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
    public async Task Method(TestContext ctx)
    {
        var product = {|#0:ctx.Products.FirstOrDefault()|};
        await Task.CompletedTask;
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.SyncOverAsync)
            .WithLocation(0)
            .WithArguments("FirstOrDefault", "FirstOrDefaultAsync");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task SyncQueryWithWhereInAsyncMethod_Reports()
    {
        var test = @"
using System.Linq;
using System.Threading.Tasks;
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
    public async Task Method(TestContext ctx)
    {
        var products = {|#0:ctx.Products.Where(p => p.Active).ToList()|};
        await Task.CompletedTask;
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.SyncOverAsync)
            .WithLocation(0)
            .WithArguments("ToList", "ToListAsync");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task ToListInSyncLambdaInsideAsyncMethod_NoDiagnostic()
    {
        var test = @"
using System;
using System.Linq;
using System.Threading.Tasks;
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
    public async Task Method(TestContext ctx)
    {
        Action loadProducts = () =>
        {
            var products = ctx.Products.ToList();
        };
        loadProducts();
        await Task.CompletedTask;
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }
}
