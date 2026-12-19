# TurkishI.Analyzers

[![CI](https://github.com/Anilduz/TurkishI.Analyzers/actions/workflows/ci.yml/badge.svg)](https://github.com/Anilduz/TurkishI.Analyzers/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-netstandard2.0-512BD4?logo=dotnet)
![License](https://img.shields.io/badge/license-MIT-green)

Roslyn analyzers and code fixes that catch the **Turkish İ/ı bug** at compile time.

```csharp
CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

"INDEX.HTML".ToLower();               // "ındex.html"  ← dotless ı
"id".ToLower() == "ID".ToLower();     // false
"INDEX.HTML".ToLower().StartsWith("index"); // false
```

Code like this passes every test on an English machine and breaks on a Turkish server, in a Turkish
user's browser, or in a container whose `LANG` is `tr_TR.UTF-8`. This is the classic
[Turkey test](https://haacked.com/archive/2012/07/05/turkish-i-problem-and-why-you-should-care.aspx).
The .NET SDK has generic globalization rules (CA1304/CA1307/CA1309/CA1311), but most are off by
default and their messages don't explain the actual failure. TurkishI.Analyzers is small, on by
default, and each warning tells you what goes wrong and how to fix it.

## Rules

| ID | What it catches | Code fix |
|---|---|---|
| [TRI001](docs/rules/TRI001.md) | `ToUpper()` / `ToLower()` without a culture | → `ToUpperInvariant()` / `ToLowerInvariant()` |
| [TRI002](docs/rules/TRI002.md) | `StartsWith`, `EndsWith`, `IndexOf`, `LastIndexOf`, `string.Compare` without `StringComparison` | Append `StringComparison.Ordinal` or `OrdinalIgnoreCase` |
| [TRI003](docs/rules/TRI003.md) | `a.ToLower() == b.ToLower()` and similar | → `string.Equals(a, b, StringComparison.OrdinalIgnoreCase)` |

All fixes support **Fix All** in document, project and solution.

## Getting started

```bash
dotnet add package TurkishI.Analyzers
```

That's it: build, and warnings show up in your IDE and in `dotnet build` output.

Tune severity per rule in `.editorconfig`:

```ini
[*.cs]
dotnet_diagnostic.TRI001.severity = error
dotnet_diagnostic.TRI002.severity = suggestion
```

## Try it locally

```bash
git clone https://github.com/Anilduz/TurkishI.Analyzers
cd TurkishI.Analyzers
dotnet test
dotnet run --project samples/Demo
```

The demo switches to `tr-TR` and prints the real results:

```text
"INDEX.HTML".ToLower()          = ındex.html
"INDEX.HTML".ToLowerInvariant() = index.html

"id".ToLower() == "ID".ToLower()  = False
string.Equals(..., OrdinalIgnoreCase) = True

"INDEX.HTML".StartsWith("index") = False
```

## How it works

```
src/
├── TurkishI.Analyzers            # DiagnosticAnalyzers (netstandard2.0, no Workspaces dependency)
│   ├── CaseConversionAnalyzer            TRI001, TRI003  (IInvocationOperation / IBinaryOperation)
│   └── CultureSensitiveComparisonAnalyzer TRI002         (overload resolution via symbols)
├── TurkishI.Analyzers.CodeFixes  # CodeFixProviders, syntax rewrites + Simplifier
└── TurkishI.Analyzers.Package    # packs both into analyzers/dotnet/cs
tests/                            # Microsoft.CodeAnalysis.Testing verifiers (xUnit)
samples/Demo                      # runnable "Turkey test"
```

- Analyzers work on the **IOperation** tree rather than raw syntax, so static calls like `string.Compare` and chained
  expressions are resolved by the compiler, not by string matching.
- TRI002 only fires when an overload with a trailing `StringComparison` actually exists, so it never
  suggests a fix that would not compile, and ordinal `char` overloads are left alone.
- TRI001 stays quiet when TRI003 applies to the same expression, so you get one, better, fix.
- Code fixes insert `global::System.StringComparison` and let the Roslyn `Simplifier` shorten it
  based on your `using` directives.
- Built against Roslyn 4.8 so it loads in Visual Studio 2022 17.8+, Rider and the .NET 8+ SDK.

## Roadmap

- [ ] `TRI004`: `Dictionary<string, T>` / `HashSet<string>` created with `StringComparer.CurrentCultureIgnoreCase`
- [ ] `TRI005`: `Enum.Parse(..., ignoreCase: true)` on user input
- [ ] Publish to NuGet.org from a tagged release

## License

[MIT](LICENSE)
