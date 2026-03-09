using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<MissingAsNoTrackingAnalyzer>;

public class MissingAsNoTrackingAnalyzerTests
{
    [Fact]
    public async Task ReadOnlyQueryWithoutAsNoTracking_Reports()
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
        var products = {|#0:ctx.Products.ToList()|};
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.MissingAsNoTracking)
            .WithLocation(0)
            .WithArguments("Products");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task QueryWithAsNoTracking_NoDiagnostic()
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
        var products = ctx.Products.AsNoTracking().ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task QueryWithAsNoTrackingWithIdentityResolution_NoDiagnostic()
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
        var products = ctx.Products.AsNoTrackingWithIdentityResolution().ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task QueryWithSaveChangesInScope_NoDiagnostic()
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
        ctx.SaveChanges();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task AsyncQueryWithoutAsNoTracking_Reports()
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
        var products = await {|#0:ctx.Products.ToListAsync()|};
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.MissingAsNoTracking)
            .WithLocation(0)
            .WithArguments("Products");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }
}
