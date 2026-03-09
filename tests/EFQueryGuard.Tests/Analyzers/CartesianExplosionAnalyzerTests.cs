using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<CartesianExplosionAnalyzer>;

public class CartesianExplosionAnalyzerTests
{
    [Fact]
    public async Task MultipleIncludes_Reports()
    {
        var test = @"
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Order
{
    public int Id { get; set; }
    public List<OrderItem> Items { get; set; }
    public List<OrderNote> Notes { get; set; }
}

public class OrderItem { public int Id { get; set; } }
public class OrderNote { public int Id { get; set; } }

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        var orders = {|#0:ctx.Orders
            .Include(o => o.Items)
            .Include(o => o.Notes)
            .ToList()|};
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.CartesianExplosion)
            .WithLocation(0)
            .WithArguments("Orders");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task MultipleIncludesWithAsSplitQuery_NoDiagnostic()
    {
        var test = @"
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Order
{
    public int Id { get; set; }
    public List<OrderItem> Items { get; set; }
    public List<OrderNote> Notes { get; set; }
}

public class OrderItem { public int Id { get; set; } }
public class OrderNote { public int Id { get; set; } }

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        var orders = ctx.Orders
            .Include(o => o.Items)
            .Include(o => o.Notes)
            .AsSplitQuery()
            .ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task SingleInclude_NoDiagnostic()
    {
        var test = @"
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Order
{
    public int Id { get; set; }
    public List<OrderItem> Items { get; set; }
}

public class OrderItem { public int Id { get; set; } }

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        var orders = ctx.Orders
            .Include(o => o.Items)
            .ToList();
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }
}
