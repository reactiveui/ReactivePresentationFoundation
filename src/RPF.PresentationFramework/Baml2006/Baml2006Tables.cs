// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using RPF.Baml;

namespace System.Windows.Baml2006;

/// <summary>Resolves the assembly, type, property and string identifiers declared by a BAML stream.</summary>
internal sealed class Baml2006Tables
{
    /// <summary>The identifier of the Name known string.</summary>
    private const short NameStringId = -1;

    /// <summary>The identifier of the Uid known string.</summary>
    private const short UidStringId = -2;

    /// <summary>The assemblies searched for known types.</summary>
    private static readonly Assembly[] s_knownAssemblies =
    [
        typeof(FrameworkElement).Assembly,
        typeof(UIElement).Assembly,
        typeof(DependencyObject).Assembly,
        typeof(XamlType).Assembly,
        typeof(object).Assembly,
        typeof(Uri).Assembly,
    ];

    /// <summary>Maps the short name of a known type to its full name.</summary>
    private static readonly Lazy<Dictionary<string, string>> s_knownShortNames = new(BuildShortNames);

    /// <summary>The schema context used to create types.</summary>
    private readonly XamlSchemaContext _context;

    /// <summary>The assembly that hosts local types.</summary>
    private readonly Assembly? _localAssembly;

    /// <summary>The declared assembly names.</summary>
    private readonly Dictionary<short, string> _assemblies = [];

    /// <summary>The declared types as assembly identifier and name.</summary>
    private readonly Dictionary<short, KeyValuePair<short, string>> _types = [];

    /// <summary>The declared properties as owner type identifier and name.</summary>
    private readonly Dictionary<short, KeyValuePair<short, string>> _properties = [];

    /// <summary>The declared strings.</summary>
    private readonly Dictionary<short, string> _strings = [];

    /// <summary>The resolved types.</summary>
    private readonly Dictionary<short, XamlType> _resolved = [];

    /// <summary>Initializes a new instance of the <see cref="Baml2006Tables"/> class.</summary>
    /// <param name="context">The schema context used to create types.</param>
    /// <param name="localAssembly">The assembly that hosts local types.</param>
    internal Baml2006Tables(XamlSchemaContext context, Assembly? localAssembly)
    {
        _context = context;
        _localAssembly = localAssembly;
    }

    /// <summary>Gets the schema context.</summary>
    internal XamlSchemaContext SchemaContext => _context;

    /// <summary>Gets the assembly that hosts local types.</summary>
    internal Assembly? LocalAssembly => _localAssembly;

    /// <summary>Declares an assembly.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="name">The assembly name.</param>
    internal void AddAssembly(short id, string name) => _assemblies[id] = name;

    /// <summary>Declares a type.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="assemblyId">The identifier of the declaring assembly.</param>
    /// <param name="name">The full type name.</param>
    internal void AddType(short id, short assemblyId, string name) => _types[id] = new(assemblyId, name);

    /// <summary>Declares a property.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="ownerId">The identifier of the declaring type.</param>
    /// <param name="name">The property name.</param>
    internal void AddProperty(short id, short ownerId, string name) => _properties[id] = new(ownerId, name);

    /// <summary>Declares a string.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="value">The string.</param>
    internal void AddString(short id, string value) => _strings[id] = value;

    /// <summary>Gets a string by identifier.</summary>
    /// <param name="id">The identifier; negative identifiers are well-known strings.</param>
    /// <returns>The string.</returns>
    internal string GetString(short id)
    {
        if (id == NameStringId)
        {
            return "Name";
        }

        if (id == UidStringId)
        {
            return "Uid";
        }

        return _strings.TryGetValue(id, out var value) ? value : throw new XamlParseException($"Unknown BAML string id {id}.");
    }

    /// <summary>Gets a type by identifier.</summary>
    /// <param name="id">The identifier; negative identifiers are well-known types.</param>
    /// <returns>The type.</returns>
    internal XamlType GetXamlType(short id)
    {
        if (_resolved.TryGetValue(id, out var cached))
        {
            return cached;
        }

        var type = id < 0 ? ResolveKnownType(id) : ResolveDeclaredType(id);
        _resolved[id] = type;
        return type;
    }

    /// <summary>Gets the runtime type for a type identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The runtime type.</returns>
    internal Type GetClrType(short id) =>
        GetXamlType(id).UnderlyingType ?? throw new XamlParseException($"BAML type {id} has no runtime type.");

    /// <summary>Gets the declaring type of a property identifier.</summary>
    /// <param name="id">The property identifier.</param>
    /// <returns>The declaring type.</returns>
    internal XamlType GetPropertyDeclaringType(short id) =>
        GetXamlType(id < 0 ? KnownPropertyOwner(id) : DeclaredProperty(id).Key);

    /// <summary>Gets the name of a property identifier.</summary>
    /// <param name="id">The property identifier.</param>
    /// <returns>The property name.</returns>
    internal string GetPropertyName(short id)
    {
        if (id < 0)
        {
            var known = KnownPropertyName(id);
            return known[(known.IndexOf('_', StringComparison.Ordinal) + 1)..];
        }

        return DeclaredProperty(id).Value;
    }

