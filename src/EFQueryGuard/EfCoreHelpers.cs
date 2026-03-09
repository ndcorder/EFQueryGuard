using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EFQueryGuard;

internal static class EfCoreHelpers
{
    private static readonly HashSet<string> MaterializingMethods = new()
    {
        "ToList", "ToListAsync", "ToArray", "ToArrayAsync",
        "First", "FirstAsync", "FirstOrDefault", "FirstOrDefaultAsync",
        "Single", "SingleAsync", "SingleOrDefault", "SingleOrDefaultAsync",
        "Count", "CountAsync", "Any", "AnyAsync",
        "Load", "LoadAsync"
    };

    private static readonly HashSet<string> SyncMaterializingMethods = new()
    {
        "ToList", "ToArray", "First", "FirstOrDefault",
        "Single", "SingleOrDefault", "Count", "Any", "Load"
    };

    private static readonly HashSet<string> AsyncMaterializingMethods = new()
    {
        "ToListAsync", "ToArrayAsync", "FirstAsync", "FirstOrDefaultAsync",
        "SingleAsync", "SingleOrDefaultAsync", "CountAsync", "AnyAsync", "LoadAsync"
    };

    private static readonly HashSet<string> BoundingMethods = new()
    {
        "Take", "First", "FirstAsync", "FirstOrDefault", "FirstOrDefaultAsync",
        "Single", "SingleAsync", "SingleOrDefault", "SingleOrDefaultAsync"
    };

    private static readonly HashSet<string> BulkMaterializingMethods = new()
    {
        "ToList", "ToListAsync", "ToArray", "ToArrayAsync"
    };

    public static bool IsMaterializingMethod(string name) => MaterializingMethods.Contains(name);
    public static bool IsSyncMaterializingMethod(string name) => SyncMaterializingMethods.Contains(name);
    public static bool IsAsyncMaterializingMethod(string name) => AsyncMaterializingMethods.Contains(name);
    public static bool IsBoundingMethod(string name) => BoundingMethods.Contains(name);
    public static bool IsBulkMaterializingMethod(string name) => BulkMaterializingMethods.Contains(name);

    public static string GetAsyncEquivalent(string syncMethod) => syncMethod switch
    {
        "ToList" => "ToListAsync",
        "ToArray" => "ToArrayAsync",
        "First" => "FirstAsync",
        "FirstOrDefault" => "FirstOrDefaultAsync",
        "Single" => "SingleAsync",
        "SingleOrDefault" => "SingleOrDefaultAsync",
        "Count" => "CountAsync",
        "Any" => "AnyAsync",
        "Load" => "LoadAsync",
        _ => syncMethod + "Async"
    };

