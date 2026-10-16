using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var rootPath = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
var products = Path.GetFullPath(args[2]);
var patchPaths = File.ReadAllLines(args[3]).ToHashSet(StringComparer.Ordinal);
var references = Directory.GetFiles("/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0", "*.dll")
    .Concat(Directory.GetFiles(products, "*.dll"))
    .Select(path => MetadataReference.CreateFromFile(path)).ToArray();
var records = new List<object>();
var namedCalls = new List<object>();
var outside = new SortedSet<string>(StringComparer.Ordinal);
var declared = 0;
var bound = 0;
var embeddedDeclared = 0;
var embeddedBound = 0;
var alreadyCanonical = 0;
var allBound = true;
foreach (var directory in new[] { "src", "tests", "schema", "validation" })
{
    foreach (var file in Directory.EnumerateFiles(Path.Combine(rootPath, directory), "*", SearchOption.AllDirectories)
        .Where(path => (path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".cs.template", StringComparison.Ordinal)) &&
            !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
        .Order(StringComparer.Ordinal))
    {
        var text = File.ReadAllText(file);
        if (!text.Contains("OnPropertyChanged", StringComparison.Ordinal)) continue;
        var path = Path.GetRelativePath(rootPath, file);
        Inspect(path, text, false);
        var tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview));
        foreach (var variable in tree.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>())
        {
            if (variable.Initializer?.Value is not LiteralExpressionSyntax literal || !literal.IsKind(SyntaxKind.StringLiteralExpression)) continue;
            var value = literal.Token.ValueText;
            if (value.Contains("OnPropertyChanged", StringComparison.Ordinal)) Inspect(path + "#" + variable.Identifier.ValueText, value, true);
        }
    }
}
Directory.CreateDirectory(output);
File.WriteAllText(Path.Combine(output, "inventory.json"), JsonSerializer.Serialize(new { rootPath, declared, bound, embeddedDeclared, embeddedBound, alreadyCanonical, allBound, outsideFrozenPatch = outside, methods = records, namedCalls, scope = "Read-only own C# source declaration/parameter-symbol inventory; no product writes or Microsoft method-body reads. Compilation is a local binding aid, not a product build or full override certification." }, new JsonSerializerOptions { WriteIndented = true }));
return allBound ? 0 : 1;

void Inspect(string path, string text, bool embedded)
{
    var tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview), path);
    var projectDirectory = Path.GetDirectoryName(Path.Combine(rootPath, path.Split('#')[0]));
    string? project = null;
    while (projectDirectory is not null && projectDirectory.StartsWith(rootPath, StringComparison.Ordinal))
    {
        project = Directory.GetFiles(projectDirectory, "*.csproj").SingleOrDefault();
        if (project is not null) break;
        projectDirectory = Path.GetDirectoryName(projectDirectory);
    }
    var usings = project is null ? [] : XDocument.Load(project).Descendants("Using").Select(element => (string?)element.Attribute("Include")).Where(value => value is not null).Select(value => "global using " + value + ";").ToArray();
    var usingTree = CSharpSyntaxTree.ParseText(string.Join("\n", usings), new CSharpParseOptions(LanguageVersion.Preview));
    var compilation = CSharpCompilation.Create("ReadOnlyHookInventory", [tree, usingTree], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    var model = compilation.GetSemanticModel(tree);
    foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
    {
        if (method.Identifier.ValueText != "OnPropertyChanged" || method.ParameterList.Parameters.Count != 1) continue;
        var parameter = method.ParameterList.Parameters[0];
        if (model.GetDeclaredSymbol(parameter) is not IParameterSymbol symbol || symbol.Type.ToDisplayString() != "System.Windows.DependencyPropertyChangedEventArgs") continue;
        var name = parameter.Identifier.ValueText;
        var identifiers = method.DescendantNodes().OfType<IdentifierNameSyntax>().Where(value => value.Identifier.ValueText == name).ToArray();
        var boundUses = identifiers.Count(value => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(value).Symbol, symbol));
        var valid = identifiers.Length == boundUses;
        allBound &= valid;
        var owner = model.GetDeclaredSymbol(method)?.ContainingType.ToDisplayString();
        var file = path.Split('#')[0];
        if (name == "args")
        {
            if (embedded) { ++embeddedDeclared; embeddedBound += boundUses; }
            else { ++declared; bound += boundUses; }
            if (!patchPaths.Contains(file)) outside.Add(file);
        }
        else if (name == "e") ++alreadyCanonical;
        records.Add(new { path, line = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1, owner, parameter = name, type = symbol.Type.ToDisplayString(), modifiers = method.Modifiers.ToFullString().Trim(), boundUses, allUsesBound = valid, preexistingEIdentifiers = method.DescendantNodes().OfType<IdentifierNameSyntax>().Count(value => value.Identifier.ValueText == "e"), nameOfUses = identifiers.Count(value => value.Parent is ArgumentSyntax argument && argument.Parent?.Parent is InvocationExpressionSyntax call && call.Expression.ToString() == "nameof"), sourceSha256 = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))) });
    }
    foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
        var name = call.Expression switch { MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText, IdentifierNameSyntax identifier => identifier.Identifier.ValueText, _ => "" };
        if (name != "OnPropertyChanged" || !call.ArgumentList.Arguments.Any(argument => argument.NameColon is not null)) continue;
        var symbol = model.GetSymbolInfo(call).Symbol as IMethodSymbol;
        namedCalls.Add(new { path, line = call.GetLocation().GetLineSpan().StartLinePosition.Line + 1, expression = call.ToString(), target = symbol?.ToDisplayString(), parameterNames = symbol?.Parameters.Select(parameter => parameter.Name).ToArray(), parameterTypes = symbol?.Parameters.Select(parameter => parameter.Type.ToDisplayString()).ToArray() });
    }
}