    /// <summary>Resolves a property to a member.</summary>
    /// <param name="id">The property identifier.</param>
    /// <param name="parentType">The type that owns the value, when known.</param>
    /// <param name="isAttached">Forces attached or instance resolution when set.</param>
    /// <returns>The member.</returns>
    internal XamlMember GetProperty(short id, XamlType? parentType, bool? isAttached)
    {
        var declaringType = GetPropertyDeclaringType(id);
        var name = GetPropertyName(id);
        var attached = isAttached ?? (parentType?.CanAssignTo(declaringType) != true);
        var member = attached
            ? declaringType.GetAttachableMember(name) ?? declaringType.GetMember(name)
            : declaringType.GetMember(name) ?? declaringType.GetAttachableMember(name);
        return member ?? new XamlMember(name, declaringType, attached);
    }

    /// <summary>Builds the short-name lookup of well-known types.</summary>
    /// <returns>The lookup.</returns>
    private static Dictionary<string, string> BuildShortNames()
    {
        Dictionary<string, string> names = [];
        for (var index = 1; index < BamlKnownTypes.GetCount(); index++)
        {
            var full = BamlKnownTypes.GetName(index);
            _ = names.TryAdd(full[(full.LastIndexOf('.') + 1)..], full);
        }

        return names;
    }

    /// <summary>Finds a well-known runtime type by full name.</summary>
    /// <param name="fullName">The full name.</param>
    /// <returns>The type, or null.</returns>
    private static Type? FindKnownClrType(string fullName)
    {
        foreach (var assembly in s_knownAssemblies)
        {
            var type = RPF.RegisteredTypeLookup.Find(assembly, fullName);
            if (type is not null)
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Gets the name of a well-known property.</summary>
    /// <param name="id">The negative identifier.</param>
    /// <returns>The owner and property name joined by an underscore.</returns>
    private static string KnownPropertyName(short id)
    {
        var index = -id;
        return index < BamlKnownProperties.GetCount()
            ? BamlKnownProperties.GetName(index)
            : throw new XamlParseException($"Unknown BAML property id {id}.");
    }

    /// <summary>Finds a loaded assembly by name, or loads it.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The assembly, or null when it cannot be loaded.</returns>
    private static Assembly? FindAssembly(string assemblyName)
    {
        var name = new AssemblyName(assemblyName);
        foreach (var loaded in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(loaded.GetName().Name, name.Name, StringComparison.OrdinalIgnoreCase))
            {
                return loaded;
            }
        }

        try
        {
            return Assembly.Load(name);
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>Gets the identifier of the owner type of a well-known property.</summary>
    /// <param name="id">The negative property identifier.</param>
    /// <returns>The negative type identifier.</returns>
    private static short KnownPropertyOwner(short id)
    {
        var name = KnownPropertyName(id);
        var owner = name[..name.IndexOf('_', StringComparison.Ordinal)];
        if (!s_knownShortNames.Value.TryGetValue(owner, out var full))
        {
            throw new XamlParseException($"Unknown owner type for BAML property {name}.");
        }

        for (var index = 1; index < BamlKnownTypes.GetCount(); index++)
        {
            if (string.Equals(BamlKnownTypes.GetName(index), full, StringComparison.Ordinal))
            {
                return (short)-index;
            }
        }

        throw new XamlParseException($"Unknown owner type for BAML property {name}.");
    }

    /// <summary>Gets a declared property entry.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The owner identifier and name.</returns>
    private KeyValuePair<short, string> DeclaredProperty(short id) =>
        _properties.TryGetValue(id, out var entry) ? entry : throw new XamlParseException($"Unknown BAML property id {id}.");

    /// <summary>Resolves a well-known type.</summary>
    /// <param name="id">The negative identifier.</param>
    /// <returns>The type.</returns>
    private XamlType ResolveKnownType(short id)
    {
        var index = -id;
        if (index >= BamlKnownTypes.GetCount())
        {
            throw new XamlParseException($"Unknown BAML type id {id}.");
        }

        var clr = FindKnownClrType(BamlKnownTypes.GetName(index))
            ?? throw new XamlParseException($"BAML type {BamlKnownTypes.GetName(index)} is not available.");
        return _context.GetXamlType(clr);
    }

    /// <summary>Resolves a type declared in the stream.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The type, or an unknown type when it cannot be loaded.</returns>
    private XamlType ResolveDeclaredType(short id)
    {
        if (!_types.TryGetValue(id, out var entry))
        {
            throw new XamlParseException($"Unknown BAML type id {id}.");
        }

        _ = _assemblies.TryGetValue(entry.Key, out var assemblyName);
        var assembly = assemblyName is null ? _localAssembly : FindAssembly(assemblyName);
        var type = (assembly is null ? null : RPF.RegisteredTypeLookup.Find(assembly, entry.Value))
            ?? (_localAssembly is null ? null : RPF.RegisteredTypeLookup.Find(_localAssembly, entry.Value));
        if (type is not null)
        {
            return _context.GetXamlType(type);
        }

        var split = entry.Value.LastIndexOf('.');
        var clrNamespace = split < 0 ? string.Empty : entry.Value[..split];
        var uri = $"clr-namespace:{clrNamespace};assembly={assemblyName}";
        return new(uri, entry.Value[(split + 1)..], null, _context);
    }
}
