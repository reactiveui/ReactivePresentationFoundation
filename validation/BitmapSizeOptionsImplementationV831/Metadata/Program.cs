using System.Reflection;
using System.Text.Json;

if (args.Length > 0 && args[0] is "capture" or "compare" or "control") { FullMetadata.Run(args); return; }
if (args.Length != 4) throw new ArgumentException("Metadata actor.dll canonical.json desktop-ref-dir core-ref-dir");
var path = Path.GetFullPath(args[0]);
var paths = Directory.GetFiles(Path.GetDirectoryName(path)!, "*.dll").Concat(Directory.GetFiles(args[2], "*.dll")).Concat(Directory.GetFiles(args[3], "*.dll"))
    .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var assembly = context.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Windows.Media.Imaging.BitmapSizeOptions", true)!;
using var canonical = JsonDocument.Parse(File.ReadAllText(args[1]));
var expected = canonical.RootElement;
Require(expected.GetProperty("fullName").GetString() == type.FullName, "fullName");
Require(expected.GetProperty("assembly").GetString() == assembly.GetName().Name, "assembly");
Require(expected.GetProperty("metadataFlags").GetString() == type.Attributes.ToString(), "type flags");
Require(expected.GetProperty("baseType").GetString() == type.BaseType!.FullName, "base type");
Require(expected.GetProperty("accessibility").GetString() == "public" && type.IsPublic, "type accessibility");
Require(expected.GetProperty("abstract").GetBoolean() == type.IsAbstract && expected.GetProperty("sealed").GetBoolean() == type.IsSealed && expected.GetProperty("interface").GetBoolean() == type.IsInterface, "type shape");
Require(type.GetInterfaces().Length == expected.GetProperty("interfaces").GetArrayLength() && type.GetGenericArguments().Length == expected.GetProperty("genericParameters").GetArrayLength(), "interfaces/generics");
const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
var ctors = type.GetConstructors(flags & ~BindingFlags.Static);
Require(ctors.Length == 1 && ctors[0].IsPrivate && ctors[0].GetParameters().Length == 0, "private parameterless constructor");
var publicMembers = type.GetMembers(flags).Where(m => m is MethodInfo method && method.IsPublic || m is PropertyInfo property && property.GetAccessors().Any(a => a.IsPublic) || m is FieldInfo field && field.IsPublic || m is EventInfo ev && ev.AddMethod!.IsPublic || m is Type nested && nested.IsNestedPublic).ToArray();
var rows = expected.GetProperty("members").EnumerateArray().ToArray();
Require(rows.Length == 13 && publicMembers.Length == 13, "exact 13 public members");
foreach (var row in rows)
{
    var name = row.GetProperty("name").GetString()!;
    var kind = row.GetProperty("kind").GetString()!;
    var candidates = publicMembers.Where(m => m.Name == name && (kind == "method" ? m is MethodInfo : m is PropertyInfo)).ToArray();
    Require(candidates.Length == 1, "unique member " + name);
    var member = candidates[0];
    if (member is MethodInfo m)
    {
        Require(row.GetProperty("metadataFlags").GetString() == m.Attributes.ToString(), name + " flags");
        Require(row.GetProperty("accessibility").GetString() == "public" && m.IsPublic && row.GetProperty("static").GetBoolean() == m.IsStatic, name + " accessibility/static");
        Require(row.GetProperty("type").GetString() == Name(m.ReturnType), name + " return type");
        Require(m.GetGenericArguments().Length == row.GetProperty("genericParameters").GetArrayLength(), name + " generics");
        var parameters = m.GetParameters(); var expectedParameters = row.GetProperty("parameters").EnumerateArray().ToArray();
        Require(parameters.Length == expectedParameters.Length, name + " parameter count");
        for (var i = 0; i < parameters.Length; i++)
        {
            var p = parameters[i]; var e = expectedParameters[i];
            Require(e.GetProperty("name").GetString() == p.Name && e.GetProperty("type").GetString() == Name(p.ParameterType) && e.GetProperty("metadataFlags").GetString() == p.Attributes.ToString() && e.GetProperty("sequence").GetInt32() == p.Position + 1, name + " parameter");
            Require(!p.IsOptional && !p.HasDefaultValue && p.GetRequiredCustomModifiers().Length == 0 && p.GetOptionalCustomModifiers().Length == 0, name + " parameter modifiers/defaults");
        }
        Require(m.ReturnParameter.GetRequiredCustomModifiers().Length == 0 && m.ReturnParameter.GetOptionalCustomModifiers().Length == 0 && m.ReturnParameter.Attributes == ParameterAttributes.None, name + " return modifiers");
        var signature = $"public {(m.IsStatic ? "static" : "instance")} [none] Default[header=0x{(m.IsStatic ? "00" : "20")}] {Name(m.ReturnType)} [None] {name}({string.Join(", ", parameters.Select(p => $"{Name(p.ParameterType)} {p.Name} [{p.Attributes}]"))}) [required={parameters.Length}]";
        Require(row.GetProperty("signature").GetString() == signature && row.GetProperty("comparisonKey").GetString() == signature, name + " signature");
    }
    else if (member is PropertyInfo p)
    {
        Require(row.GetProperty("metadataFlags").GetString() == p.Attributes.ToString() && row.GetProperty("type").GetString() == Name(p.PropertyType), name + " property type/flags");
        Require(p.SetMethod is null && p.GetMethod is { IsPublic: true, IsStatic: false } && p.GetIndexParameters().Length == 0, name + " property accessors");
        var accessors = row.GetProperty("accessors").EnumerateArray().ToArray();
        Require(accessors.Length == 1 && accessors[0].GetProperty("operation").GetString() == "get" && accessors[0].GetProperty("methodName").GetString() == p.GetMethod!.Name && accessors[0].GetProperty("accessibility").GetString() == "public" && !accessors[0].GetProperty("static").GetBoolean(), name + " getter row");
        var signature = $"property {Name(p.PropertyType)} {name}() {{ get: public instance }}";
        Require(row.GetProperty("signature").GetString() == signature && row.GetProperty("comparisonKey").GetString() == signature && row.GetProperty("accessibility").GetString() == "public" && !row.GetProperty("static").GetBoolean() && row.GetProperty("parameters").GetArrayLength() == 0 && row.GetProperty("genericParameters").GetArrayLength() == 0, name + " property signature");
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, rows = rows.Length, assembly = path, type = type.FullName, constructor = "private .ctor()" }));

static string Name(Type t) => t.IsPrimitive || t.FullName == "System.Void" ? t.FullName! : (t.IsValueType ? "valuetype " : "class ") + t.FullName;
static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException("Metadata mismatch: " + message); }
