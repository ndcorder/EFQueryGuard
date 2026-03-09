using EFQueryGuard.Analyzers;
using EFQueryGuard.Tests.Verifiers;
using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Analyzers;

using VerifyCS = CSharpAnalyzerVerifier<NPlusOneAnalyzer>;

public class NPlusOneAnalyzerTests
{
    [Fact]
    public async Task NavigationPropertyInForeachLoop_Reports()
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

public class OrderItem
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        foreach (var order in ctx.Orders.ToList())
        {
            var items = {|#0:order.Items|};
        }
    }
}
";
        var expected = VerifyCS.Diagnostic(DiagnosticDescriptors.NPlusOne)
            .WithLocation(0)
            .WithArguments("Order.Items");

        await VerifyCS.VerifyAnalyzerAsync(test, expected);
    }

    [Fact]
    public async Task NavigationPropertyWithInclude_NoDiagnostic()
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

public class OrderItem
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        foreach (var order in ctx.Orders.Include(o => o.Items).ToList())
        {
            var items = order.Items;
        }
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task NonNavigationPropertyInLoop_NoDiagnostic()
    {
        var test = @"
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

public class Order
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class TestContext : DbContext
{
    public DbSet<Order> Orders { get; set; }
}

public class Test
{
    public void Method(TestContext ctx)
    {
        foreach (var order in ctx.Orders.ToList())
        {
            var name = order.Name;
        }
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }

    [Fact]
    public async Task ForeachOverNonDbSet_NoDiagnostic()
    {
        var test = @"
using System.Collections.Generic;
using System.Linq;

public class Item
{
    public int Id { get; set; }
    public List<string> Tags { get; set; }
}

public class Test
{
    public void Method()
    {
        var items = new List<Item>();
        foreach (var item in items)
        {
            var tags = item.Tags;
        }
    }
}
";
        await VerifyCS.VerifyNoDiagnosticAsync(test);
    }
}
