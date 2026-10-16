using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

internal static partial class Program
{
    static int Main(string[] args)
    {
        if (args[0] == "proof") return DeclarationProof.Run(args[1]);
        if (args[0] == "compare")
        {
            using var reference = JsonDocument.Parse(File.ReadAllText(args[1]));
            using var candidate = JsonDocument.Parse(File.ReadAllText(args[2]));
            bool equal = Normalize(reference.RootElement.GetProperty("contract").GetRawText()) == Normalize(candidate.RootElement.GetProperty("contract").GetRawText());
            Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, scope = "Complete selected public/protected declarations, constructor-aware attributes, effective recursive nullability, modifiers, names, flags and defaults. Only the physical RPF.WindowsBase owner identity is normalized to canonical WindowsBase; physical identities remain in the evidence." }));
            return equal ? 0 : 1;
        }
        _ = AssemblyLoadContext.Default.LoadFromAssemblyPath("/workspace/toolchains/dotnet/sdk/10.0.401/System.Reflection.MetadataLoadContext.dll");
        Read(args);
        return 0;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Read(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        var wpf = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
        var core = "/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0";
        var paths = new[] { path }.Concat(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.dll")).Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(x => x.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(path);
        var nullable = new NullabilityInfoContext();
        var types = new[] { "System.ComponentModel.IItemProperties", "System.ComponentModel.ICollectionViewLiveShaping" }.Select(name => assembly.GetType(name, true)!).ToArray();
        using var pe = new PEReader(File.OpenRead(path));
        var reader = pe.GetMetadataReader();
        var layouts = types.Select(type => { var def = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(def => reader.GetString(def.Namespace) + "." + reader.GetString(def.Name) == type.FullName); var layout = def.GetLayout(); return new { type = type.FullName, layout.IsDefault, layout.Size, layout.PackingSize }; }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { path, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), layouts, contract = types.Select(type => Describe(type, nullable)) }, new JsonSerializerOptions { WriteIndented = true }));
    }
    static object Describe(Type type, NullabilityInfoContext nullable) => new
    {
        name = type.FullName, assembly = "WindowsBase (owner identity normalized; physical identity retained above)", flags = type.Attributes.ToString(), baseType = type.BaseType?.AssemblyQualifiedName,
        interfaces = type.GetInterfaces().Select(x => x.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(type.GetCustomAttributesData()),
        constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(x => Callable(x, nullable)).ToArray(),
        methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(x => Callable(x, nullable)).ToArray(),
        properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => x.GetAccessors(true).Any(Visible)).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => new { x.Name, type = x.PropertyType.AssemblyQualifiedName, flags = x.Attributes.ToString(), nullable = Tree(nullable.Create(x)), attributes = Attributes(x.GetCustomAttributesData()), indices = x.GetIndexParameters().Select(p => Position(p, nullable)).ToArray(), getter = x.GetMethod is {} get ? Callable(get, nullable) : null, setter = x.SetMethod is {} set ? Callable(set, nullable) : null }).ToArray(),
        fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => x.IsPublic || x.IsFamily || x.IsFamilyOrAssembly).Select(x => new { x.Name, type = x.FieldType.AssemblyQualifiedName, flags = x.Attributes.ToString(), nullable = Tree(nullable.Create(x)), attributes = Attributes(x.GetCustomAttributesData()), constant = x.IsLiteral ? x.GetRawConstantValue() : null }).ToArray(),
        events = type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(x => new { x.Name, type = x.EventHandlerType?.AssemblyQualifiedName, attributes = Attributes(x.GetCustomAttributesData()) }).ToArray(),
    };
    [System.Text.RegularExpressions.GeneratedRegex(@"RPF\.WindowsBase, Version=[0-9.]+, Culture=neutral, PublicKeyToken=[a-z0-9]+") ]
    private static partial System.Text.RegularExpressions.Regex OwnerIdentity();
    static string Normalize(string value) => OwnerIdentity().Replace(value, "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
    static bool Visible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
    static object Callable(MethodBase method, NullabilityInfoContext nullable) => new { method.Name, flags = method.Attributes.ToString(), implementationFlags = method.GetMethodImplementationFlags().ToString(), attributes = Attributes(method.GetCustomAttributesData()), result = method is MethodInfo info ? Position(info.ReturnParameter, nullable) : null, parameters = method.GetParameters().Select(x => Position(x, nullable)).ToArray() };
    static object Position(ParameterInfo p, NullabilityInfoContext nullable) => new { p.Position, p.Name, type = p.ParameterType.AssemblyQualifiedName, flags = p.Attributes.ToString(), p.IsIn, p.IsOut, p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullable = Tree(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(x => x.AssemblyQualifiedName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(x => x.AssemblyQualifiedName).ToArray() };
    static object Tree(NullabilityInfo info) => new { type = info.Type.AssemblyQualifiedName, read = info.ReadState.ToString(), write = info.WriteState.ToString(), element = info.ElementType is {} element ? Tree(element) : null, generic = info.GenericTypeArguments.Select(Tree).ToArray() };
    static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(x => new { type = x.AttributeType.AssemblyQualifiedName, constructor = x.Constructor.ToString(), arguments = x.ConstructorArguments.Select(Argument).ToArray(), namedArguments = x.NamedArguments.Select(a => new { a.MemberName, a.IsField, value = Argument(a.TypedValue) }).ToArray() }).Cast<object>().ToArray();
    static object Argument(CustomAttributeTypedArgument arg) => new { type = arg.ArgumentType.AssemblyQualifiedName, value = arg.Value is IEnumerable<CustomAttributeTypedArgument> sequence ? sequence.Select(Argument).ToArray() : arg.Value is Type type ? (object?)type.AssemblyQualifiedName : arg.Value };
}
