using Microsoft.CodeAnalysis;

namespace TurkishI.Analyzers;

/// <summary>Diagnostic descriptors shipped by TurkishI.Analyzers.</summary>
public static class Descriptors
{
    private const string Category = "Globalization";
    private const string HelpBase = "https://github.com/Anilduz/TurkishI.Analyzers/blob/main/docs/rules/";

    public static readonly DiagnosticDescriptor CaseConversionWithoutCulture = new(
        id: "TRI001",
        title: "Case conversion depends on the current culture",
        messageFormat: "'{0}' uses the current culture; under tr-TR \"i\" becomes \"İ\" and \"I\" becomes \"ı\". Use '{0}Invariant()' or pass a CultureInfo explicitly.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "String.ToUpper() and String.ToLower() without arguments use CultureInfo.CurrentCulture. On machines running with the Turkish culture this silently produces dotted/dotless I characters and breaks identifiers, keys, file names and protocol values.",
        helpLinkUri: HelpBase + "TRI001.md");

    public static readonly DiagnosticDescriptor CultureSensitiveComparison = new(
        id: "TRI002",
        title: "String comparison depends on the current culture",
        messageFormat: "'{0}' compares strings with the current culture; pass a StringComparison value explicitly",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Overloads such as StartsWith(string), EndsWith(string), IndexOf(string) and String.Compare(string, string) are culture sensitive. Under tr-TR they treat 'I' and 'i' as different letters for case-insensitive matching and can also change ordering. Pass StringComparison.Ordinal (or OrdinalIgnoreCase) for non-linguistic data.",
        helpLinkUri: HelpBase + "TRI002.md");

    public static readonly DiagnosticDescriptor CaseInsensitiveComparisonViaConversion = new(
        id: "TRI003",
        title: "Use a case-insensitive comparison instead of converting case",
        messageFormat: "Comparing case-converted strings is culture sensitive and allocates; use string.Equals(a, b, StringComparison.OrdinalIgnoreCase)",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "Patterns like a.ToLower() == b.ToLower() allocate two strings and give wrong answers under tr-TR (\"FILE\".ToLower() is \"fıle\"). String.Equals with StringComparison.OrdinalIgnoreCase is both correct and allocation free.",
        helpLinkUri: HelpBase + "TRI003.md");
}
