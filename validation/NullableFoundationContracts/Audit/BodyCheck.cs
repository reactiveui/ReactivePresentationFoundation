using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace NullableFoundationAudit;

internal static class BodyCheck
{
    internal static int Run(string before, string after, string paths, string output)
    {
        var rows = new List<object>();
        var differences = 0;
        var members = 0;
        foreach (var path in File.ReadAllLines(paths).Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            var oldPath = Path.Combine(before, path);
            var newPath = Path.Combine(after, path);
            var expected = Bodies(oldPath);
            var actual = Bodies(newPath);
            var matches = expected.SequenceEqual(actual);
            if (!matches) differences++;
            members += expected.Length;
            rows.Add(new { path, before = Program.Guard(oldPath), after = Program.Guard(newPath), comparedBodiesAndInitializers = expected.Length, matches });
        }

        Program.Write(output, new { scope = "Own RPF source method/accessor body and initializer token sequences, ignoring trivia/directives. Does not compare Microsoft implementations, generated IL, public annotations or unchanged files.", comparedEntries = members, differences, passed = differences == 0, rows });
        Console.WriteLine($"Own-source body/initializer entries: {members}; differing files: {differences}");
        return differences == 0 ? 0 : 1;
    }

    private static string[] Bodies(string path)
    {
        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path), new CSharpParseOptions(LanguageVersion.Preview)).GetRoot();
        if (root.ContainsDiagnostics) throw new InvalidDataException("Source has syntax diagnostics: " + path);
        return root.DescendantNodes().Select(Body).Where(n => n is not null).Select(n => string.Join("|", n!.DescendantTokens(descendIntoTrivia: false).Select(t => t.RawKind + ":" + t.Text))).ToArray();
    }

    private static SyntaxNode? Body(SyntaxNode node) => node switch
    {
        BaseMethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
        AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody?.Expression,
        PropertyDeclarationSyntax property => property.ExpressionBody?.Expression,
        EqualsValueClauseSyntax initializer => initializer.Value,
        _ => null,
    };
}
