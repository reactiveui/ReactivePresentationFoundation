using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class FullMetadata
{
    public static void Run(string[] args)
    {
        if (args[0] == "compare")
        {
            var left = JsonNode.Parse(File.ReadAllText(args[1]))!["contract"]!;
            var right = JsonNode.Parse(File.ReadAllText(args[2]))!["contract"]!;
            var raw = JsonNode.DeepEquals(left, right);
            Normalize(left); Normalize(right);
            var semantic = JsonNode.DeepEquals(left, right);
            Console.WriteLine(JsonSerializer.Serialize(new { passed = semantic, rawEqual = raw, semanticEqual = semantic, scope = "All declared public/protected metadata; only NullableAttribute/NullableContextAttribute encoding normalized; effective nullability retained" }));
            Environment.ExitCode = semantic ? 0 : 1;
            return;
        }
        if (args[0] == "control")
        {
            var root = JsonNode.Parse(File.ReadAllText(args[1]))!;
            var controlContract = root["contract"]!;
            var method = controlContract["methods"]!.AsArray()[0]!;
            switch (args[3])
            {
                case "whitespace": break;
                case "protected": var extra = method.DeepClone(); extra["Name"] = "UnexpectedProtected"; extra["flags"] = "Family, HideBySig"; controlContract["methods"]!.AsArray().Add(extra); break;
                case "nullable": method["returns"]!["nullability"]!["read"] = "Nullable"; break;
                case "flags": method["implementation"] = "Runtime"; break;
                case "parameter": var parameterMethod = controlContract["methods"]!.AsArray().First(m => m!["parameters"]!.AsArray().Count > 0)!; parameterMethod["parameters"]![0]!["Name"] = "changedParameter"; break;
                case "return": method["returns"]!["type"] = "System.String"; break;
                default: throw new ArgumentException("Unknown control");
            }
            File.WriteAllText(args[2], root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return;
        }
        var path = Path.GetFullPath(args[1]);
        var desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
        var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
        var paths = Directory.GetFiles(Path.GetDirectoryName(path)!, "*.dll").Concat(Directory.GetFiles(desktop, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var type = context.LoadFromAssemblyPath(path).GetType("System.Windows.Media.Imaging.BitmapSizeOptions", true)!;
        var nullable = new NullabilityInfoContext();
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
        object Nullability(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Nullability(n.ElementType), arguments = n.GenericTypeArguments.Select(Nullability).ToArray() };
        object Argument(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.FullName, value = a.Value is IEnumerable<CustomAttributeTypedArgument> array ? (object)array.Select(Argument).ToArray() : a.Value is Type t ? t.FullName : a.Value };
        object[] Attributes(IEnumerable<CustomAttributeData> data) => data.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).ThenBy(a => a.ToString(), StringComparer.Ordinal).Select(a => (object)new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(Argument).ToArray(), named = a.NamedArguments.OrderBy(n => n.MemberName, StringComparer.Ordinal).Select(n => new { n.MemberName, n.IsField, value = Argument(n.TypedValue) }).ToArray() }).ToArray();
        object Parameter(ParameterInfo p) => new { p.Name, p.Position, type = p.ParameterType.FullName, flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), nullability = Nullability(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
        object Generic(Type t) => new { t.Name, t.GenericParameterPosition, flags = t.GenericParameterAttributes.ToString(), constraints = t.GetGenericParameterConstraints().Select(x => x.FullName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(t.GetCustomAttributesData()) };
        object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), convention = m.CallingConvention.ToString(), attributes = Attributes(m.GetCustomAttributesData()), generics = m is MethodInfo genericMethod ? genericMethod.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), parameters = m.GetParameters().Select(Parameter).ToArray(), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
        var contract = new {
            name = type.FullName, assembly = type.Assembly.GetName().Name, flags = type.Attributes.ToString(), baseType = type.BaseType?.FullName, attributes = Attributes(type.GetCustomAttributesData()), generics = type.GetGenericArguments().Select(Generic).ToArray(), interfaces = type.GetInterfaces().Select(t => t.FullName).Order(StringComparer.Ordinal).ToArray(),
            constructors = type.GetConstructors(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            methods = type.GetMethods(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            fields = type.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = f.FieldType.FullName, flags = f.Attributes.ToString(), attributes = Attributes(f.GetCustomAttributesData()), requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), constant = f.IsLiteral ? f.GetRawConstantValue()?.ToString() : null, nullability = Nullability(nullable.Create(f)) }).ToArray(),
            properties = type.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = p.PropertyType.FullName, flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), accessors = p.GetAccessors(true).Where(Visible).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method).ToArray(), indexes = p.GetIndexParameters().Select(Parameter).ToArray(), nullability = Nullability(nullable.Create(p)) }).ToArray(),
            events = type.GetEvents(flags).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Visible(m))).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType?.FullName, flags = e.Attributes.ToString(), attributes = Attributes(e.GetCustomAttributesData()), accessors = new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Where(m => m is not null && Visible(m)).Select(m => Method(m!)).ToArray() }).ToArray(),
            nestedTypes = type.GetNestedTypes(flags).Where(t => t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem).OrderBy(t => t.FullName, StringComparer.Ordinal).Select(t => new { name = t.FullName, flags = t.Attributes.ToString(), baseType = t.BaseType?.FullName, attributes = Attributes(t.GetCustomAttributesData()) }).ToArray()
        };
        Console.WriteLine(JsonSerializer.Serialize(new { source = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = type.Module.ModuleVersionId, contract }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Normalize(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            if (obj["attributes"] is JsonArray attributes)
                for (var i = attributes.Count - 1; i >= 0; i--)
                    if (attributes[i]?["type"]?.GetValue<string>() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute") attributes.RemoveAt(i);
            foreach (var pair in obj) if (pair.Value is not null) Normalize(pair.Value);
        }
        else if (node is JsonArray array) foreach (var child in array) if (child is not null) Normalize(child);
    }
}
