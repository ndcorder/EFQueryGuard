# EFQueryGuard Implementation Plan

## Architecture

- Each diagnostic rule is a separate `DiagnosticAnalyzer` class
- Shared helper `EfCoreHelpers` provides method chain walking and DbSet/DbContext type detection
- Tests use stub EF Core types (no runtime EF dependency) with `CSharpAnalyzerVerifier<T>`
- NuGet package ships the analyzer DLL in `analyzers/dotnet/cs`

## Diagnostic Rules

| ID | Name | Severity | Description |
|-|-|-|-|
| EFQ001 | N+1 Query | Warning | Navigation property access in loop without Include() |
| EFQ002 | Missing AsNoTracking | Info | Read-only query without AsNoTracking() |
| EFQ003 | Unbounded Query | Warning | ToList/ToArray without Take() or pagination |
| EFQ004 | Cartesian Explosion | Warning | Multiple collection Includes without AsSplitQuery() |
| EFQ005 | Sync over Async | Warning | Synchronous query in async method |
| EFQ006 | Client Evaluation | Info | Non-translatable method call in LINQ expression |

## Implementation Order (Critical Path)

### Step 1: Shared Infrastructure
- `DiagnosticDescriptors.cs` — All diagnostic descriptors
- `EfCoreHelpers.cs` — Method chain walker, DbSet/DbContext type detection

### Step 2: Simplest Analyzers First
- **EFQ005 SyncOverAsyncAnalyzer** — Detect sync methods on DbSet/IQueryable in async methods
- **EFQ003 UnboundedQueryAnalyzer** — Detect ToList/ToArray without Take/First

### Step 3: Medium Complexity
- **EFQ002 MissingAsNoTrackingAnalyzer** — Detect missing AsNoTracking on read-only queries
- **EFQ004 CartesianExplosionAnalyzer** — Detect multiple Include() without AsSplitQuery()

### Step 4: Complex Analyzers
- **EFQ001 NPlusOneAnalyzer** — Detect navigation property access in foreach loops
- **EFQ006 ClientEvaluationAnalyzer** — Detect non-translatable method calls in Where/Select

### Step 5: Test Infrastructure
- `EfCoreStubs.cs` — Minimal EF Core type stubs for test compilation
- `CSharpAnalyzerVerifier.cs` — Test verifier helper

### Step 6: Tests for Each Analyzer
- Positive tests (diagnostic reported correctly)
- Negative tests (no false positives on correct code)
- Edge cases

## Detection Strategies

**EFQ001 (N+1):** Register for ForEachStatement. Walk the collection expression chain to verify it originates from DbSet. Check body for member access on the iteration variable where the property type is a collection. Cross-reference with Include() calls in the chain.

**EFQ002 (AsNoTracking):** Register for materializing InvocationExpression on DbSet chains. Check chain for AsNoTracking(). Check containing method for SaveChanges() calls to avoid false positives.

**EFQ003 (Unbounded):** Register for ToList/ToListAsync/ToArray/ToArrayAsync invocations on DbSet chains. Check chain for Take/First/Single/pagination methods.

**EFQ004 (Cartesian):** Register for Include() invocations. Count Include() calls in the chain. If >=2 and no AsSplitQuery(), report.

**EFQ005 (Sync in Async):** Register for sync materializing methods. Check if receiver type implements IQueryable. Check if containing method is async.

**EFQ006 (Client Eval):** Register for Where/Select invocations on IQueryable chains. Inspect lambda body for user-defined method calls (non-library methods).
