using Microsoft.CodeAnalysis;

namespace EFQueryGuard;

internal static class DiagnosticDescriptors
{
    private const string Category = "EFCore.Performance";
    private const string HelpLinkBase = "https://efqueryguard.github.io/rules/";

    public static readonly DiagnosticDescriptor NPlusOne = new(
        id: "EFQ001",
        title: "Navigation property accessed in loop without Include()",
        messageFormat: "Navigation '{0}' accessed in loop without Include(). This causes N+1 queries.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ001");

    public static readonly DiagnosticDescriptor MissingAsNoTracking = new(
        id: "EFQ002",
        title: "Read-only query missing AsNoTracking()",
        messageFormat: "Read-only query on '{0}' missing AsNoTracking(). Add AsNoTracking() or AsNoTrackingWithIdentityResolution() for better performance.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ002");

    public static readonly DiagnosticDescriptor UnboundedQuery = new(
        id: "EFQ003",
        title: "Unbounded query without Take() or pagination",
        messageFormat: "Unbounded query on '{0}'. Add Take() or pagination to limit results.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ003");

    public static readonly DiagnosticDescriptor CartesianExplosion = new(
        id: "EFQ004",
        title: "Multiple collection Includes cause cartesian explosion",
        messageFormat: "Multiple Include() calls on '{0}' may cause a cartesian explosion. Use AsSplitQuery() to avoid.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ004");

    public static readonly DiagnosticDescriptor SyncOverAsync = new(
        id: "EFQ005",
        title: "Synchronous query in async method",
        messageFormat: "Synchronous call '{0}' on query in async method. Use '{1}' instead.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ005");

    public static readonly DiagnosticDescriptor ClientEvaluation = new(
        id: "EFQ006",
        title: "Expression may trigger client-side evaluation",
        messageFormat: "Call to '{0}' inside query expression may trigger client-side evaluation. Consider extracting it or using a translatable alternative.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        helpLinkUri: HelpLinkBase + "EFQ006");
}
