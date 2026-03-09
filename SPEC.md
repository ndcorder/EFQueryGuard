# EFQueryGuard — Project Specification

**19. EFQueryGuard**

*A Roslyn analyzer that catches EF Core performance traps at compile
time.*

  --------------------- -------------------------------------------------
  **Language**          C# / .NET 8+

  **Distribution**      NuGet (dotnet add package EFQueryGuard)

  **Build Time**        7--10 days

  **License**           MIT

  **Category**          Code Quality / Roslyn Analyzer / C#
  --------------------- -------------------------------------------------

**Problem**

Entity Framework Core performance problems are among the most common
.NET issues. N+1 queries, missing AsNoTracking(), unbounded queries,
cartesian explosions from multiple Include() calls, and synchronous
database calls in async contexts are pervasive. These are detectable
from code patterns but no existing analyzer catches them
comprehensively.

**Solution**

A Roslyn analyzer focused exclusively on EF Core query patterns. Detects
performance antipatterns at compile time with clear explanations and
suggested fixes. Integrates into the build process via NuGet with zero
configuration.

**Core Features**

- **N+1 detection:** Flags navigation property access inside loops when
  the collection was loaded without Include(). Detects both explicit
  loops and LINQ projections.

- **Missing AsNoTracking:** Warns when read-only queries (no subsequent
  SaveChanges in scope) don't use AsNoTracking() or
  AsNoTrackingWithIdentityResolution().

- **Unbounded queries:** Flags ToListAsync() without Take() or
  pagination on large tables. Configurable entity threshold.

- **Cartesian explosion:** Warns when multiple Include() calls on
  collection navigations will produce a cartesian product. Suggests
  AsSplitQuery().

- **Sync over async:** Detects .ToList() and .FirstOrDefault()
  (synchronous) on DbSet when in an async method.

- **Client evaluation:** Flags LINQ expressions that will trigger
  client-side evaluation (operations EF can't translate to SQL).

**Technical Architecture**

Roslyn DiagnosticAnalyzer using semantic analysis to detect DbContext,
DbSet<T>, and IQueryable<T> types and their method chains. The N+1
detector tracks variable flow to determine if a navigation property was
loaded. Each rule uses operation-level analysis (IOperation tree) for
more precise detection than syntax-only analysis. Configurable via
.editorconfig entries.

**CLI / API Surface**

> // Install and build to see diagnostics
>
> dotnet add package EFQueryGuard
>
> // Example diagnostics:
>
> // EFQ001: Navigation 'Order.Items' accessed in loop without
> Include()
>
> // EFQ002: Read-only query on 'Users' missing AsNoTracking()
>
> // EFQ003: Unbounded query on 'Products' - add Take() or pagination
>
> // EFQ004: Multiple collection Includes cause cartesian explosion
>
> // EFQ005: Synchronous query in async method - use ToListAsync()

**Key Dependencies**

- Microsoft.CodeAnalysis.CSharp (Roslyn SDK)

**Scope Boundaries**

**In scope:** N+1, AsNoTracking, unbounded queries, cartesian explosion,
sync-over-async, client evaluation. EF Core 6--9.

**Out of scope:** SQL query plan analysis (requires runtime). Index
recommendations. Migration analysis. EF Core configuration validation.

**Success Criteria**

- Detects N+1 patterns in at least 5 popular open-source EF Core
  projects

- Zero false positives on well-written EF Core code (eShop reference
  app)

- Each diagnostic links to a documentation page explaining the
  performance impact