using V = TurkishI.Analyzers.Tests.Verify<TurkishI.Analyzers.CaseConversionAnalyzer, TurkishI.Analyzers.CodeFixes.CaseConversionCodeFixProvider>;
using V3 = TurkishI.Analyzers.Tests.Verify<TurkishI.Analyzers.CaseConversionAnalyzer, TurkishI.Analyzers.CodeFixes.CaseInsensitiveComparisonCodeFixProvider>;

namespace TurkishI.Analyzers.Tests;

public class CaseConversionTests
{
    [Fact]
    public Task ToUpper_without_culture_is_reported_and_fixed() => V.CodeFixAsync(
        """
        class C
        {
            string M(string key) => key.{|TRI001:ToUpper|}();
        }
        """,
        """
        class C
        {
            string M(string key) => key.ToUpperInvariant();
        }
        """);

    [Fact]
    public Task ToLower_without_culture_is_reported_and_fixed() => V.CodeFixAsync(
        """
        class C
        {
            string M(string header) => header.Trim().{|TRI001:ToLower|}();
        }
        """,
        """
        class C
        {
            string M(string header) => header.Trim().ToLowerInvariant();
        }
        """);

    [Fact]
    public Task Explicit_culture_and_invariant_calls_are_not_reported() => V.AnalyzerAsync(
        """
        using System.Globalization;

        class C
        {
            void M(string s)
            {
                _ = s.ToUpperInvariant();
                _ = s.ToLowerInvariant();
                _ = s.ToUpper(new CultureInfo("tr-TR"));
                _ = s.ToLower(CultureInfo.InvariantCulture);
            }
        }
        """);

    [Fact]
    public Task Char_ToUpper_is_not_reported() => V.AnalyzerAsync(
        """
        class C
        {
            char M(char c) => char.ToUpper(c, System.Globalization.CultureInfo.InvariantCulture);
        }
        """);

    [Fact]
    public Task Equality_of_lowered_strings_is_reported_as_TRI003_and_fixed() => V3.CodeFixAsync(
        """
        class C
        {
            bool M(string a, string b) => {|TRI003:a.ToLower() == b.ToLower()|};
        }
        """,
        """
        class C
        {
            bool M(string a, string b) => string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);
        }
        """);

    [Fact]
    public Task Inequality_of_uppered_strings_is_negated() => V3.CodeFixAsync(
        """
        class C
        {
            bool M(string a, string b) => {|TRI003:a.ToUpperInvariant() != b.ToUpperInvariant()|};
        }
        """,
        """
        class C
        {
            bool M(string a, string b) => !string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);
        }
        """);

    [Fact]
    public Task Mixed_upper_and_lower_is_not_TRI003() => V3.AnalyzerAsync(
        """
        class C
        {
            bool M(string a, string b) => a.ToUpperInvariant() == b.ToLowerInvariant();
        }
        """);
}
