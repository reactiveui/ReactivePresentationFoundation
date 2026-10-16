using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

const string reference = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
const string core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var expected = Read(reference, "WindowsBase");
Console.WriteLine("Public metadata and XML only: Microsoft.WindowsDesktop.App.Ref 10.0.13. Explicit NullableContext(0) and Nullable(0) normalize to implicit oblivious metadata.");
foreach (var entry in expected) Console.WriteLine(entry);
var document = XDocument.Load(Path.Combine(reference, "WindowsBase.xml"));
foreach (var member in document.Descendants("member").Where(m => ((string?)m.Attribute("name")) is { } name && (name.Contains("DispatcherHooks", StringComparison.Ordinal) || name.Contains("DispatcherHookEvent", StringComparison.Ordinal) || name == "P:System.Windows.Threading.Dispatcher.Hooks"))) Console.WriteLine(member.ToString(SaveOptions.DisableFormatting));
Console.WriteLine("Reference SHA256: " + Hash(Path.Combine(reference, "WindowsBase.dll")));
if (args.Length == 0) return 0;
var actor = Path.GetFullPath(args[0]);
var actual = Read(actor, "RPF.WindowsBase");
foreach (var entry in actual.Except(expected)) Console.WriteLine("Unexpected: " + entry);
foreach (var entry in expected.Except(actual)) Console.WriteLine("Missing: " + entry);
Console.WriteLine(JsonSerializer.Serialize(new { reference = "10.0.13", exact = expected.SequenceEqual(actual), expectedCount = expected.Length, actualCount = actual.Length, productSha256 = Hash(Path.Combine(actor, "RPF.WindowsBase.dll")) }));
return expected.SequenceEqual(actual) ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static string[] Read(string directory, string assemblyName)
{
    var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, assemblyName + ".dll"));
    var result = new List<string>();
    foreach (var name in new[] { "DispatcherHooks", "DispatcherHookEventArgs", "DispatcherHookEventHandler" })
    {
        var type = assembly.GetType("System.Windows.Threading." + name, true)!;
        result.Add($"TYPE {type.FullName}; {type.Attributes}; base={type.BaseType?.FullName}; attrs={Attrs(type.GetCustomAttributesData())}");
        foreach (var ctor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)) result.Add("CTOR " + name + " " + Signature(ctor));
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) result.Add("METHOD " + name + " " + Signature(method));
        foreach (var item in type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)) result.Add($"EVENT {name} {item.Name} {item.EventHandlerType?.FullName}; attrs={Attrs(item.GetCustomAttributesData())}");
        foreach (var item in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            result.Add($"PROPERTY {name} {item.Name} {item.PropertyType.FullName}; attrs={Attrs(item.GetCustomAttributesData())}");
            result.Add($"NRT PROPERTY {name}.{item.Name}={new NullabilityInfoContext().Create(item).ReadState}");
        }
    }
    var hooks = assembly.GetType("System.Windows.Threading.Dispatcher", true)!.GetProperty("Hooks")!;
    result.Add("METHOD Dispatcher " + Signature(hooks.GetMethod!));
    result.Add($"PROPERTY Dispatcher Hooks {hooks.PropertyType.FullName}; attrs={Attrs(hooks.GetCustomAttributesData())}");
    result.Add($"NRT PROPERTY Dispatcher.Hooks={new NullabilityInfoContext().Create(hooks).ReadState}");
    return result.Order(StringComparer.Ordinal).ToArray();
}
static string Signature(MethodBase method) => $"{method.Attributes}; {(method is MethodInfo info ? info.ReturnType.FullName : "void")} {method.Name}({string.Join(",", method.GetParameters().Select(p => $"{p.ParameterType.FullName} {p.Name} {p.Attributes} [{Attrs(p.GetCustomAttributesData())}] nrt={new NullabilityInfoContext().Create(p).ReadState}"))}); attrs={Attrs(method.GetCustomAttributesData())}; return={(method is MethodInfo m ? Attrs(m.ReturnParameter.GetCustomAttributesData()) : "")}";
static string Attrs(IList<CustomAttributeData> attributes) => string.Join(";", attributes.Where(a => ((a.AttributeType.FullName != "System.Runtime.CompilerServices.NullableContextAttribute" && a.AttributeType.FullName != "System.Runtime.CompilerServices.NullableAttribute") || !Equals(a.ConstructorArguments[0].Value, (byte)0))).Select(a => a.AttributeType.FullName + "(" + string.Join(",", a.ConstructorArguments.Select(v => v.ToString())) + ")").Order(StringComparer.Ordinal));
