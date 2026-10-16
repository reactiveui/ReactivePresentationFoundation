using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

var oldDirectory = Path.GetFullPath(args[0]);
var newDirectory = Path.GetFullPath(args[1]);
var fallback = Path.GetFullPath(args[2]);
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var observations = new List<object>();
var passed = true;
foreach (var assemblyName in new[] { "RPF.WindowsBase", "PresentationCore", "PresentationFramework" })
{
    var before = Capture(oldDirectory, assemblyName);
    var after = Capture(newDirectory, assemblyName);
    var changed = before.Rows.Where(pair => !after.Rows.TryGetValue(pair.Key, out var value) || pair.Value != value).Select(pair => pair.Key).ToArray();
    var added = after.Rows.Keys.Except(before.Rows.Keys).ToArray();
    var parameterNamesOnly = before.Selected.Count == after.Selected.Count && before.Selected.All(pair => (pair.Value == "args" || pair.Value == "e") && after.Selected.GetValueOrDefault(pair.Key) == "e");
    var equal = changed.Length == 0 && added.Length == 0 && parameterNamesOnly;
    passed &= equal;
    observations.Add(new { assemblyName, passed = equal, declarations = before.Rows.Count, beforeDigest = Hash(string.Join("\n", before.Rows.Select(pair => pair.Key + "=" + pair.Value))), afterDigest = Hash(string.Join("\n", after.Rows.Select(pair => pair.Key + "=" + pair.Value))), changed, added, selectedBefore = before.Selected, selectedAfter = after.Selected, normalizedOnlySelectedParameterNames = true });
}
using var referenceContext = Context(desktop);
var reference = referenceContext.LoadFromAssemblyPath(Path.Combine(desktop, "WindowsBase.dll")).GetType("System.Windows.DependencyObject", true)!.GetMethod("OnPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
using var candidateContext = Context(newDirectory);
var canonical = candidateContext.LoadFromAssemblyPath(Path.Combine(newDirectory, "RPF.WindowsBase.dll")).GetType("System.Windows.DependencyObject", true)!.GetMethod("OnPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
var exactCanonicalBase = Method(reference, false) == Method(canonical, false);
passed &= exactCanonicalBase;
Console.WriteLine(JsonSerializer.Serialize(new { passed, exactCanonicalBase, referenceBase = Method(reference, false), candidateBase = Method(canonical, false), observations, scope = "All own WB/PC/PF type headers, field order/declarations/attributes/recursive NRT, and public/private method/constructor declarations/attributes/NRT/defaults/modifiers; allow only args-to-e on one-parameter canonical OnPropertyChanged slots. Exact genuine base contract separately compared. Microsoft reference public/protected declaration only; no Microsoft bodies. Own execution IL separately checked." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

Snapshot Capture(string directory, string name)
{
    using var context = Context(directory);
    var nullable = new NullabilityInfoContext();
    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, name + ".dll"));
    var rows = new SortedDictionary<string, string>(StringComparer.Ordinal);
    var selected = new SortedDictionary<string, string>(StringComparer.Ordinal);
    const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    foreach (var type in assembly.GetTypes())
    {
        var owner = type.FullName!;
        rows.Add("type:" + owner, type.Attributes + ":" + type.BaseType + ":" + string.Join(";", type.GetInterfaces().Select(value => value.ToString()).Order(StringComparer.Ordinal)) + ":" + Attributes(type.GetCustomAttributesData()));
        var order = 0;
        foreach (var field in type.GetFields(flags)) rows.Add("field:" + owner + "::" + field.Name, order++ + ":" + field.FieldType + ":" + field.Attributes + ":" + Modifiers(field.GetRequiredCustomModifiers(), field.GetOptionalCustomModifiers()) + ":" + Attributes(field.GetCustomAttributesData()) + ":" + State(nullable.Create(field)));
        foreach (var method in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags)))
        {
            var key = "method:" + owner + "::" + method;
            rows.Add(key, Method(method, true));
            if (Selected(method)) selected.Add(key, method.GetParameters()[0].Name!);
        }
    }
    return new(rows, selected);
}
MetadataLoadContext Context(string directory)
{
    var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(fallback, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(desktop, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(group => group.First());
    return new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
}
string Method(MethodBase method, bool normalize)
{
    var nullable = new NullabilityInfoContext();
    var returns = method is MethodInfo info ? Position(info.ReturnParameter, false) : "constructor";
    return method.Attributes + ":" + method.GetMethodImplementationFlags() + ":" + Attributes(method.GetCustomAttributesData()) + ":" + returns + ":" + string.Join(";", method.GetParameters().Select(parameter => Position(parameter, normalize && Selected(method))));
    string Position(ParameterInfo parameter, bool selected) => (selected ? "$CANONICAL_PARAMETER$" : parameter.Name) + ":" + parameter.ParameterType + ":" + parameter.Attributes + ":" + parameter.HasDefaultValue + ":" + (parameter.HasDefaultValue ? parameter.RawDefaultValue : "none") + ":" + Modifiers(parameter.GetRequiredCustomModifiers(), parameter.GetOptionalCustomModifiers()) + ":" + Attributes(parameter.GetCustomAttributesData()) + ":" + State(nullable.Create(parameter));
}
static bool Selected(MethodBase method) => method.Name == "OnPropertyChanged" && method.GetParameters() is [var parameter] && parameter.ParameterType.FullName == "System.Windows.DependencyPropertyChangedEventArgs";
static string Modifiers(Type[] required, Type[] optional) => string.Join(",", required.Select(type => type.ToString())) + "/" + string.Join(",", optional.Select(type => type.ToString()));
static string Attributes(IEnumerable<CustomAttributeData> attributes) => string.Join(";", attributes.Select(attribute => attribute.AttributeType.FullName + "(" + string.Join(",", attribute.ConstructorArguments.Select(AttributeValue)) + ")" + string.Join(",", attribute.NamedArguments.Select(value => value.MemberName + ":" + value.IsField + ":" + AttributeValue(value.TypedValue)))));
static string AttributeValue(CustomAttributeTypedArgument value) => value.ArgumentType.FullName + ":" + (value.Value is IEnumerable<CustomAttributeTypedArgument> values ? "[" + string.Join(",", values.Select(AttributeValue)) + "]" : value.Value?.ToString() ?? "null");
static string State(NullabilityInfo info) => info.ReadState + "/" + info.WriteState + (info.ElementType is null ? "" : "[" + State(info.ElementType) + "]") + "<" + string.Join(",", info.GenericTypeArguments.Select(State)) + ">";
static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
internal sealed record Snapshot(SortedDictionary<string, string> Rows, SortedDictionary<string, string> Selected);
