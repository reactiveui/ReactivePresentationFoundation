using System.Reflection;
using System.Text.Json;

if (args.Length != 3) throw new ArgumentException("Supply WPF references, core references and candidate product directories.");
var expected = Read(args[0]);
var actual = Read(args[2]);
if (!expected.SequenceEqual(actual)) throw new InvalidOperationException("Canonical equality parameter names or Rect readonly metadata differ.");
Console.WriteLine(JsonSerializer.Serialize(new { expected, actual, match = true }, new JsonSerializerOptions { WriteIndented = true }));

string[] Read(string directory)
{
    var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(args[0], "*.dll"))
        .Concat(Directory.GetFiles(args[1], "*.dll"))
        .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(group => group.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var result = new List<string>();
    foreach (var (owner, name) in new[]
    {
        ("WindowsBase", "System.Windows.Rect"),
        ("WindowsBase", "System.Windows.Media.Matrix"),
        ("PresentationCore", "System.Windows.Duration"),
        ("PresentationCore", "System.Windows.Media.Animation.RepeatBehavior"),
    })
    {
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(directory, owner + ".dll")));
        var type = assembly.GetType(name, throwOnError: true)!;
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == "Equals"))
        {
            result.Add(Describe(method));
        }

        if (name.EndsWith("RepeatBehavior", StringComparison.Ordinal))
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.Name is "op_Equality" or "op_Inequality"))
            {
                result.Add(Describe(method));
            }
        }

        if (name == "System.Windows.Rect")
        {
            var readonlyMethods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Count(method => IsReadonly(method.GetCustomAttributesData()));
            result.Add($"Rect public readonly methods={readonlyMethods}; readonly type={IsReadonly(type.GetCustomAttributesData())}");
            if (readonlyMethods != 0 || IsReadonly(type.GetCustomAttributesData()))
                throw new InvalidOperationException("Rect requires zero additional readonly attributes.");
        }
    }

    return result.Order(StringComparer.Ordinal).ToArray();
}

static string Describe(MethodInfo method) => method.DeclaringType!.FullName + "." + method.Name + "("
    + string.Join(",", method.GetParameters().Select(parameter => parameter.ParameterType.FullName + " " + parameter.Name)) + ")";

static bool IsReadonly(IList<CustomAttributeData> attributes) =>
    attributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
