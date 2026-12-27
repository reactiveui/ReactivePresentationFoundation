using System.Reflection;
using System.Xml.Linq;

namespace ThemeDictionaryGenerator;

/// <summary>A resolved XAML property: the dependency property, if any, with its value type.</summary>
/// <param name="Owner">The type that declares the dependency property field, or the type of the CLR property.</param>
/// <param name="Name">The property name.</param>
/// <param name="ValueType">The type of the value.</param>
/// <param name="HasDp">Whether a dependency property field exists.</param>
/// <param name="Attached">Whether the property was named with an owner other than the element type.</param>
/// <param name="Clr">The CLR property, when there is one.</param>
internal sealed record PropertyRef(Type Owner, string Name, Type ValueType, bool HasDp, bool Attached, PropertyInfo? Clr)
{
    /// <summary>Gets the C# expression of the dependency property.</summary>
    public string Dp(TypeModel model) => $"{model.CsName(Owner)}.{Name}Property";
}

/// <summary>Resolves XAML names against the reference assemblies of WPF without running any of their code.</summary>
internal sealed class TypeModel : IDisposable
{
    /// <summary>The dependency properties that WPF keeps in a private field and that RPF keeps in an internal field of the same name, so that the generated theme dictionaries can use them.</summary>
    private static readonly HashSet<string> InternalDependencyProperties = new(StringComparer.Ordinal) { "System.Windows.Controls.ComboBox.IsSelectionBoxHighlighted" };

    private static readonly string[] PresentationNamespaces =
    [
        "System.Windows", "System.Windows.Controls", "System.Windows.Controls.Primitives", "System.Windows.Data", "System.Windows.Documents",
        "System.Windows.Input", "System.Windows.Media", "System.Windows.Media.Animation", "System.Windows.Shapes", "System.Windows.Navigation",
        "System.Windows.Media.Effects", "System.Windows.Media.Imaging", "System.Windows.Markup", "System.Windows.Automation",
        "System.Windows.Media.Media3D", "System.Windows.Threading", "System.Windows.Interop",
    ];

    private static readonly string[] ImplicitUsingNamespaces =
    [
        "System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http", "System.Threading", "System.Threading.Tasks",
    ];

    private readonly MetadataLoadContext _context;
    private readonly List<Assembly> _assemblies = [];
    private readonly HashSet<string> _ambiguousNames = new(StringComparer.Ordinal);

    public TypeModel(IEnumerable<string> directories, IEnumerable<string> assemblyNames)
    {
        var paths = new List<string>();
        foreach (var directory in directories)
        {
            paths.AddRange(Directory.GetFiles(directory, "*.dll"));
        }

        _context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        foreach (var name in assemblyNames)
        {
            var path = paths.First(p => string.Equals(Path.GetFileNameWithoutExtension(p), name, StringComparison.Ordinal));
            _assemblies.Add(_context.LoadFromAssemblyPath(path));
        }

        var core = _context.LoadFromAssemblyName("System.Runtime");
        foreach (var asm in new[] { core, _context.LoadFromAssemblyName("System.Collections"), _context.LoadFromAssemblyName("System.Linq"), _context.LoadFromAssemblyName("System.Net.Http"), _context.LoadFromAssemblyName("System.Threading"), _context.LoadFromAssemblyName("System.Threading.Tasks"), _context.LoadFromAssemblyName("System.Runtime") })
        {
            foreach (var type in SafeTypes(asm))
            {
                if (type.IsPublic && type.Namespace is { } ns && Array.IndexOf(ImplicitUsingNamespaces, ns) >= 0)
                {
                    _ = _ambiguousNames.Add(type.Name);
                }
            }
        }
    }

    public Assembly Core => _context.CoreAssembly!;

    public static IEnumerable<Type> SafeTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    public void Dispose() => _context.Dispose();

    public Type? FindType(string ns, string name)
    {
        foreach (var assembly in _assemblies)
        {
            var type = assembly.GetType(ns + "." + name, throwOnError: false);
            if (type is not null)
            {
                return type;
            }
        }

        // The types of the base class library, such as System.Double of the resources of a dictionary.
        return CoreType(ns + "." + name);
    }

    public Type? FindPresentationType(string name)
    {
        foreach (var ns in PresentationNamespaces)
        {
            var type = FindType(ns, name);
            if (type is not null && type.IsPublic)
            {
                return type;
            }
        }

        return null;
    }

    public Type? CoreType(string fullName) => Core.GetType(fullName, throwOnError: false);

    /// <summary>Resolves a type name as written in XAML, such as Button, theme:ButtonChrome or System.Windows.Controls.Button.</summary>
    public Type? ResolveTypeName(string name, XElement context)
    {
        var colon = name.IndexOf(':');
        if (colon < 0)
        {
            return FindPresentationType(name);
        }

        var prefix = name[..colon];
        var local = name[(colon + 1)..];
        var ns = context.GetNamespaceOfPrefix(prefix)?.NamespaceName ?? string.Empty;
        return ResolveNamespaceType(ns, local);
    }

