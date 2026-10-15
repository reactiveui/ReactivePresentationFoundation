using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var snapshotHashes = new Dictionary<string, string>(StringComparer.Ordinal);
var diagnostics = args[0].EndsWith(".json", StringComparison.Ordinal) ? ReadSemantic(args[0], snapshotHashes) : File.ReadAllLines(args[0])
    .Select(line => Regex.Match(line, @"^(/.*\.cs)\((\d+),(\d+)\): error SST2221:"))
    .Where(match => match.Success)
    .Select(match => (Path: match.Groups[1].Value, Line: int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture), Column: int.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture)))
    .Distinct().ToArray();
var observations = new List<object>();
var pending = new Dictionary<string, string>(StringComparer.Ordinal);
foreach (var group in diagnostics.GroupBy(diagnostic => diagnostic.Path))
{
    var source = File.ReadAllText(group.Key);
    if (snapshotHashes.TryGetValue(group.Key, out var expectedHash) && Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(group.Key))) != expectedHash)
        throw new InvalidOperationException($"The semantic source snapshot changed: {group.Key}");
    var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
    var root = tree.GetRoot();
    var edits = new SortedDictionary<int, (int Length, string Replacement)>();
    foreach (var diagnostic in group)
    {
        var offset = tree.GetText().Lines[diagnostic.Line - 1].Start + diagnostic.Column - 1;
        var statement = root.FindToken(offset).Parent?.AncestorsAndSelf().OfType<ExpressionStatementSyntax>().FirstOrDefault()
            ?? throw new InvalidOperationException($"Not an expression statement: {diagnostic}");
        if (statement.Expression is not InvocationExpressionSyntax invocation ||
            invocation.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Add" })
            throw new InvalidOperationException($"Not a diagnosed member Add call: {diagnostic}: {statement}");
        foreach (var ancestor in statement.Ancestors())
        {
            ParameterSyntax? namedUnderscore = ancestor switch
            {
                SimpleLambdaExpressionSyntax { Parameter.Identifier.ValueText: "_" } simple => simple.Parameter,
                ParenthesizedLambdaExpressionSyntax lambda when lambda.ParameterList.Parameters.Count(parameter => parameter.Identifier.ValueText == "_") == 1 => lambda.ParameterList.Parameters.Single(parameter => parameter.Identifier.ValueText == "_"),
                _ => null,
            };
            if (namedUnderscore is not null)
            {
                if (ancestor.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier => identifier.Identifier.ValueText == "_"))
                    throw new InvalidOperationException($"The named underscore has real references: {diagnostic}");
                if (!edits.ContainsKey(namedUnderscore.Identifier.SpanStart))
                {
                    edits.Add(namedUnderscore.Identifier.SpanStart, (1, "unusedCollectionNotification"));
                    observations.Add(new { path = group.Key, diagnostic.Line, diagnostic.Column, originalExpression = "_", operation = "Rename unused single underscore lambda parameter to unusedCollectionNotification so explicit discard cannot assign to that parameter" });
                }
            }

            if (ancestor is BaseMethodDeclarationSyntax method && method.ParameterList.Parameters.Any(parameter => parameter.Identifier.ValueText == "_") ||
                ancestor is BlockSyntax block && block.Statements.OfType<LocalDeclarationStatementSyntax>().SelectMany(local => local.Declaration.Variables).Any(variable => variable.Identifier.ValueText == "_"))
                throw new InvalidOperationException($"A named underscore might capture the discard: {diagnostic}");
        }

        if (root.DescendantNodes().OfType<FieldDeclarationSyntax>().SelectMany(field => field.Declaration.Variables).Any(variable => variable.Identifier.ValueText == "_"))
            throw new InvalidOperationException($"An underscore field might capture the discard: {diagnostic}");
        if (edits.ContainsKey(statement.Expression.SpanStart)) continue;
        edits.Add(statement.Expression.SpanStart, (0, "_ = "));
        observations.Add(new { path = group.Key, diagnostic.Line, diagnostic.Column, originalExpression = statement.Expression.ToString(), operation = "Insert explicit discard prefix at diagnosed invocation expression; preserve all other bytes" });
    }

    foreach (var edit in edits.Reverse()) source = source.Remove(edit.Key, edit.Value.Length).Insert(edit.Key, edit.Value.Replacement);
    pending.Add(group.Key, source);
}

foreach (var file in pending) File.WriteAllText(file.Key, file.Value);
File.WriteAllText(args[1], JsonSerializer.Serialize(new { scope = "Only actual strict compiler SST2221 diagnostics or hash-guarded semantic UIElementCollection.Add Int32 bindings for standalone Add statements; no blanket collection-name matching", diagnostics = diagnostics.Length, edits = observations }, new JsonSerializerOptions { WriteIndented = true }));

static (string Path, int Line, int Column)[] ReadSemantic(string path, Dictionary<string, string> snapshotHashes)
{
    using var document = JsonDocument.Parse(File.ReadAllText(path));
    var root = document.RootElement;
    foreach (var source in root.GetProperty("sources").EnumerateObject()) snapshotHashes.Add(source.Name, source.Value.GetString()!);
    return root.GetProperty("ignoredAddCalls").EnumerateArray().Select(call =>
    {
        if (call.GetProperty("declaringType").GetString() != "System.Windows.Controls.UIElementCollection" || call.GetProperty("returnType").GetString() is not ("int" or "System.Int32"))
            throw new InvalidDataException("Only genuine UIElementCollection.Add Int32 semantic bindings are eligible.");
        return (Path: call.GetProperty("path").GetString()!, Line: call.GetProperty("line").GetInt32(), Column: call.GetProperty("column").GetInt32());
    }).Distinct().ToArray();
}
