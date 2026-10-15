using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var root = Path.GetFullPath(args[0]);
var runtime = Path.GetFullPath(args[1]);
var output = args[2];
var referenceDirectory = args[3];
var referencePaths = Directory.GetFiles(referenceDirectory, "*.dll").Where(path => Path.GetFileName(path) != "WindowsBase.dll")
    .Concat(Directory.GetFiles(runtime, "*.dll").Where(path => Path.GetFileName(path) is "PresentationFramework.dll" or "PresentationCore.dll" or "RPF.WindowsBase.dll" or "RPF.Core.dll" or "System.Xaml.dll"))
    .ToArray();
var references = referencePaths.Select(path => MetadataReference.CreateFromFile(path)).ToArray();
var declarations = new List<object>();
var ignoredAddCalls = new List<object>();
var unresolvedAddCalls = new List<object>();
var sources = new SortedDictionary<string, string>(StringComparer.Ordinal);
foreach (var relativeProject in args[4..])
{
    var project = Path.GetFullPath(Path.Combine(root, relativeProject));
    var directory = Path.GetDirectoryName(project)!;
    var configuration = XDocument.Load(project);
    var paths = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)
        .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(component => component is "obj" or "bin"))
        .Where(path => !Path.GetFileName(path).EndsWith(".g.cs", StringComparison.Ordinal))
        .Where(path => !HasNestedProject(directory, Path.GetDirectoryName(path)!)).ToArray();
    var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["TRACE", "RELEASE", "NET", "NET10_0", "NET10_0_OR_GREATER", "NET9_0_OR_GREATER", "NET8_0_OR_GREATER"]);
    var trees = paths.Select(path =>
    {
        sources[path] = Hash(path);
        return CSharpSyntaxTree.ParseText(File.ReadAllText(path), parseOptions, path);
    }).ToList();
    var usings = new[] { "System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http", "System.Threading", "System.Threading.Tasks" }
        .Select(name => "global using " + name + ";").ToList();
    foreach (var item in configuration.Descendants("Using"))
    {
        var name = item.Attribute("Include")?.Value;
        if (name is null) continue;
        var alias = item.Attribute("Alias")?.Value;
        usings.Add("global using " + (alias is null ? "" : alias + " = ") + name + ";");
    }

    trees.Add(CSharpSyntaxTree.ParseText(string.Join(Environment.NewLine, usings.Distinct()), parseOptions));
    var compilation = CSharpCompilation.Create("CollectionCallerSemanticAudit", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    foreach (var tree in trees.Where(tree => tree.FilePath.Length != 0))
    {
        var model = compilation.GetSemanticModel(tree);
        foreach (var statement in tree.GetRoot().DescendantNodes().OfType<ExpressionStatementSyntax>())
        {
            if (statement.Expression is not InvocationExpressionSyntax invocation || invocation.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Add" }) continue;
            var location = statement.Expression.GetLocation().GetLineSpan().StartLinePosition;
            if (model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            {
                unresolvedAddCalls.Add(new { path = tree.FilePath, line = location.Line + 1, column = location.Character + 1, expression = invocation.ToString() });
                continue;
            }

            var description = new { path = tree.FilePath, line = location.Line + 1, column = location.Character + 1, expression = invocation.ToString(), declaringType = method.ContainingType.ToDisplayString(), returnType = method.ReturnType.ToDisplayString() };
            declarations.Add(description);
            if (method.ContainingType.ToDisplayString() == "System.Windows.Controls.UIElementCollection" && method.ReturnType.SpecialType == SpecialType.System_Int32)
                ignoredAddCalls.Add(description);
        }
    }
}

File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "Read-only Roslyn semantic binding of explicitly selected repository projects, using current candidate metadata. Only standalone Add statements binding to System.Windows.Controls.UIElementCollection.Add returning Int32 are eligible. Missing unrelated project/package/generated symbols are retained as unresolved calls and never edited. No Microsoft implementation bodies read, emit or target execution.",
    root, runtime, projects = args[4..], referenceInputs = referencePaths.ToDictionary(path => path, Hash), sources,
    ignoredAddCalls, otherBoundAddCalls = declarations.Except(ignoredAddCalls), unresolvedAddCalls,
}, new JsonSerializerOptions { WriteIndented = true }));

static bool HasNestedProject(string projectDirectory, string directory)
{
    for (var current = directory; !string.Equals(current, projectDirectory, StringComparison.Ordinal); current = Path.GetDirectoryName(current)!)
        if (Directory.GetFiles(current, "*.csproj").Length != 0) return true;
    return false;
}

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
