# EFQueryGuard

Roslyn analyzer that catches EF Core performance traps at compile time.

## Project Structure

- `src/EFQueryGuard/` — Analyzer library (targets netstandard2.0)
- `tests/EFQueryGuard.Tests/` — xUnit tests using Roslyn analyzer testing framework

## Conventions

- **Coding style**: C# with file-scoped namespaces, no nullable annotations in analyzer project (netstandard2.0)
- **Diagnostic IDs**: EFQ001–EFQ006, defined in `DiagnosticDescriptors.cs`
- **Commit format**: `type: description` (feat, fix, test, docs, refactor, chore)
- **Test pattern**: One test class per analyzer, using `CSharpAnalyzerVerifier<T>` with EF Core stub types

## Commands

```bash
dotnet build                    # Build all
dotnet test                     # Run tests
dotnet build --no-incremental   # Clean build
dotnet format                   # Format code
```

## Analyzer Architecture

Each analyzer extends `DiagnosticAnalyzer` and registers syntax node actions.
`EfCoreHelpers` provides shared utilities for walking method chains and identifying DbSet/DbContext types.
Test code uses stub EF Core types defined in `EfCoreStubs.cs` — no actual EF Core dependency needed for tests.
