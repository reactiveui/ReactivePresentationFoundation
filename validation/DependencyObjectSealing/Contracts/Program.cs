using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args is not [var wpf, var framework, var before, var after, var oldSource, var newSource, var output])
    throw new ArgumentException("Use WPF-REF FRAMEWORK-REF BEFORE-PRODUCTS AFTER-PRODUCTS OLD-SOURCE NEW-SOURCE NEW-OUTPUT.");
using var expectedContext = Context(wpf, framework, [Path.Combine(wpf, "WindowsBase.dll")]);
using var beforeContext = Context(wpf, framework, Products(before));
using var afterContext = Context(wpf, framework, Products(after));
var expectedType = expectedContext.LoadFromAssemblyPath(Path.Combine(wpf, "WindowsBase.dll")).GetType("System.Windows.DependencyObject", true)!;
var beforeType = beforeContext.LoadFromAssemblyPath(Path.Combine(before, "RPF.WindowsBase.dll")).GetType(expectedType.FullName!, true)!;
var afterType = afterContext.LoadFromAssemblyPath(Path.Combine(after, "RPF.WindowsBase.dll")).GetType(expectedType.FullName!, true)!;
var expected = Shape(expectedType);
var actual = Shape(afterType);
var declarationMatches = JsonSerializer.Serialize(expected) == JsonSerializer.Serialize(actual);
var previousFields = Fields(beforeType);
var currentFields = Fields(afterType);
var fieldsUnchanged = previousFields.SequenceEqual(currentFields);
var previousBodies = Bodies(oldSource);
var currentBodies = Bodies(newSource);
var bodiesUnchanged = previousBodies.SequenceEqual(currentBodies);
var previousFreezableBodies = Bodies(Path.Combine(Path.GetDirectoryName(oldSource)!, "Freezable.cs"));
var currentFreezableBodies = Bodies(Path.Combine(Path.GetDirectoryName(newSource)!, "Freezable.cs"));
var freezableBodiesUnchanged = previousFreezableBodies.SequenceEqual(currentFreezableBodies);
var missingBefore = beforeType.GetProperty("IsSealed", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) is null;
var matches = declarationMatches && fieldsUnchanged && bodiesUnchanged && freezableBodiesUnchanged && missingBefore;
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "Public-reference declaration only; no Microsoft bodies read. Existing RPF body tokens and instance fields compared independently of the added property.",
    reference = Guard(Path.Combine(wpf, "WindowsBase.dll")),
    beforeProduct = Guard(Path.Combine(before, "RPF.WindowsBase.dll")),
    afterProduct = Guard(Path.Combine(after, "RPF.WindowsBase.dll")),
    beforeSource = Guard(oldSource),
    afterSource = Guard(newSource),
    expected, actual, declarationMatches, missingBefore, previousFields, currentFields, fieldsUnchanged,
    previousBodyCount = previousBodies.Length, currentBodyCount = currentBodies.Length, bodiesUnchanged,
    previousFreezableBodyCount = previousFreezableBodies.Length, currentFreezableBodyCount = currentFreezableBodies.Length, freezableBodiesUnchanged, matches,
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Canonical sealing declaration / existing fields and bodies: " + matches);
return matches ? 0 : 1;

static object Shape(Type type)
{
    var property = type.GetProperty("IsSealed", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) ?? throw new MissingMemberException(type.FullName, "IsSealed");
    var getter = property.GetMethod!;
    return new { property.Name, type = property.PropertyType.FullName, property.CanRead, property.CanWrite, flags = getter.Attributes.ToString(), getterName = getter.Name, returnType = getter.ReturnType.FullName, parameters = getter.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName }).ToArray() };
}

static string[] Fields(Type type) => type.GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
    .Select(field => field.Name + ":" + field.FieldType.FullName + ":" + field.Attributes).Order().ToArray();

static string[] Bodies(string path) => CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot().DescendantNodes()
    .Where(node => node is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or EqualsValueClauseSyntax || node is PropertyDeclarationSyntax { ExpressionBody: not null } property && property.Identifier.ValueText is not ("IsSealed" or "IsSealedCore"))
    .Select(node => node switch
    {
        BaseMethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody,
        AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody,
        PropertyDeclarationSyntax property => property.ExpressionBody,
        _ => node,
    })
    .Where(node => node is not null)
    .Select(node => string.Join("|", node!.DescendantTokens().Select(token => token.RawKind + ":" + token.Text))).ToArray();

static IEnumerable<string> Products(string directory) => new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Select(name => Path.Combine(directory, name + ".dll"));

static MetadataLoadContext Context(string wpf, string framework, IEnumerable<string> primary)
{
    var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var path in primary.Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(framework, "*.dll"))) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
}

static object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), bytes = new FileInfo(path).Length };
