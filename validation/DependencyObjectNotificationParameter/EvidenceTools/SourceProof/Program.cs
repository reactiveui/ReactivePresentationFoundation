using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var beforeRoot = Path.GetFullPath(args[0]);
var afterRoot = Path.GetFullPath(args[1]);
var products = Path.GetFullPath(args[2]);
var files = File.ReadAllLines(args[3]);
var references = Directory.GetFiles("/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0", "*.dll").Concat(Directory.GetFiles(products, "*.dll")).Select(path => MetadataReference.CreateFromFile(path)).ToArray();
var records = new List<object>();
var passed = true;
foreach (var file in files)
{
    var before = NormalizeFile(File.ReadAllText(Path.Combine(beforeRoot, file)), "args", file);
    var after = NormalizeFile(File.ReadAllText(Path.Combine(afterRoot, file)), "e", file);
    var equal = before.Text == after.Text && before.Methods == after.Methods && before.References == after.References && before.EmbeddedMethods == after.EmbeddedMethods && before.EmbeddedReferences == after.EmbeddedReferences;
    passed &= equal;
    records.Add(new { path = file, equal, before.Methods, before.References, before.EmbeddedMethods, before.EmbeddedReferences });
}
Console.WriteLine(JsonSerializer.Serialize(new { passed, files = files.Length, records, scope = "Read-only full own-source text comparison after normalizing only declaration tokens, references resolving to that exact parameter, matching XML parameter trivia, and the separately parsed embedded SDK source. All remaining text is exact; this is a source proof, not an IL claim." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

Result NormalizeFile(string source, string name, string path)
{
    var embeddedMethods = 0;
    var embeddedReferences = 0;
    var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
    var variable = tree.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>().SingleOrDefault(value => value.Identifier.ValueText == "ContractRootSource");
    if (variable?.Initializer?.Value is LiteralExpressionSyntax literal)
    {
        var embedded = Normalize(literal.Token.ValueText, name, path);
        embeddedMethods = embedded.Methods;
        embeddedReferences = embedded.References;
        source = source.Remove(literal.SpanStart, literal.Span.Length).Insert(literal.SpanStart, "$EMBEDDED_START$" + embedded.Text + "$EMBEDDED_END$");
    }
    var outer = Normalize(source, name, path);
    return new(outer.Text, outer.Methods, outer.References, embeddedMethods, embeddedReferences);
}

Result Normalize(string source, string name, string path)
{
    var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
    var projectDirectory = Path.GetDirectoryName(Path.Combine(afterRoot, path));
    string? project = null;
    while (projectDirectory is not null && projectDirectory.StartsWith(afterRoot, StringComparison.Ordinal))
    {
        project = Directory.GetFiles(projectDirectory, "*.csproj").SingleOrDefault();
        if (project is not null) break;
        projectDirectory = Path.GetDirectoryName(projectDirectory);
    }
    var usings = project is null ? [] : XDocument.Load(project).Descendants("Using").Select(element => (string?)element.Attribute("Include")).Where(value => value is not null).Select(value => "global using " + value + ";").ToArray();
    var usingTree = CSharpSyntaxTree.ParseText(string.Join("\n", usings), new CSharpParseOptions(LanguageVersion.Preview));
    var model = CSharpCompilation.Create("OwnSourceProof", [tree, usingTree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).GetSemanticModel(tree);
    var edits = new List<(int Start, int Length)>();
    var count = 0;
    var uses = 0;
    foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
    {
        if (method.Identifier.ValueText != "OnPropertyChanged" || method.ParameterList.Parameters.Count != 1) continue;
        var parameter = method.ParameterList.Parameters[0];
        if (parameter.Identifier.ValueText != name || model.GetDeclaredSymbol(parameter) is not IParameterSymbol symbol || symbol.Type.ToDisplayString() != "System.Windows.DependencyPropertyChangedEventArgs") continue;
        ++count;
        edits.Add((parameter.Identifier.SpanStart, parameter.Identifier.Span.Length));
        foreach (var identifier in method.DescendantNodes().OfType<IdentifierNameSyntax>().Where(value => value.Identifier.ValueText == name))
        {
            if (!SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(identifier).Symbol, symbol)) throw new InvalidOperationException("Nonparameter binding in " + path);
            ++uses;
            edits.Add((identifier.SpanStart, identifier.Span.Length));
        }
        foreach (Match match in Regex.Matches(method.GetLeadingTrivia().ToFullString(), "<param\\s+name\\s*=\\s*\"(" + name + ")\""))
        {
            var group = match.Groups[1];
            edits.Add((method.FullSpan.Start + group.Index, group.Length));
        }
    }
    foreach (var edit in edits.OrderByDescending(value => value.Start)) source = source.Remove(edit.Start, edit.Length).Insert(edit.Start, "$PARAMETER$");
    return new(source, count, uses, 0, 0);
}

internal sealed record Result(string Text, int Methods, int References, int EmbeddedMethods, int EmbeddedReferences);
