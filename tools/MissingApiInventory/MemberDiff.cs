using System.Reflection;

/// <summary>
/// Compares every public WPF reference type, including nested and forwarded types, with the RPF
/// assembly of the same name: kind, base type, interfaces and visible members.
/// </summary>
internal static class MemberDiff
{
    /// <summary>Enumerates only regular assemblies directly in a selected build or SDK folder.</summary>
    internal static string[] ReadAssemblies(string path)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(path));
        if (!directory.Exists || directory.Parent is null)
        {
            throw new DirectoryNotFoundException("Select an existing assembly directory below a filesystem root.");
        }

        for (var parent = directory; parent is not null; parent = parent.Parent)
        {
            if ((parent.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException("Assembly directories cannot cross a symbolic link or junction.");
            }
        }

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        return directory.EnumerateFiles("*.dll", options).Select(static file => file.FullName).ToArray();
    }

    /// <summary>Resolves a requested DLL only among files already enumerated in its reference directory.</summary>
    internal static string? FindAssembly(string[] files, string fileName)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (var path in files)
        {
            if (string.Equals(Path.GetFileName(path), fileName, comparison))
            {
                return path;
            }
        }

        return null;
    }

    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>
    /// Usage: MissingApiInventory --members &lt;rpfDir&gt; &lt;wpfRefDir&gt; &lt;fxRefDir&gt; [assembly.dll ...].
    /// Prints one line per difference and a per-assembly summary. Returns 0 when no difference is found.
    /// </summary>
    public static int Run(string[] args)
    {
        if (args.Length < 4)
        {
            Console.Error.WriteLine("Usage: MissingApiInventory --members <rpfDir> <wpfRefDir> <fxRefDir> [assembly.dll ...]");
            return 2;
        }

        var rpfDir = Path.GetFullPath(args[1]);
        var wpfDir = Path.GetFullPath(args[2]);
        var fxDir = Path.GetFullPath(args[3]);
        var names = args.Length > 4
            ? args[4..]
            : ["WindowsBase.dll", "System.Xaml.dll", "PresentationCore.dll", "PresentationFramework.dll"];

        var fx = ReadAssemblies(fxDir);
        var wpf = ReadAssemblies(wpfDir);
        var rpf = ReadAssemblies(rpfDir);
        var rpfNames = new HashSet<string>(rpf.Select(Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);

        // RPF assemblies win over reference assemblies of the same simple name.
        var wpfOnly = wpf.Where(p => !rpfNames.Contains(Path.GetFileName(p)));
        var fxOnly = fx.Where(p => !rpfNames.Contains(Path.GetFileName(p)) && !wpf.Any(w => Path.GetFileName(w) == Path.GetFileName(p)));
        var wpfFx = fx.Where(p => !wpf.Any(w => Path.GetFileName(w) == Path.GetFileName(p)));

        using var refContext = new MetadataLoadContext(new PathAssemblyResolver(wpf.Concat(wpfFx)));
        using var rpfContext = new MetadataLoadContext(new PathAssemblyResolver(rpf.Concat(wpfOnly).Concat(fxOnly)));

        var others = new Lazy<List<Assembly>>(() => [.. rpf.Concat(fxOnly).Concat(wpfOnly.Where(p => !IsWpfOwned(p))).Select(p => TryLoad(rpfContext, p)).OfType<Assembly>()]);
        var total = 0;
        foreach (var name in names)
        {
            var reference = FindAssembly(wpf, name);
            if (reference is null)
            {
                Console.Error.WriteLine("Expected an assembly file name from the WPF reference directory.");
                return 2;
            }

            var wpfAssembly = refContext.LoadFromAssemblyPath(reference);
            var rpfPath = FindAssembly(rpf, name);
            if (rpfPath is null)
            {
                Console.WriteLine($"ASSEMBLY|{name}|missing from {rpfDir}");
                total++;
                continue;
            }

            var rpfAssembly = rpfContext.LoadFromAssemblyPath(rpfPath);
            var forwards = ExportedTypes(rpfAssembly).Where(t => t.Assembly != rpfAssembly).ToDictionary(t => t.FullName!, StringComparer.Ordinal);
            var types = 0;
            var members = 0;
            foreach (var wpfType in ExportedTypes(wpfAssembly).OrderBy(t => t.FullName, StringComparer.Ordinal))
            {
                var rpfType = Resolve(rpfAssembly, wpfType.FullName!) ?? forwards.GetValueOrDefault(wpfType.FullName!);
                var elsewhere = rpfType is null ? others.Value.Select(a => Resolve(a, wpfType.FullName!)).FirstOrDefault(t => t is not null) : null;
                var differences = Compare(wpfType, rpfType ?? elsewhere);
                if (elsewhere is not null)
                {
                    differences.Insert(0, $"FORWARD|defined in {elsewhere.Assembly.GetName().Name} but not forwarded from {Path.GetFileNameWithoutExtension(name)}");
                }

                if (differences.Count == 0)
                {
                    continue;
                }

                types++;
                members += differences.Count;
                foreach (var difference in differences)
                {
                    Console.WriteLine($"{Path.GetFileNameWithoutExtension(name)}|{wpfType.FullName}|{difference}");
                }
            }

            Console.WriteLine($"SUMMARY|{name}|types={types}|differences={members}");
            total += members;
        }

        return total == 0 ? 0 : 1;
    }

    private static bool IsWpfOwned(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return name is "WindowsBase" or "ReachFramework" or "WindowsFormsIntegration"
            || name.StartsWith("Presentation", StringComparison.Ordinal)
            || name.StartsWith("UIAutomation", StringComparison.Ordinal)
            || name is "System.Xaml" or "System.Printing" or "System.Windows.Controls.Ribbon" or "System.Windows.Input.Manipulations" or "System.Windows.Presentation";
    }

    /// <summary>
    /// Usage: MissingApiInventory --dump &lt;wpfRefDir&gt; &lt;fxRefDir&gt; &lt;assembly.dll&gt; [typeNameFilter].
    /// Prints the kind, base type, interfaces and declared members of each matching public reference type.
    /// </summary>
    public static int Dump(string[] args)
    {
        if (args.Length < 4)
        {
            Console.Error.WriteLine("Usage: MissingApiInventory --dump <wpfRefDir> <fxRefDir> <assembly.dll> [typeNameFilter]");
            return 2;
        }

        var wpfDir = Path.GetFullPath(args[1]);
        var wpf = ReadAssemblies(wpfDir);
        var fx = ReadAssemblies(Path.GetFullPath(args[2])).Where(p => !wpf.Any(w => Path.GetFileName(w) == Path.GetFileName(p)));
        var filter = args.Length > 4 ? args[4] : string.Empty;
        using var context = new MetadataLoadContext(new PathAssemblyResolver(wpf.Concat(fx)));
        var reference = FindAssembly(wpf, args[3]);
        if (reference is null)
        {
            Console.Error.WriteLine("Expected an assembly file name from the WPF reference directory.");
            return 2;
        }

        var assembly = context.LoadFromAssemblyPath(reference);
        foreach (var type in ExportedTypes(assembly).Where(t => t.FullName!.Contains(filter, StringComparison.Ordinal)).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            var interfaces = string.Join(", ", type.GetInterfaces().Where(IsVisible).Select(Name).Order(StringComparer.Ordinal));
            Console.WriteLine($"{Modifiers(type)}{Kind(type)} {type.FullName} : {Name(type.BaseType)} [{interfaces}]");
            foreach (var member in Members(type, inherited: false).Order(StringComparer.Ordinal))
            {
                Console.WriteLine("  " + member);
            }
        }

        return 0;
    }

    private static Assembly? TryLoad(MetadataLoadContext context, string path)
    {
        try
        {
            return context.LoadFromAssemblyPath(path);
        }
        catch (Exception exception) when (exception is BadImageFormatException or FileLoadException)
        {
            return null;
        }
    }

    private static IEnumerable<Type> ExportedTypes(Assembly assembly)
    {
        IEnumerable<Type> forwarded;
        try
        {
            forwarded = assembly.GetForwardedTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            forwarded = exception.Types.Where(t => t is not null)!;
        }

        return assembly.GetTypes().Concat(forwarded).Where(IsVisible).DistinctBy(t => t.FullName);
    }

    private static Type? Resolve(Assembly assembly, string fullName)
    {
        try
        {
            return assembly.GetType(fullName, throwOnError: false, ignoreCase: false) is { } type && IsVisible(type) ? type : null;
        }
        catch (Exception exception) when (exception is FileNotFoundException or TypeLoadException or BadImageFormatException)
        {
            return null;
        }
    }

    private static bool IsVisible(Type type) =>
        type.IsNested ? (type.IsNestedPublic || type.IsNestedFamily || type.IsNestedFamORAssem) && IsVisible(type.DeclaringType!) : type.IsPublic;

    private static List<string> Compare(Type wpfType, Type? rpfType)
    {
        var differences = new List<string>();
        if (rpfType is null)
        {
            differences.Add($"TYPE|missing {Kind(wpfType)} ({Members(wpfType, inherited: false).Count} members)");
            return differences;
        }

        if (Kind(wpfType) != Kind(rpfType) || Modifiers(wpfType) != Modifiers(rpfType))
        {
            differences.Add($"KIND|expected {Modifiers(wpfType)}{Kind(wpfType)}, found {Modifiers(rpfType)}{Kind(rpfType)}");
        }

        if (!wpfType.IsInterface && Name(wpfType.BaseType) != Name(rpfType.BaseType) && !Bases(rpfType).Contains(Name(wpfType.BaseType)))
        {
            differences.Add($"BASE|expected {Name(wpfType.BaseType)}, found {Name(rpfType.BaseType)}");
        }

        var rpfInterfaces = new HashSet<string>(rpfType.GetInterfaces().Select(Name), StringComparer.Ordinal);
        foreach (var missing in wpfType.GetInterfaces().Where(IsVisible).Select(Name).Where(i => !rpfInterfaces.Contains(i)).Order(StringComparer.Ordinal))
        {
            differences.Add($"INTERFACE|{missing}");
        }

        if (wpfType.IsGenericTypeDefinition && wpfType.GetGenericArguments().Length != rpfType.GetGenericArguments().Length)
        {
            differences.Add("KIND|generic arity differs");
        }

        var rpfMembers = Members(rpfType, inherited: true);
        var rpfLoose = new HashSet<string>(rpfMembers.Select(Loose), StringComparer.Ordinal);
        foreach (var member in Members(wpfType, inherited: false).Order(StringComparer.Ordinal))
        {
            if (rpfMembers.Contains(member))
            {
                continue;
            }

            differences.Add(rpfLoose.Contains(Loose(member)) ? $"MODIFIER|{member}" : $"MEMBER|{member}");
        }

        return differences;
    }

    // Modifier suffixes follow " ~"; the loose form ignores them so that a modifier-only mismatch is reported separately.
    private static string Loose(string member) => member.Split(" ~")[0];

    private static IEnumerable<string> Bases(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            yield return Name(current);
        }
    }

    private static HashSet<string> Members(Type type, bool inherited)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var first = true;
        for (var current = type; current is not null; current = inherited ? current.BaseType : null)
        {
            AddDeclared(set, current, first, inherited);
            first = false;
        }

        if (inherited && type.IsInterface)
        {
            foreach (var contract in type.GetInterfaces())
            {
                AddDeclared(set, contract, includeConstructors: false, candidate: true);
            }
        }

        return set;
    }

    private static void AddDeclared(HashSet<string> set, Type type, bool includeConstructors, bool candidate)
    {
        foreach (var method in type.GetMethods(Declared))
        {
            if (!Visible(method) || (method.IsSpecialName && !method.Name.StartsWith("op_", StringComparison.Ordinal)))
            {
                continue;
            }

            // An override is satisfied by any overridable or overriding slot in the RPF hierarchy.
            var isOverride = method.IsVirtual && !method.Attributes.HasFlag(MethodAttributes.NewSlot) && !type.IsInterface;
            if (!isOverride)
            {
                set.Add($"M {Signature(method)} ~{Access(method)}{Virtuality(method)}");
            }

            if (isOverride || (candidate && method.IsVirtual))
            {
                set.Add($"M {Signature(method)} ~{Access(method)} override");
            }
        }

        if (includeConstructors)
        {
            foreach (var constructor in type.GetConstructors(Declared))
            {
                if (Visible(constructor) && !constructor.IsStatic)
                {
                    set.Add($"C {Signature(constructor)} ~{Access(constructor)}");
                }
            }
        }

        foreach (var property in type.GetProperties(Declared))
        {
            var getter = VisibleAccessor(property.GetMethod);
            var setter = VisibleAccessor(property.SetMethod);
            if ((getter ?? setter) is not { } accessor)
            {
                continue;
            }

            var index = string.Join(",", property.GetIndexParameters().Select(p => Name(p.ParameterType)));
            var prefix = $"P {(accessor.IsStatic ? "static " : string.Empty)}{Name(property.PropertyType)} {property.Name}[{index}]";
            if (getter is not null)
            {
                set.Add($"{prefix} get ~{Access(getter)}");
            }

            if (setter is not null)
            {
                var init = setter.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit") ? " init" : string.Empty;
                set.Add($"{prefix} set{init} ~{Access(setter)}");
            }
        }

        foreach (var @event in type.GetEvents(Declared))
        {
            if (@event.AddMethod is { } add && Visible(add))
            {
                set.Add($"E {(add.IsStatic ? "static " : string.Empty)}{Name(@event.EventHandlerType)} {@event.Name} ~{Access(add)}");
            }
        }

        foreach (var field in type.GetFields(Declared))
        {
            if (!(field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly) || field.IsSpecialName)
            {
                continue;
            }

            var value = field.IsLiteral ? " = " + Convert.ToString(field.GetRawConstantValue(), System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            var kind = field.IsLiteral ? "const " : (field.IsStatic ? "static " : string.Empty) + (field.IsInitOnly ? "readonly " : string.Empty);
            set.Add($"F {kind}{Name(field.FieldType)} {field.Name}{value} ~{(field.IsPublic ? "public" : "protected")}");
        }
    }

    private static MethodInfo? VisibleAccessor(MethodInfo? accessor) => accessor is not null && Visible(accessor) ? accessor : null;

    private static bool Visible(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    private static string Access(MethodBase method) => method.IsPublic ? "public" : "protected";

    private static string Virtuality(MethodBase method) =>
        method.IsAbstract ? " abstract" : method.IsVirtual && !method.IsFinal ? " virtual" : string.Empty;

    private static string Signature(MethodBase method)
    {
        var generic = method.IsGenericMethod ? $"`{method.GetGenericArguments().Length}" : string.Empty;
        var parameters = string.Join(",", method.GetParameters().Select(p => (p.IsOut ? "out " : p.IsIn && p.ParameterType.IsByRef ? "in " : string.Empty) + Name(p.ParameterType)));
        var result = method is MethodInfo info ? Name(info.ReturnType) + " " : string.Empty;
        return $"{(method.IsStatic ? "static " : string.Empty)}{result}{method.Name}{generic}({parameters})";
    }

    private static string Kind(Type type) =>
        type.IsInterface ? "interface"
        : type.IsEnum ? "enum"
        : type.IsValueType ? "struct"
        : type.BaseType?.FullName == "System.MulticastDelegate" ? "delegate"
        : "class";

    private static string Modifiers(Type type) =>
        type.IsInterface || type.IsValueType ? string.Empty
        : type.IsAbstract && type.IsSealed ? "static "
        : type.IsAbstract ? "abstract "
        : type.IsSealed ? "sealed "
        : string.Empty;

    private static string Name(Type? type)
    {
        if (type is null)
        {
            return "<none>";
        }

        if (type.IsByRef)
        {
            return "ref " + Name(type.GetElementType());
        }

        if (type.IsArray)
        {
            return Name(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        }

        if (type.IsPointer)
        {
            return Name(type.GetElementType()) + "*";
        }

        if (type.IsGenericParameter)
        {
            return (type.DeclaringMethod is null ? "!" : "!!") + type.GenericParameterPosition;
        }

        var name = type.IsNested ? Name(type.DeclaringType) + "+" + type.Name : string.IsNullOrEmpty(type.Namespace) ? type.Name : type.Namespace + "." + type.Name;
        return type.IsGenericType && !type.IsGenericTypeDefinition
            ? name + "<" + string.Join(",", type.GetGenericArguments().Select(Name)) + ">"
            : name;
    }
}
