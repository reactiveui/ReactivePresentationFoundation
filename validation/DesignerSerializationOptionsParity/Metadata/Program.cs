using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    static int Main(string[] args)
    {
        if (args[0] == "declaration")
        {
            using var pe = new PEReader(File.OpenRead(args[1]));
            var reader = pe.GetMetadataReader();
            var definition = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(type => reader.GetString(type.Namespace) == "System.Windows.Markup" && reader.GetString(type.Name) == "DesignerSerializationOptions");
            using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(args[2]));
            var pdb = provider.GetMetadataReader();
            var documents = pdb.Documents.Where(handle => pdb.GetString(pdb.GetDocument(handle).Name).EndsWith("/DesignerSerializationOptions.cs", StringComparison.Ordinal)).ToHashSet();
            var points = pdb.MethodDebugInformation.Select(pdb.GetMethodDebugInformation).Sum(method => method.GetSequencePoints().Count(point => !point.IsHidden && documents.Contains(point.Document.IsNil ? method.Document : point.Document)));
            var methods = definition.GetMethods().Count;
            Console.WriteLine(JsonSerializer.Serialize(new { assembly = Path.GetFullPath(args[1]), pdb = Path.GetFullPath(args[2]), assemblySha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[1]))), pdbSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[2]))), mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid), methods, sequencePoints = points, coverage = methods == 0 && points == 0 ? "N/A declaration-only" : "FAIL" }, new JsonSerializerOptions { WriteIndented = true }));
            return methods == 0 && points == 0 ? 0 : 1;
        }
        if (args[0] == "compare")
        {
            using var reference = JsonDocument.Parse(File.ReadAllText(args[1]));
            using var candidate = JsonDocument.Parse(File.ReadAllText(args[2]));
            var candidateContract = candidate.RootElement.GetProperty("contract").GetRawText();
            var candidateIdentity = candidate.RootElement.GetProperty("contract")[0].GetProperty("assembly").GetString()!;
            var canonicalIdentity = reference.RootElement.GetProperty("contract")[0].GetProperty("assembly").GetString()!;
            candidateContract = candidateContract.Replace(candidateIdentity, canonicalIdentity, StringComparison.Ordinal);
            bool equal = reference.RootElement.GetProperty("contract").GetRawText() == candidateContract;
            Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, scope = "Complete selected public/protected declarations, constructor-aware attributes, effective recursive nullability, modifiers, names, flags and defaults. ClassLayout is separately reported: reference size 1 is a ref placeholder, candidate retains production storage." }));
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
        var paths = new[] { path }.Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(x => x.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(path);
        var nullable = new NullabilityInfoContext();
        var types = new[] { "System.Windows.Markup.DesignerSerializationOptionsAttribute", "System.Windows.Markup.DesignerSerializationOptions" }.Select(name => assembly.GetType(name, true)!).ToArray();
        using var pe = new PEReader(File.OpenRead(path));
        var reader = pe.GetMetadataReader();
        var layouts = types.Select(type => { var def = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(def => reader.GetString(def.Namespace) + "." + reader.GetString(def.Name) == type.FullName); var layout = def.GetLayout(); return new { type = type.FullName, layout.IsDefault, layout.Size, layout.PackingSize }; }).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new { path, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), layouts, contract = types.Select(type => Describe(type, nullable)) }, new JsonSerializerOptions { WriteIndented = true }));
    }
    static object Describe(Type type, NullabilityInfoContext nullable) => new
    {
        name = type.FullName, assembly = type.Assembly.FullName, flags = type.Attributes.ToString(), baseType = type.BaseType?.AssemblyQualifiedName,
        interfaces = type.GetInterfaces().Select(x => x.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(type.GetCustomAttributesData()),
        constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(x => Callable(x, nullable)).ToArray(),
        methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(Visible).OrderBy(x => x.ToString(), StringComparer.Ordinal).Select(x => Callable(x, nullable)).ToArray(),
        properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => x.GetAccessors(true).Any(Visible)).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => new { x.Name, type = x.PropertyType.AssemblyQualifiedName, flags = x.Attributes.ToString(), nullable = Tree(nullable.Create(x)), attributes = Attributes(x.GetCustomAttributesData()), indices = x.GetIndexParameters().Select(p => Position(p, nullable)).ToArray(), getter = x.GetMethod is {} get ? Callable(get, nullable) : null, setter = x.SetMethod is {} set ? Callable(set, nullable) : null }).ToArray(),
        fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(x => x.IsPublic || x.IsFamily || x.IsFamilyOrAssembly).Select(x => new { x.Name, type = x.FieldType.AssemblyQualifiedName, flags = x.Attributes.ToString(), nullable = Tree(nullable.Create(x)), attributes = Attributes(x.GetCustomAttributesData()), constant = x.IsLiteral ? x.GetRawConstantValue() : null }).ToArray(),
        events = type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(x => new { x.Name, type = x.EventHandlerType?.AssemblyQualifiedName, attributes = Attributes(x.GetCustomAttributesData()) }).ToArray(),
    };
    static bool Visible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
    static object Callable(MethodBase method, NullabilityInfoContext nullable) => new { method.Name, flags = method.Attributes.ToString(), implementationFlags = method.GetMethodImplementationFlags().ToString(), attributes = Attributes(method.GetCustomAttributesData()), result = method is MethodInfo info ? Position(info.ReturnParameter, nullable) : null, parameters = method.GetParameters().Select(x => Position(x, nullable)).ToArray() };
    static object Position(ParameterInfo p, NullabilityInfoContext nullable) => new { p.Position, p.Name, type = p.ParameterType.AssemblyQualifiedName, flags = p.Attributes.ToString(), p.IsIn, p.IsOut, p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, nullable = Tree(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(x => x.AssemblyQualifiedName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(x => x.AssemblyQualifiedName).ToArray() };
    static object Tree(NullabilityInfo info) => new { type = info.Type.AssemblyQualifiedName, read = info.ReadState.ToString(), write = info.WriteState.ToString(), element = info.ElementType is {} element ? Tree(element) : null, generic = info.GenericTypeArguments.Select(Tree).ToArray() };
    static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(x => new { type = x.AttributeType.AssemblyQualifiedName, constructor = x.Constructor.ToString(), arguments = x.ConstructorArguments.Select(Argument).ToArray(), namedArguments = x.NamedArguments.Select(a => new { a.MemberName, a.IsField, value = Argument(a.TypedValue) }).ToArray() }).Cast<object>().ToArray();
    static object Argument(CustomAttributeTypedArgument arg) => new { type = arg.ArgumentType.AssemblyQualifiedName, value = arg.Value is IEnumerable<CustomAttributeTypedArgument> sequence ? sequence.Select(Argument).ToArray() : arg.Value is Type type ? (object?)type.AssemblyQualifiedName : arg.Value };
}
