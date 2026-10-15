using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var wpf, var framework, var before, var after, var output]) throw new ArgumentException("Use WPF-REF FRAMEWORK-REF BEFORE-PRODUCTS AFTER-PRODUCTS NEW-OUTPUT.");
using var beforeContext = Context(wpf, framework, before);
using var afterContext = Context(wpf, framework, after);
using var canonicalContext = Context(wpf, framework, wpf);
var canonicalAssembly = canonicalContext.LoadFromAssemblyPath(Path.Combine(wpf, "WindowsBase.dll"));
var canonicalMethod = canonicalAssembly.GetType("System.Windows.DependencyObject", true)!.GetMethod("SetCurrentValue", BindingFlags.Public | BindingFlags.Instance)!;
var canonicalNullability = new NullabilityInfoContext();
var beforeAssembly = beforeContext.LoadFromAssemblyPath(Path.Combine(before, "RPF.WindowsBase.dll"));
var afterAssembly = afterContext.LoadFromAssemblyPath(Path.Combine(after, "RPF.WindowsBase.dll"));
var previous = Surface(beforeAssembly);
var current = Surface(afterAssembly);
var beforeType = beforeAssembly.GetType("System.Windows.DependencyObject", true)!;
var afterType = afterAssembly.GetType(beforeType.FullName!, true)!;
var previousFields = Fields(beforeType);
var currentFields = Fields(afterType);
var publicSurfaceUnchanged = previous.SequenceEqual(current);
var dependencyObjectFieldsUnchanged = previousFields.SequenceEqual(currentFields);
var success = publicSurfaceUnchanged && dependencyObjectFieldsUnchanged;
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new
{
    scope = "RPF public/protected declaration and recursive nullable metadata unchanged; DependencyObject instance fields unchanged. This compares pre-existing RPF API, without asserting all its declarations match WPF.",
    canonicalReference = Guard(Path.Combine(wpf, "WindowsBase.dll")),
    canonicalSetCurrentValue = new { declaration = canonicalMethod.ToString(), attributes = canonicalMethod.Attributes.ToString(), parameters = canonicalMethod.GetParameters().Select(parameter => new { parameter.Name, type = parameter.ParameterType.FullName, nullable = Nulls(canonicalNullability.Create(parameter)) }).ToArray() },
    beforeProduct = Guard(Path.Combine(before, "RPF.WindowsBase.dll")),
    afterProduct = Guard(Path.Combine(after, "RPF.WindowsBase.dll")),
    previousDeclarationCount = previous.Length, currentDeclarationCount = current.Length,
    publicSurfaceUnchanged, removed = previous.Except(current).ToArray(), added = current.Except(previous).ToArray(),
    previousFields, currentFields, dependencyObjectFieldsUnchanged, success,
}, new JsonSerializerOptions { WriteIndented = true }) + "\n");
Console.WriteLine("Existing public API/nullability and DependencyObject fields unchanged: " + success);
return success ? 0 : 1;

static string[] Surface(Assembly assembly)
{
    var result = new List<string>();
    var nullable = new NullabilityInfoContext();
    foreach (var type in assembly.GetExportedTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
    {
        result.Add("T:" + type.FullName + ":" + type.Attributes + ":" + type.BaseType?.FullName + ":" + string.Join(",", type.GetInterfaces().Select(item => item.FullName).Order()));
        foreach (var method in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).Where(Visible))
            result.Add(type.FullName + ":M:" + method + ":" + method.Attributes + ":" + string.Join(";", method.GetParameters().Prepend(method.ReturnParameter).Select(parameter => parameter.Name + "=" + Nulls(nullable.Create(parameter)))));
        foreach (var constructor in type.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).Where(Visible))
            result.Add(type.FullName + ":C:" + constructor + ":" + constructor.Attributes + ":" + string.Join(";", constructor.GetParameters().Select(parameter => parameter.Name + "=" + Nulls(nullable.Create(parameter)))));
        foreach (var field in type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly))
            result.Add(type.FullName + ":F:" + field.Name + ":" + field.FieldType.FullName + ":" + field.Attributes + ":" + Nulls(nullable.Create(field)));
    }

    return result.Order(StringComparer.Ordinal).ToArray();
}

static bool Visible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

static string Nulls(NullabilityInfo info) => info.Type.FullName + ":" + info.ReadState + "/" + info.WriteState + ":(" + string.Join(",", info.GenericTypeArguments.Select(Nulls)) + "):" + (info.ElementType is { } element ? Nulls(element) : string.Empty);

static string[] Fields(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(field => field.Name + ":" + field.FieldType.FullName + ":" + field.Attributes).Order().ToArray();

static MetadataLoadContext Context(string wpf, string framework, string products)
{
    var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    var runtime = Path.GetFullPath(Path.Combine(products, "..", "runtime"));
    var dependencyPaths = Directory.Exists(runtime) ? Directory.GetFiles(runtime, "*.dll") : [];
    foreach (var path in Directory.GetFiles(products, "*.dll").Concat(dependencyPaths).Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(framework, "*.dll"))) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
    return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
}

static object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), bytes = new FileInfo(path).Length };
