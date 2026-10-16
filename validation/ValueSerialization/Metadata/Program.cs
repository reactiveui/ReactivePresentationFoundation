using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

if (args is not [var reference, var core, var candidate, var output]) throw new ArgumentException("Use REFERENCE CORE CANDIDATE NEW-REPORT.");
var snapshots = new List<object>();
foreach (var (name, primary) in new[] { ("reference", reference), ("candidate", candidate) })
{
    var paths = Directory.GetFiles(primary, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).Concat(Directory.GetFiles(reference, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension).Select(group => group.First()).ToArray();
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var family = new[] { "System.Xaml", "WindowsBase", "PresentationCore", "PresentationFramework", "System.ObjectModel", "System.ComponentModel.TypeConverter", "System.ComponentModel", "System.Runtime" }.Select(value => context.LoadFromAssemblyName(value)).ToArray();
    var names = new[] { "System.Windows.Markup.ValueSerializer", "System.Windows.Markup.IValueSerializerContext", "System.Windows.Markup.ValueSerializerAttribute", "System.Windows.Markup.DateTimeValueSerializer", "System.Windows.Markup.IXamlTypeResolver", "System.Xaml.INamespacePrefixLookup", "System.Xaml.IXamlNamespaceResolver", "System.Xaml.IXamlSchemaContextProvider", "System.ComponentModel.ITypeDescriptorContext", "System.Windows.Markup.TypeExtension", "System.Windows.Markup.XamlReader", "System.Windows.Markup.XamlWriter" };
    var nullable = new NullabilityInfoContext();
    var types = names.Select(typeName =>
    {
        var type = family.Select(assembly => assembly.GetType(typeName, false)).FirstOrDefault(value => value is not null);
        if (type is null) return (object)new { name = typeName, absent = true };
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var methods = type.GetConstructors(declared).Cast<MethodBase>().Concat(type.GetMethods(declared)).Where(Visible).OrderBy(value => value.Name, StringComparer.Ordinal).ThenBy(value => value.ToString(), StringComparer.Ordinal).Select(value => new { name = value.Name, attributes = value.Attributes.ToString(), value.IsAbstract, value.IsVirtual, value.IsFinal, slot = !value.IsVirtual ? "nonvirtual" : (value.Attributes & MethodAttributes.NewSlot) != 0 ? "new" : "reuse", custom = Attributes(value.GetCustomAttributesData()), returns = value is MethodInfo method ? Parameter(method.ReturnParameter) : null, parameters = value.GetParameters().Select(Parameter).ToArray() }).ToArray();
        return new { name = typeName, assembly = type.Assembly.GetName().Name, attributes = type.Attributes.ToString(), type.IsAbstract, type.IsSealed, baseType = type.BaseType?.FullName, interfaces = type.GetInterfaces().Select(value => value.FullName).ToArray(), custom = Attributes(type.GetCustomAttributesData()), methods };
        object Parameter(ParameterInfo parameter) => new { parameter.Name, type = parameter.ParameterType.FullName, parameter.ParameterType.IsByRef, parameter.IsIn, parameter.IsOut, parameter.IsOptional, parameter.HasDefaultValue, attributes = parameter.Attributes.ToString(), read = nullable.Create(parameter).ReadState.ToString(), write = nullable.Create(parameter).WriteState.ToString(), nullable = Nullable(nullable.Create(parameter)), custom = Attributes(parameter.GetCustomAttributesData()), requiredModifiers = parameter.GetRequiredCustomModifiers().Select(value => value.FullName).ToArray(), optionalModifiers = parameter.GetOptionalCustomModifiers().Select(value => value.FullName).ToArray() };
    }).ToArray();
    var serializers = family.Take(4).SelectMany(assembly => assembly.GetExportedTypes()).Where(type => type.IsPublic && type.BaseType?.FullName == "System.Windows.Markup.ValueSerializer").OrderBy(type => type.FullName, StringComparer.Ordinal).Select(type => new { name = type.FullName, assembly = type.Assembly.GetName().Name, type.IsAbstract, type.IsSealed }).ToArray();
    snapshots.Add(new { name, types, serializers });
}
var xml = new[] { "System.Xaml", "WindowsBase", "PresentationCore", "PresentationFramework" }.SelectMany(name => XDocument.Load(Path.Combine(reference, name + ".xml")).Descendants("member")).Where(value => ((string?)value.Attribute("name")) is { } id && (id.StartsWith("T:System.Windows.Markup.ValueSerializer", StringComparison.Ordinal) || id.StartsWith("M:System.Windows.Markup.ValueSerializer.", StringComparison.Ordinal) || id.StartsWith("T:System.Windows.Markup.IValueSerializerContext", StringComparison.Ordinal) || id.StartsWith("M:System.Windows.Markup.IValueSerializerContext.", StringComparison.Ordinal) || id.StartsWith("T:System.Windows.Markup.DateTimeValueSerializer", StringComparison.Ordinal) || id.StartsWith("M:System.Windows.Markup.DateTimeValueSerializer.", StringComparison.Ordinal))).Select(value => value.ToString()).ToArray();
using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(stream, new { scope = "Pinned public reference declarations/XML and current replacement declarations only; no implementation bodies", snapshots, xml }, new JsonSerializerOptions { WriteIndented = true });
using var summary = JsonDocument.Parse(JsonSerializer.Serialize(snapshots));
foreach (var snapshot in summary.RootElement.EnumerateArray())
{
    Console.WriteLine(snapshot.GetProperty("name").GetString());
    foreach (var type in snapshot.GetProperty("types").EnumerateArray().Take(7))
    {
        Console.WriteLine(type.GetProperty("name").GetString() + (type.TryGetProperty("absent", out _) ? " ABSENT" : " in " + type.GetProperty("assembly").GetString()));
        if (type.TryGetProperty("methods", out var methods) && type.GetProperty("name").GetString() is "System.Windows.Markup.ValueSerializer" or "System.Windows.Markup.IValueSerializerContext") foreach (var method in methods.EnumerateArray()) Console.WriteLine("  " + method.GetProperty("attributes").GetString() + " " + method.GetProperty("name").GetString() + "(" + string.Join(", ", method.GetProperty("parameters").EnumerateArray().Select(value => value.GetProperty("type").GetString() + " " + value.GetProperty("Name").GetString())) + ")");
    }
    Console.WriteLine("public direct serializers=" + snapshot.GetProperty("serializers").GetArrayLength());
    foreach (var item in snapshot.GetProperty("serializers").EnumerateArray()) Console.WriteLine(item.GetProperty("assembly").GetString() + ":" + item.GetProperty("name").GetString());
}
static bool Visible(MethodBase value) => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly;
static object[] Attributes(IList<CustomAttributeData> values) => values.Select(value => new { type = value.AttributeType.FullName, arguments = value.ConstructorArguments.Select(argument => argument.ToString()).ToArray(), named = value.NamedArguments.Select(argument => argument.ToString()).ToArray() }).Cast<object>().ToArray();
static object Nullable(NullabilityInfo value) => new { read = value.ReadState.ToString(), write = value.WriteState.ToString(), element = value.ElementType is { } element ? Nullable(element) : null, generic = value.GenericTypeArguments.Select(Nullable).ToArray() };
