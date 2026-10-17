using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var reference, var core, var candidate, var output])
    throw new ArgumentException("Use PUBLIC_DESKTOP_10.0.13_REF CORE_REF CANDIDATE_DIRECTORY NEW_JSON");
if (File.Exists(output)) throw new IOException("Output must be new.");
using var expected = Context(reference, core);
using var actual = Context(candidate, core, reference);
var expectedAssembly = expected.LoadFromAssemblyPath(Path.Combine(reference, "PresentationFramework.dll"));
var actualAssembly = actual.LoadFromAssemblyPath(Path.Combine(candidate, "PresentationFramework.dll"));
var names = new[] { "GetBinding", "IsDataBound" };
var xmlPath = Path.Combine(reference, "PresentationFramework.xml");
var xml = XDocument.Load(xmlPath);
var rows = names.Select(name =>
{
    var member = $"M:System.Windows.Data.BindingOperations.{name}(System.Windows.DependencyObject,System.Windows.DependencyProperty)";
    if (!xml.Descendants("member").Any(item => (string?)item.Attribute("name") == member))
        throw new InvalidOperationException("Missing public XML member: " + member);
    var e = Shape(expectedAssembly, name);
    var a = Shape(actualAssembly, name);
    return new { name, member, expected = e, actual = a, equal = e == a };
}).ToArray();
var passed = rows.All(row => row.equal);
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "Public XML and PE name/flag/parameter signatures; raw type owners separately reported (existing WindowsBase to RPF.WindowsBase facade split); no Microsoft method bodies or native execution",
    passed,
    inputs = new[] { Guard(expectedAssembly.Location), Guard(actualAssembly.Location), Guard(xmlPath) },
    rawTypeOwners = new[] { expectedAssembly, actualAssembly }.Select(assembly => new
    {
        assembly = assembly.Location,
        methods = assembly.GetType("System.Windows.Data.BindingOperations", true)!
            .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => names.Contains(method.Name)).Select(method => new
            {
                method.Name,
                returns = Owner(method.ReturnType),
                parameters = method.GetParameters().Select(parameter => Owner(parameter.ParameterType)).ToArray(),
            }).ToArray(),
    }).ToArray(),
    methods = rows,
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return passed ? 0 : 1;

static string Shape(Assembly assembly, string name)
{
    var type = assembly.GetType("System.Windows.Data.BindingOperations", true)!;
    var method = type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Single(item => item.Name == name);
    return JsonSerializer.Serialize(new
    {
        type.FullName,
        typeFlags = type.Attributes.ToString(),
        method.Name,
        flags = method.Attributes.ToString(),
        callingConvention = method.CallingConvention.ToString(),
        implementation = method.GetMethodImplementationFlags().ToString(),
        returns = method.ReturnType.FullName,
        parameters = method.GetParameters().Select(item => new
        {
            item.Name,
            item.Position,
            type = item.ParameterType.FullName,
            flags = item.Attributes.ToString(),
            item.IsOptional,
            item.HasDefaultValue,
        }).ToArray(),
    });
}

static object Owner(Type type) => new { type.FullName, owner = type.Assembly.GetName().Name };
static object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) };
static MetadataLoadContext Context(params string[] directories)
{
    var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var directory in directories)
        foreach (var path in Directory.GetFiles(directory, "*.dll"))
            paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
}
