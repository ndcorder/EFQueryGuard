using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<UnboundedQueryAnalyzer>;

public class UnboundedQueryAnalyzerTests
{
    [Fact]
    public async Task ToListWithoutTake_Reports()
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
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnboundedQuery)
            .WithLocation(0)
            .WithArguments("Products");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task ToListAsyncWithoutTake_Reports()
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
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnboundedQuery)
            .WithLocation(0)
            .WithArguments("Products");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task ToListWithTake_NoDiagnostic()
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
        var products = ctx.Products.Take(10).ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task ToArrayWithoutTake_Reports()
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
        var products = {|#0:ctx.Products.ToArray()|};
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.UnboundedQuery)
            .WithLocation(0)
            .WithArguments("Products");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task FirstOrDefault_NoDiagnostic()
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
        var product = ctx.Products.FirstOrDefault();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task ToListWithWhereAndTake_NoDiagnostic()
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
        var products = ctx.Products.Where(p => p.Active).Take(10).ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }
}