    public Type? ResolveElement(XName name)
    {
        var ns = name.NamespaceName;
        return ns.StartsWith("http://schemas.microsoft.com/winfx/2006/xaml/presentation", StringComparison.Ordinal)
            ? FindPresentationType(name.LocalName)
            : ResolveNamespaceType(ns, name.LocalName);
    }

    public Type? ResolveNamespaceType(string xmlNamespace, string local)
    {
        if (xmlNamespace.StartsWith("http://schemas.microsoft.com/winfx/2006/xaml/presentation", StringComparison.Ordinal))
        {
            return FindPresentationType(local);
        }

        if (xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            var rest = xmlNamespace["clr-namespace:".Length..];
            var semicolon = rest.IndexOf(';');
            var clr = semicolon < 0 ? rest : rest[..semicolon];
            return FindType(clr, local);
        }

        return null;
    }

    public bool IsSubclassOf(Type? type, string fullName)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            if (string.Equals(t.FullName, fullName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public bool Implements(Type type, string interfaceFullName)
    {
        foreach (var t in new[] { type }.Concat(Hierarchy(type)))
        {
            foreach (var i in t.GetInterfaces())
            {
                if (string.Equals(i.FullName, interfaceFullName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public IEnumerable<Type> Hierarchy(Type type)
    {
        for (var t = type.BaseType; t is not null; t = t.BaseType)
        {
            yield return t;
        }
    }

    public string? ContentProperty(Type type)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            foreach (var data in t.GetCustomAttributesData())
            {
                if (string.Equals(data.AttributeType.FullName, "System.Windows.Markup.ContentPropertyAttribute", StringComparison.Ordinal) && data.ConstructorArguments.Count > 0)
                {
                    return data.ConstructorArguments[0].Value as string;
                }
            }
        }

        return null;
    }

    /// <summary>Finds the property an attribute names; a qualified name takes its owner from the namespace of the attribute.</summary>
    public PropertyRef? FindProperty(Type? scope, XName name, XElement context)
    {
        var local = name.LocalName;
        var dot = local.LastIndexOf('.');
        if (dot > 0 && name.NamespaceName.Length > 0 && !name.NamespaceName.StartsWith("http://schemas.microsoft.com/winfx/2006/xaml/presentation", StringComparison.Ordinal))
        {
            var owner = ResolveNamespaceType(name.NamespaceName, local[..dot]);
            return owner is null ? null : FindOn(owner, local[(dot + 1)..], attached: scope is null || !IsSubclassOf(scope, owner.FullName!));
        }

        return FindProperty(scope, local, context);
    }

    /// <summary>Finds a property by its XAML name. A qualified name such as Button.IsDefaulted names the owner.</summary>
    public PropertyRef? FindProperty(Type? scope, string name, XElement context)
    {
        var dot = name.LastIndexOf('.');
        if (dot > 0)
        {
            var owner = ResolveTypeName(name[..dot], context);
            if (owner is null)
            {
                return null;
            }

            return FindOn(owner, name[(dot + 1)..], attached: scope is null || !IsSubclassOf(scope, owner.FullName!));
        }

        return scope is null ? null : FindOn(scope, name, attached: false);
    }

    public PropertyRef? FindOn(Type owner, string name, bool attached)
    {
        var fieldName = name + "Property";
        Type? declaring = null;
        for (var t = owner; t is not null; t = t.BaseType)
        {
            var field = t.GetField(fieldName, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (field is not null)
            {
                declaring = t;
                break;
            }
        }

        // A reference assembly has no private members, but RPF backs these properties of WPF with an internal field that the theme assemblies can read.
        if (declaring is null && InternalDependencyProperties.Contains(owner.FullName + "." + name))
        {
            declaring = owner;
        }

        var clr = FindClrProperty(owner, name);
        Type? valueType = clr?.PropertyType;
        if (valueType is null && declaring is not null)
        {
            valueType = FindAttachedType(declaring, name) ?? FindAttachedType(owner, name);
        }

        if (valueType is null)
        {
            return null;
        }

        return new PropertyRef(declaring ?? owner, name, valueType, declaring is not null, attached, clr);
    }

    public PropertyInfo? FindClrProperty(Type owner, string name)
    {
        for (var t = owner; t is not null; t = t.BaseType)
        {
            var property = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                return property;
            }
        }

        return null;
    }

    public Type? FindAttachedType(Type owner, string name)
    {
        for (var t = owner; t is not null; t = t.BaseType)
        {
            var getter = t.GetMethod("Get" + name, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (getter is not null)
            {
                return getter.ReturnType;
            }
        }

        return null;
    }

    public FieldInfo? FindStaticMember(Type type, string member)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            var field = t.GetField(member, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (field is not null)
            {
                return field;
            }
        }

        return null;
    }

    public PropertyInfo? FindStaticProperty(Type type, string member)
    {
        for (var t = type; t is not null; t = t.BaseType)
        {
            var property = t.GetProperty(member, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Gets the type of an x:Static expression such as SystemColors.ControlTextBrushKey.</summary>
    public Type? StaticMemberType(Type owner, string member) => FindStaticMember(owner, member)?.FieldType ?? FindStaticProperty(owner, member)?.PropertyType;

    public MethodInfo? FindAdd(Type collection)
    {
        for (var t = collection; t is not null; t = t.BaseType)
        {
            foreach (var method in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (string.Equals(method.Name, "Add", StringComparison.Ordinal) && method.GetParameters().Length == 1)
                {
                    return method;
                }
            }
        }

        return null;
    }

    public bool IsCollection(Type type) =>
        !string.Equals(type.FullName, "System.String", StringComparison.Ordinal) &&
        (Implements(type, "System.Collections.IList") || Implements(type, "System.Collections.ICollection") || FindAdd(type) is not null || type.IsInterface && string.Equals(type.FullName, "System.Collections.IList", StringComparison.Ordinal));

    public string CsName(Type type)
    {
        switch (type.FullName)
        {
            case "System.Double": return "double";
            case "System.Single": return "float";
            case "System.Boolean": return "bool";
            case "System.Int32": return "int";
            case "System.Int64": return "long";
            case "System.String": return "string";
            case "System.Object": return "object";
            default: break;
        }

        if (type.IsGenericType)
        {
            var name = type.Name[..type.Name.IndexOf('`')];
            return $"{type.Namespace}.{name}<{string.Join(", ", type.GetGenericArguments().Select(CsName))}>";
        }

        if (type.DeclaringType is not null)
        {
            return CsName(type.DeclaringType) + "." + type.Name;
        }

        if (_ambiguousNames.Contains(type.Name) || string.Equals(type.Name, "Path", StringComparison.Ordinal))
        {
            var last = (type.Namespace ?? string.Empty)[((type.Namespace ?? string.Empty).LastIndexOf('.') + 1)..].TrimEnd('s');
            var alias = last + type.Name;
            Aliases[alias] = type.FullName!;
            return alias;
        }

        if (!_assemblies.Contains(type.Assembly) && type.Namespace is { } baseNamespace && Array.IndexOf(ImplicitUsingNamespaces, baseNamespace) < 0)
        {
            return type.FullName!;
        }

        // Theme converters can be internal to the assembly containing the generated code.
        if (type.IsNotPublic)
        {
            _ = _localTypes.Add(type);
        }

        UsedNamespaces.Add(type.Namespace ?? string.Empty);
        if (string.Equals(type.Namespace, "Microsoft.Windows.Themes", StringComparison.Ordinal))
        {
            _ = ThemeTypes.Add(type.Name);
        }

        return type.Name;
    }

    public SortedSet<string> UsedNamespaces { get; } = new(StringComparer.Ordinal);

    public SortedSet<string> ThemeTypes { get; } = new(StringComparer.Ordinal);

    public SortedDictionary<string, string> Aliases { get; } = new(StringComparer.Ordinal);

    private Dictionary<string, HashSet<string>>? _namespaceTypes;

    /// <summary>Gets the used namespaces that declare a type the code names.</summary>
    public bool IsPublicTypeName(string name)
    {
        EnsureTypes();
        return _allTypeNames!.Contains(name);
    }

    private readonly HashSet<Type> _localTypes = [];
    private HashSet<string>? _allTypeNames;

    private void EnsureTypes()
    {
        if (_namespaceTypes is null)
        {
            _allTypeNames = new HashSet<string>(StringComparer.Ordinal);
            _namespaceTypes = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var assembly in _assemblies)
            {
                foreach (var type in SafeTypes(assembly))
                {
                    if ((type.IsPublic || _localTypes.Contains(type)) && type.Namespace is { } ns)
                    {
                        if (!_namespaceTypes.TryGetValue(ns, out var names))
                        {
                            names = new HashSet<string>(StringComparer.Ordinal);
                            _namespaceTypes[ns] = names;
                        }

                        _ = names.Add(type.Name);
                        _ = _allTypeNames.Add(type.Name);
                    }
                }
            }
        }
    }

    public IEnumerable<string> NamespacesUsedBy(string code)
    {
        EnsureTypes();
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        var start = -1;
        for (var i = 0; i <= code.Length; i++)
        {
            var isIdentifier = i < code.Length && (char.IsLetterOrDigit(code[i]) || code[i] == '_');
            if (isIdentifier && start < 0)
            {
                start = i;
            }
            else if (!isIdentifier && start >= 0)
            {
                var after = i;
                while (after < code.Length && code[after] == ' ')
                {
                    after++;
                }

                var member = (start > 0 && code[start - 1] == '.') || (after < code.Length - 1 && code[after] == '=' && code[after + 1] != '=');
                if (!member)
                {
                    _ = tokens.Add(code[start..i]);
                }

                start = -1;
            }
        }

        foreach (var ns in UsedNamespaces)
        {
            if (_namespaceTypes!.TryGetValue(ns, out var names) && names.Overlaps(tokens))
            {
                yield return ns;
            }
        }
    }
}
