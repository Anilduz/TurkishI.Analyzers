using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace TurkishI.Analyzers;

/// <summary>
/// Reports calls to culture-sensitive string comparison overloads when an overload that
/// takes <see cref="System.StringComparison"/> exists (TRI002).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CultureSensitiveComparisonAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> CandidateNames =
        ImmutableHashSet.Create("StartsWith", "EndsWith", "IndexOf", "LastIndexOf", "Compare");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptors.CultureSensitiveComparison);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var stringComparison = start.Compilation.GetTypeByMetadataName("System.StringComparison");
            if (stringComparison is null)
            {
                return;
            }

            start.RegisterOperationAction(
                ctx => Analyze(ctx, stringComparison),
                OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol stringComparison)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var method = invocation.TargetMethod;

        if (method.ContainingType?.SpecialType != SpecialType.System_String
            || !CandidateNames.Contains(method.Name)
            || !method.Parameters.Any(p => p.Type.SpecialType == SpecialType.System_String)
            || method.Parameters.Any(p => IsComparisonOrCultureParameter(p.Type, stringComparison)))
        {
            return;
        }

        if (!HasStringComparisonOverload(method, stringComparison))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Descriptors.CultureSensitiveComparison,
            CaseConversionAnalyzer.GetNameLocation(invocation),
            method.Name));
    }

    private static bool IsComparisonOrCultureParameter(ITypeSymbol type, INamedTypeSymbol stringComparison) =>
        SymbolEqualityComparer.Default.Equals(type, stringComparison)
        || type.ToDisplayString() is "System.Globalization.CultureInfo" or "System.Globalization.CompareOptions" or "System.IFormatProvider"
        || type.SpecialType == SpecialType.System_Boolean;

    /// <summary>True when the same method group has an overload with the same parameters plus a trailing StringComparison.</summary>
    internal static bool HasStringComparisonOverload(IMethodSymbol method, INamedTypeSymbol stringComparison) =>
        method.ContainingType.GetMembers(method.Name)
            .OfType<IMethodSymbol>()
            .Any(candidate =>
                candidate.IsStatic == method.IsStatic
                && candidate.Parameters.Length == method.Parameters.Length + 1
                && SymbolEqualityComparer.Default.Equals(candidate.Parameters.Last().Type, stringComparison)
                && candidate.Parameters
                    .Take(method.Parameters.Length)
                    .Select(p => p.Type)
                    .SequenceEqual(method.Parameters.Select(p => p.Type), SymbolEqualityComparer.Default));
}
