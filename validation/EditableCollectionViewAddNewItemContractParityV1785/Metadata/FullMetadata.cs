using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

internal static class FullMetadata
{
    public static void Run(string[] args)
    {
        if (args.Length != 3 || args[0] != "extract") throw new ArgumentException("Use extract <assembly-path> <full-type-name>");
        var path = Path.GetFullPath(args[1]);
        var desktop = Environment.GetEnvironmentVariable("OFFICIAL_DESKTOP_REF") ?? throw new ArgumentException("Set OFFICIAL_DESKTOP_REF to genuine ref/net10.0 directory.");
        var core = Environment.GetEnvironmentVariable("OFFICIAL_CORE_REF") ?? throw new ArgumentException("Set OFFICIAL_CORE_REF to genuine ref/net10.0 directory.");
        var directory = Path.GetDirectoryName(path)!;
        if (Path.GetFullPath(directory) != Path.GetFullPath(desktop))
        {
            foreach (var assembly in new[] { "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp" })
                if (!File.Exists(Path.Combine(directory, assembly + ".dll")))
                    throw new FileNotFoundException("Physical candidate closure required; official-desktop fallback forbidden", assembly);
        }
        var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var type = context.LoadFromAssemblyPath(path).GetType(args[2], true)!;
        var nullable = new NullabilityInfoContext();
        const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
        object Nullability(NullabilityInfo n) => new { read = n.ReadState.ToString(), write = n.WriteState.ToString(), element = n.ElementType is null ? null : Nullability(n.ElementType), arguments = n.GenericTypeArguments.Select(Nullability).ToArray() };
        object Argument(CustomAttributeTypedArgument a) => new { type = a.ArgumentType.FullName, value = a.Value is IEnumerable<CustomAttributeTypedArgument> array ? (object)array.Select(Argument).ToArray() : a.Value is Type t ? t.FullName : a.Value };
        object[] Attributes(IEnumerable<CustomAttributeData> data) => data.OrderBy(a => a.AttributeType.FullName, StringComparer.Ordinal).ThenBy(a => a.ToString(), StringComparer.Ordinal).Select(a => (object)new { type = a.AttributeType.FullName, constructor = a.Constructor.ToString(), arguments = a.ConstructorArguments.Select(Argument).ToArray(), named = a.NamedArguments.OrderBy(n => n.MemberName, StringComparer.Ordinal).Select(n => new { n.MemberName, n.IsField, value = Argument(n.TypedValue) }).ToArray() }).ToArray();
        string TypeName(Type t) => t.IsGenericParameter ? (t.DeclaringMethod is null ? "!" : "!!") + t.GenericParameterPosition + ":" + t.Name : t.IsByRef ? TypeName(t.GetElementType()!) + "&" : t.IsPointer ? TypeName(t.GetElementType()!) + "*" : t.IsArray ? TypeName(t.GetElementType()!) + "[" + new string(',', t.GetArrayRank() - 1) + "]" : t.IsGenericType ? t.GetGenericTypeDefinition().FullName + "[" + string.Join(",", t.GetGenericArguments().Select(TypeName)) + "]" : t.FullName ?? t.Name;
        object Parameter(ParameterInfo p) => new { p.Name, p.Position, type = TypeName(p.ParameterType), flags = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), nullability = Nullability(nullable.Create(p)), attributes = Attributes(p.GetCustomAttributesData()) };
        object Generic(Type t) => new { t.Name, t.GenericParameterPosition, flags = t.GenericParameterAttributes.ToString(), constraints = t.GetGenericParameterConstraints().Select(TypeName).Order(StringComparer.Ordinal).ToArray(), attributes = Attributes(t.GetCustomAttributesData()) };
        // MetadataLoadContext does not support GetBaseDefinition. Preserve declared
        // slot metadata without claiming that it identifies the canonical base method.
        object Method(MethodBase m) => new { m.Name, flags = m.Attributes.ToString(), implementation = m.GetMethodImplementationFlags().ToString(), convention = m.CallingConvention.ToString(), virtualSlot = new { isVirtual = m.IsVirtual, isNewSlot = (m.Attributes & MethodAttributes.NewSlot) != 0, isFinal = m.IsFinal, isAbstract = m.IsAbstract }, attributes = Attributes(m.GetCustomAttributesData()), generics = m is MethodInfo genericMethod ? genericMethod.GetGenericArguments().Select(Generic).ToArray() : Array.Empty<object>(), parameters = m.GetParameters().Select(Parameter).ToArray(), returns = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null };
        var contract = new {
            name = type.FullName, assembly = type.Assembly.GetName().Name, flags = type.Attributes.ToString(), baseType = type.BaseType is null ? null : TypeName(type.BaseType), attributes = Attributes(type.GetCustomAttributesData()), generics = type.GetGenericArguments().Select(Generic).ToArray(), interfaces = type.GetInterfaces().Select(TypeName).Order(StringComparer.Ordinal).ToArray(),
            constructors = type.GetConstructors(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            methods = type.GetMethods(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(),
            fields = type.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => new { f.Name, type = TypeName(f.FieldType), flags = f.Attributes.ToString(), attributes = Attributes(f.GetCustomAttributesData()), requiredModifiers = f.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = f.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), constant = f.IsLiteral ? f.GetRawConstantValue()?.ToString() : null, nullability = Nullability(nullable.Create(f)) }).ToArray(),
            properties = type.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new { p.Name, type = TypeName(p.PropertyType), flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributesData()), requiredModifiers = p.GetRequiredCustomModifiers().Select(t => t.FullName).ToArray(), optionalModifiers = p.GetOptionalCustomModifiers().Select(t => t.FullName).ToArray(), accessors = p.GetAccessors(true).Where(Visible).OrderBy(m => m.Name, StringComparer.Ordinal).Select(Method).ToArray(), indexes = p.GetIndexParameters().Select(Parameter).ToArray(), nullability = Nullability(nullable.Create(p)) }).ToArray(),
            events = type.GetEvents(flags).Where(e => new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Any(m => m is not null && Visible(m))).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e => new { e.Name, type = e.EventHandlerType is null ? null : TypeName(e.EventHandlerType), flags = e.Attributes.ToString(), attributes = Attributes(e.GetCustomAttributesData()), accessors = new[] { e.GetAddMethod(true), e.GetRemoveMethod(true), e.GetRaiseMethod(true) }.Where(m => m is not null && Visible(m)).Select(m => Method(m!)).ToArray() }).ToArray(),
            nestedTypes = type.GetNestedTypes(flags).Where(t => t.IsNestedPublic || t.IsNestedFamily || t.IsNestedFamORAssem).OrderBy(t => t.FullName, StringComparer.Ordinal).Select(t => new { name = t.FullName, flags = t.Attributes.ToString(), baseType = t.BaseType is null ? null : TypeName(t.BaseType), attributes = Attributes(t.GetCustomAttributesData()) }).ToArray()
        };
        Console.WriteLine(JsonSerializer.Serialize(new { source = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = type.Module.ModuleVersionId, extractionLimitations = new[] { "Canonical base-definition identity is unavailable: MetadataLoadContext does not support MethodInfo.GetBaseDefinition. Declared virtual/newslot/final/abstract flags are retained in the contract." }, contract }, new JsonSerializerOptions { WriteIndented = true }));
    }

}
