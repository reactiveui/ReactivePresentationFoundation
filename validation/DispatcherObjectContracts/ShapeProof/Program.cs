using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args[0] == "metadata")
{
    var rows = File.ReadAllLines(args[1]).Select(line => JsonNode.Parse(line)!.AsObject()).ToArray();
    if (rows.Length != 2) throw new InvalidDataException("Expected reference and candidate rows.");
    foreach (var row in rows)
    {
        row.Remove("snapshot");
        row.Remove("assembly");
        row.Remove("hierarchy");
    }

    var equal = JsonNode.DeepEquals(rows[0], rows[1]);
    Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, scope = "All captured DispatcherObject public/protected class/member/inherited metadata including raw attributes and recursive nullable positions, excluding intentional replacement assembly identity and separately reported descendant types." }));
    return equal ? 0 : 1;
}

var core = args.Length > 4 ? Path.GetFullPath(args[4]) : "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var projections = new List<string>();
foreach (var directory in args.Take(2))
{
    var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(group => group.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, "RPF.WindowsBase.dll"));
    if (assembly.GetName().Name != "RPF.WindowsBase") throw new InvalidOperationException("Own assemblies only.");
    var type = assembly.GetType("System.Windows.Threading.DispatcherObject", throwOnError: true)!;
    var nullable = new NullabilityInfoContext();
    var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).OrderBy(field => field.Name, StringComparer.Ordinal).Select(field => new { field.Name, type = field.FieldType.FullName, attributes = field.Attributes.ToString(), read = nullable.Create(field).ReadState.ToString(), write = nullable.Create(field).WriteState.ToString(), customAttributes = field.GetCustomAttributesData().Select(attribute => new { type = attribute.AttributeType.FullName, arguments = attribute.ConstructorArguments.Select(value => value.ToString()).ToArray(), namedArguments = attribute.NamedArguments.Select(value => value.ToString()).ToArray() }).ToArray() }).ToArray();
    projections.Add(JsonSerializer.Serialize(new { fields, type.StructLayoutAttribute?.Value, type.StructLayoutAttribute?.Pack, type.StructLayoutAttribute?.Size }));
}

var before = Bodies(args[2]);
var after = Bodies(args[3]);
var fieldsMatch = projections[0] == projections[1];
var bodiesMatch = before.SequenceEqual(after);
Console.WriteLine(JsonSerializer.Serialize(new { passed = fieldsMatch && bodiesMatch, fieldsMatch, before = JsonSerializer.Deserialize<object>(projections[0]), after = JsonSerializer.Deserialize<object>(projections[1]), bodiesMatch, ownBodyAndInitializerEntries = before.Length, scope = "Own DispatcherObject declared fields/nullable attributes/layout and normalized source execution/initializer tokens only. No Microsoft private metadata or bodies; not an IL equivalence claim." }, new JsonSerializerOptions { WriteIndented = true }));
return fieldsMatch && bodiesMatch ? 0 : 1;

static string[] Bodies(string path)
{
    var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path), new CSharpParseOptions(LanguageVersion.Preview)).GetRoot();
    if (root.ContainsDiagnostics) throw new InvalidDataException("Own template parse failure.");
    var type = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single(value => value.Identifier.Text == "DispatcherObject");
    return type.DescendantNodes().Select(node => node switch
    {
        BaseMethodDeclarationSyntax method => (SyntaxNode?)method.Body ?? method.ExpressionBody?.Expression,
        AccessorDeclarationSyntax accessor => (SyntaxNode?)accessor.Body ?? accessor.ExpressionBody?.Expression,
        PropertyDeclarationSyntax property => property.ExpressionBody?.Expression,
        EqualsValueClauseSyntax initializer => initializer.Value,
        _ => null,
    }).Where(value => value is not null).Select(value => string.Join("|", value!.DescendantTokens(descendIntoTrivia: false).Select(token => token.RawKind + ":" + token.Text))).ToArray();
}
