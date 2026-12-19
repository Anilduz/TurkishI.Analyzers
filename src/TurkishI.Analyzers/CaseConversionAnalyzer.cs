using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace TurkishI.Analyzers;

/// <summary>
/// Reports culture-dependent case conversion (TRI001) and equality checks built on
/// case conversion (TRI003).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CaseConversionAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptors.CaseConversionWithoutCulture, Descriptors.CaseInsensitiveComparisonViaConversion);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeInvocation, OperationKind.Invocation);
        context.RegisterOperationAction(AnalyzeBinary, OperationKind.Binary);
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (!IsCultureDependentCaseConversion(invocation))
        {
            return;
        }

        // When the call is one side of "a.ToLower() == b.ToLower()", TRI003 gives the better fix.
        if (invocation.Parent is IBinaryOperation binary && IsCaseConversionEquality(binary))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Descriptors.CaseConversionWithoutCulture,
            GetNameLocation(invocation),
            invocation.TargetMethod.Name));
    }

    private static void AnalyzeBinary(OperationAnalysisContext context)
    {
        var binary = (IBinaryOperation)context.Operation;
        if (IsCaseConversionEquality(binary))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Descriptors.CaseInsensitiveComparisonViaConversion,
                binary.Syntax.GetLocation()));
        }
    }

    internal static bool IsCaseConversionEquality(IBinaryOperation binary)
    {
        if (binary.OperatorKind is not (BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals))
        {
            return false;
        }

        return IsAnyCaseConversion(binary.LeftOperand, out var left)
            && IsAnyCaseConversion(binary.RightOperand, out var right)
            && IsUpper(left) == IsUpper(right);
    }

    private static bool IsCultureDependentCaseConversion(IInvocationOperation invocation)
    {
        var method = invocation.TargetMethod;
        return method.ContainingType?.SpecialType == SpecialType.System_String
            && method.Parameters.Length == 0
            && method.Name is "ToUpper" or "ToLower";
    }

    private static bool IsAnyCaseConversion(IOperation operation, out IInvocationOperation invocation)
    {
        invocation = null!;
        if (operation is IInvocationOperation candidate
            && candidate.TargetMethod.ContainingType?.SpecialType == SpecialType.System_String
            && candidate.Instance is not null
            && candidate.TargetMethod.Name is "ToUpper" or "ToLower" or "ToUpperInvariant" or "ToLowerInvariant")
        {
            invocation = candidate;
            return true;
        }

        return false;
    }

    private static bool IsUpper(IInvocationOperation invocation) =>
        invocation.TargetMethod.Name.StartsWith("ToUpper", System.StringComparison.Ordinal);

    internal static Location GetNameLocation(IInvocationOperation invocation)
    {
        if (invocation.Syntax is Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax
            {
                Expression: Microsoft.CodeAnalysis.CSharp.Syntax.MemberAccessExpressionSyntax memberAccess
            })
        {
            return memberAccess.Name.GetLocation();
        }

        return invocation.Syntax.GetLocation();
    }
}
