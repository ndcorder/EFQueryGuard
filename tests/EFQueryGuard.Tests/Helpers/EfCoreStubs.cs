namespace EFQueryGuard.Tests.Helpers;

/// <summary>
/// Minimal EF Core type stubs for Roslyn analyzer testing.
/// These provide the same type names and namespaces as the real EF Core types
/// so the analyzers' semantic analysis works correctly.
/// </summary>
public static class EfCoreStubs
{
    public const string Source = @"
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Microsoft.EntityFrameworkCore
{
    public class DbContext
    {
        public int SaveChanges() => 0;
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    public abstract class DbSet<TEntity> : IQueryable<TEntity>, IEnumerable<TEntity> where TEntity : class
    {
        public Type ElementType => typeof(TEntity);
        public Expression Expression => Expression.Constant(this);
        public IQueryProvider Provider => null;
        public IEnumerator<TEntity> GetEnumerator() => null;
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public static class EntityFrameworkQueryableExtensions
    {
        public static IQueryable<T> AsNoTracking<T>(this IQueryable<T> source) where T : class => source;
        public static IQueryable<T> AsNoTrackingWithIdentityResolution<T>(this IQueryable<T> source) where T : class => source;

        public static IQueryable<T> Include<T, TProperty>(
            this IQueryable<T> source,
            Expression<Func<T, TProperty>> navigationPropertyPath) where T : class => source;

        public static IQueryable<T> AsSplitQuery<T>(this IQueryable<T> source) where T : class => source;

        public static Task<List<T>> ToListAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.ToList());

        public static Task<T[]> ToArrayAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.ToArray());

        public static Task<T> FirstOrDefaultAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.FirstOrDefault());

        public static Task<T> FirstAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.First());

        public static Task<T> SingleOrDefaultAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.SingleOrDefault());

        public static Task<T> SingleAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.Single());

        public static Task<int> CountAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.Count());

        public static Task<bool> AnyAsync<T>(this IQueryable<T> source, CancellationToken ct = default)
            => Task.FromResult(source.Any());
    }
}
";
}