    public static bool IsDbSetType(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol namedType)
        {
            return namedType.Name == "DbSet"
                && namedType.ContainingNamespace != null
                && namedType.ContainingNamespace.ToDisplayString() == "Microsoft.EntityFrameworkCore";
        }
        return false;
    }

    public static bool IsDbContextType(ITypeSymbol type)
    {
        var current = type;
        while (current != null)
        {
            if (current.Name == "DbContext"
                && current.ContainingNamespace != null
                && current.ContainingNamespace.ToDisplayString() == "Microsoft.EntityFrameworkCore")
                return true;
            current = current.BaseType;
        }
        return false;
    }

    public static bool IsQueryableType(ITypeSymbol type)
    {
        if (type == null) return false;

        if (IsNamedQueryable(type)) return true;
        if (IsDbSetType(type)) return true;

        foreach (var iface in type.AllInterfaces)
        {
            if (IsNamedQueryable(iface)) return true;
        }

        return false;
    }

    private static bool IsNamedQueryable(ITypeSymbol type)
    {
        return type.Name == "IQueryable"
            && type.ContainingNamespace != null
            && type.ContainingNamespace.ToDisplayString() == "System.Linq";
    }

    /// <summary>
    /// Walks a method chain like ctx.Products.Where(...).Include(...).ToList()
    /// Returns the root expression and all method names in the chain.
    /// </summary>
    public static (ExpressionSyntax Root, List<string> Methods) WalkMethodChain(ExpressionSyntax expression)
    {
        var methods = new List<string>();
        var current = expression;

        while (current is InvocationExpressionSyntax invocation)
        {
            if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                methods.Add(memberAccess.Name.Identifier.ValueText);
                current = memberAccess.Expression;
            }
            else
            {
                break;
            }
        }

        return (current, methods);
    }

    /// <summary>
    /// Determines if an expression chain originates from a DbSet property.
    /// </summary>
    public static bool StartsFromDbSet(
        ExpressionSyntax expression,
        SemanticModel model,
        out ITypeSymbol entityType,
        out List<string> chainMethods)
    {
        var (root, methods) = WalkMethodChain(expression);
        chainMethods = methods;
        entityType = null;

        return TryGetDbSetEntityType(root, model, out entityType);
    }

    /// <summary>
    /// Gets the DbSet entity type from an expression (e.g., ctx.Products).
    /// </summary>
    public static bool TryGetDbSetEntityType(ExpressionSyntax expression, SemanticModel model, out ITypeSymbol entityType)
    {
        entityType = null;

        var symbolInfo = model.GetSymbolInfo(expression);
        var symbol = symbolInfo.Symbol;

        if (symbol is IPropertySymbol property && IsDbSetType(property.Type))
        {
            var dbSetType = (INamedTypeSymbol)property.Type;
            if (dbSetType.TypeArguments.Length > 0)
            {
                entityType = dbSetType.TypeArguments[0];
                return true;
            }
        }

        var typeInfo = model.GetTypeInfo(expression);
        if (typeInfo.Type != null && IsDbSetType(typeInfo.Type))
        {
            var dbSetType = (INamedTypeSymbol)typeInfo.Type;
            if (dbSetType.TypeArguments.Length > 0)
            {
                entityType = dbSetType.TypeArguments[0];
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets property names passed to Include() calls in a method chain.
    /// </summary>
    public static HashSet<string> GetIncludedProperties(ExpressionSyntax expression)
    {
        var result = new HashSet<string>();
        var current = expression;

        while (current is InvocationExpressionSyntax invocation)
        {
            if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                if (memberAccess.Name.Identifier.ValueText == "Include"
                    && invocation.ArgumentList.Arguments.Count > 0)
                {
                    var arg = invocation.ArgumentList.Arguments[0].Expression;

                    if (arg is SimpleLambdaExpressionSyntax lambda
                        && lambda.Body is MemberAccessExpressionSyntax bodyMember)
                    {
                        result.Add(bodyMember.Name.Identifier.ValueText);
                    }
                    else if (arg is LiteralExpressionSyntax literal
                        && literal.IsKind(SyntaxKind.StringLiteralExpression))
                    {
                        result.Add(literal.Token.ValueText);
                    }
                }
                current = memberAccess.Expression;
            }
            else
            {
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// Counts the number of Include() calls in a method chain.
    /// </summary>
    public static int CountIncludes(ExpressionSyntax expression)
    {
        int count = 0;
        var current = expression;

        while (current is InvocationExpressionSyntax invocation)
        {
            if (invocation.Expression is MemberAccessExpressionSyntax memberAccess)
            {
                if (memberAccess.Name.Identifier.ValueText == "Include")
                    count++;
                current = memberAccess.Expression;
            }
            else
            {
                break;
            }
        }

        return count;
    }

    /// <summary>
    /// Checks if a property looks like a navigation property (collection of entities).
    /// </summary>
    public static bool IsCollectionNavigationProperty(IPropertySymbol property)
    {
        var type = property.Type;
        if (type is INamedTypeSymbol namedType)
        {
            // Check for ICollection<T>, IList<T>, List<T>, IEnumerable<T>, HashSet<T>, Collection<T>
            if (namedType.IsGenericType && namedType.TypeArguments.Length == 1)
            {
                var elementType = namedType.TypeArguments[0];
                var typeName = namedType.OriginalDefinition.ToDisplayString();

                if (IsCollectionInterfaceOrClass(typeName) && elementType.TypeKind == TypeKind.Class
                    && elementType.SpecialType == SpecialType.None)
                {
                    return true;
                }
            }

            // Also check interfaces
            foreach (var iface in namedType.AllInterfaces)
            {
                if (iface.IsGenericType && iface.TypeArguments.Length == 1)
                {
                    var elementType = iface.TypeArguments[0];
                    if (iface.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.ICollection<T>"
                        && elementType.TypeKind == TypeKind.Class
                        && elementType.SpecialType == SpecialType.None)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static bool IsCollectionInterfaceOrClass(string typeName)
    {
        return typeName == "System.Collections.Generic.ICollection<T>"
            || typeName == "System.Collections.Generic.IList<T>"
            || typeName == "System.Collections.Generic.List<T>"
            || typeName == "System.Collections.Generic.IEnumerable<T>"
            || typeName == "System.Collections.Generic.HashSet<T>"
            || typeName == "System.Collections.ObjectModel.Collection<T>";
    }

    /// <summary>
    /// Checks if the containing method has SaveChanges or SaveChangesAsync calls.
    /// </summary>
    public static bool ContainingScopeHasSaveChanges(SyntaxNode node)
    {
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method == null) return false;

        return method.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Any(inv =>
            {
                if (inv.Expression is MemberAccessExpressionSyntax ma)
                {
                    var name = ma.Name.Identifier.ValueText;
                    return name == "SaveChanges" || name == "SaveChangesAsync";
                }
                return false;
            });
    }

    /// <summary>
    /// Checks if the containing method is async.
    /// </summary>
    public static bool IsInAsyncMethod(SyntaxNode node)
    {
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        if (method != null)
            return method.Modifiers.Any(SyntaxKind.AsyncKeyword);

        var localFunc = node.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();
        if (localFunc != null)
            return localFunc.Modifiers.Any(SyntaxKind.AsyncKeyword);

        var lambda = node.FirstAncestorOrSelf<LambdaExpressionSyntax>();
        if (lambda != null)
            return lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);

        return false;
    }

    /// <summary>
    /// Gets the DbSet property name from a method chain root.
    /// e.g., for ctx.Products returns "Products".
    /// </summary>
    public static string GetDbSetPropertyName(ExpressionSyntax root)
    {
        if (root is MemberAccessExpressionSyntax memberAccess)
            return memberAccess.Name.Identifier.ValueText;
        if (root is IdentifierNameSyntax identifier)
            return identifier.Identifier.ValueText;
        return "Unknown";
    }
}
