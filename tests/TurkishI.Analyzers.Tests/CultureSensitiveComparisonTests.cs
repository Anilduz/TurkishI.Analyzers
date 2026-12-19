using V = TurkishI.Analyzers.Tests.Verify<TurkishI.Analyzers.CultureSensitiveComparisonAnalyzer, TurkishI.Analyzers.CodeFixes.CultureSensitiveComparisonCodeFixProvider>;

namespace TurkishI.Analyzers.Tests;

public class CultureSensitiveComparisonTests
{
    [Fact]
    public Task StartsWith_string_gets_Ordinal() => V.CodeFixAsync(
        """
        class C
        {
            bool M(string path) => path.{|TRI002:StartsWith|}("/api");
        }
        """,
        """
        class C
        {
            bool M(string path) => path.StartsWith("/api", System.StringComparison.Ordinal);
        }
        """);

    [Fact]
    public Task IndexOf_with_start_index_gets_OrdinalIgnoreCase() => V.CodeFixAsync(
        """
        using System;

        class C
        {
            int M(string s) => s.{|TRI002:IndexOf|}("id", 3);
        }
        """,
        """
        using System;

        class C
        {
            int M(string s) => s.IndexOf("id", 3, StringComparison.OrdinalIgnoreCase);
        }
        """,
        codeActionIndex: 1);

    [Fact]
    public Task Static_Compare_is_reported() => V.CodeFixAsync(
        """
        using System;

        class C
        {
            int M(string a, string b) => string.{|TRI002:Compare|}(a, b);
        }
        """,
        """
        using System;

        class C
        {
            int M(string a, string b) => string.Compare(a, b, StringComparison.Ordinal);
        }
        """);

    [Fact]
    public Task Char_overloads_and_explicit_comparisons_are_not_reported() => V.AnalyzerAsync(
        """
        using System;
        using System.Globalization;

        class C
        {
            void M(string s)
            {
                _ = s.IndexOf('x');
                _ = s.StartsWith('/');
                _ = s.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
                _ = s.StartsWith("a", true, CultureInfo.InvariantCulture);
                _ = s.Contains("x");
                _ = s.Equals("x");
            }
        }
        """);
}
