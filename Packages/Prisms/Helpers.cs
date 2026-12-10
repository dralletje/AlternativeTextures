using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class Helpers
{
    public static string GetUniqueFileName(ISymbol symbol)
    {
        var fqn = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var sanitized = fqn.Replace("global::", "").Replace('<', '[').Replace('>', ']');
        return $"{sanitized}.g.cs";
    }

    public static bool IsPrimaryConstructor(IMethodSymbol method) =>
        method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is TypeDeclarationSyntax;

    public static ITypeSymbol? WrapsType(INamedTypeSymbol typeSymbol)
    {
        var primaryCtor = typeSymbol.Constructors.FirstOrDefault(c =>
            c.Parameters.Length == 1 && IsPrimaryConstructor(c)
        );

        if (primaryCtor == null)
            return null;

        var expectedType = primaryCtor.Parameters[0].Type;

        var hasDeconstruct = typeSymbol
            .GetMembers("Deconstruct")
            .OfType<IMethodSymbol>()
            .Any(m =>
                m.Parameters.Length == 1
                && m.Parameters[0].RefKind == RefKind.Out
                && SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, expectedType)
            );

        if (!hasDeconstruct)
            return null;

        return expectedType;
    }
}
