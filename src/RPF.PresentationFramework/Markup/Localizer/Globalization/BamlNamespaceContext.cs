// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlReader.cs.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// The XML namespace declarations of a BAML stream: the prefix of each namespace, the CLR namespace mappings of the stream and the
/// namespaces that the assemblies of the stream define. It names the type of a record in the text of a property value and finds the
/// type that a name in a changed value stands for.
/// </summary>
internal sealed class BamlNamespaceContext
{
    /// <summary>The XML namespace of the XAML language directives.</summary>
    internal const string DefinitionNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The XML namespace of the presentation types.</summary>
    internal const string DefaultNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The CLR namespace of the markup extensions.</summary>
    private const string MarkupClrNamespace = "System.Windows.Markup";

    /// <summary>The start of the full name of the assembly that defines the markup extensions.</summary>
    private const string PresentationFrameworkAssembly = "PresentationFramework";

    /// <summary>The start of the full name of the assembly that defines the XAML language.</summary>
    private const string XamlAssembly = "System.Xaml";

    /// <summary>The separator of the parts of a lookup key.</summary>
    private const char KeySeparator = '#';

    /// <summary>The mappings of the namespaces that the assemblies of the framework define, which name the types of a stream that does not define those assemblies.</summary>
    private static readonly Lazy<Dictionary<string, List<Mapping>>> s_knownDefinitions = new(CreateKnownDefinitions);

    /// <summary>The prefix of each XML namespace, by the namespace.</summary>
    private readonly Dictionary<string, string> _prefixes = [];

    /// <summary>The CLR namespace mappings of the stream.</summary>
    private readonly List<Mapping> _mappings = [];

    /// <summary>Resolved assemblies paired with their original stream names for namespace mappings.</summary>
    private readonly List<(string Name, Assembly Assembly)> _assemblies = [];

    /// <summary>The types that were looked up, by XML namespace and name, which are looked up once; a type that was not found is kept as a null type.</summary>
    private readonly Dictionary<(string XmlNamespace, string TypeName), ResolvedType> _resolved = [];

    /// <summary>The XML namespaces of each CLR namespace and assembly of the stream, which is created when it is first needed.</summary>
    private Dictionary<string, List<string>> _reverse;

    /// <summary>The CLR namespaces that each XML namespace maps to, which is created when it is first needed.</summary>
    private Dictionary<string, List<Mapping>> _forward;

    /// <summary>Gets the simple name of an assembly.</summary>
    /// <param name="assemblyFullName">The full name of the assembly.</param>
    /// <returns>The name up to the first comma.</returns>
    internal static string SimpleName(string assemblyFullName)
    {
        var comma = assemblyFullName.IndexOf(',', StringComparison.Ordinal);
        return comma < 0 ? assemblyFullName : assemblyFullName[..comma];
    }

    /// <summary>Loads a type by the full name of its assembly and its own full name.</summary>
    /// <param name="assemblyName">The full name of the assembly.</param>
    /// <param name="fullTypeName">The full name of the type.</param>
    /// <returns>The type, or null when it cannot be loaded.</returns>
    internal static Type FindType(string assemblyName, string fullTypeName)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            return null;
        }

        try
        {
            var assembly = LoadAssembly(assemblyName);
            return assembly is null ? null : RPF.RegisteredTypeLookup.Find(assembly, fullTypeName);
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Determines whether an assembly can be loaded by the full name that a stream gives it.</summary>
    /// <param name="assemblyName">The full name of the assembly.</param>
    /// <returns>Whether the assembly is loaded, or registered while reflection discovery is off.</returns>
    internal static bool CanLoadAssembly(string assemblyName)
    {
        try
        {
            return LoadAssembly(assemblyName) is not null;
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Records the prefix that an XmlnsProperty record declares.</summary>
    /// <param name="record">The record, with the prefix and the namespace.</param>
    internal void AddXmlns(BamlRecord record) => _prefixes[record.Strings[1]] = record.Strings[0];

    /// <summary>Records the mapping of a namespace to a CLR namespace and an assembly.</summary>
    /// <param name="record">The PIMapping record.</param>
    /// <param name="map">The map table with the assemblies defined so far.</param>
    internal void AddMapping(BamlRecord record, BamlMapTable map)
    {
        var assembly = map.GetAssemblyName((short)record.Numbers[0]);
        _mappings.Add(new(record.Strings[0], record.Strings[1], assembly));
        _forward = null;
        _resolved.Clear();
    }

    /// <summary>Resolves the assembly when its record is read, even if no type uses it. Namespace attributes remain lazy.</summary>
    /// <param name="assemblyFullName">The full name of the assembly.</param>
    internal void AddAssembly(string assemblyFullName)
    {
        var assembly = LoadAssembly(assemblyFullName)
            ?? throw new FileNotFoundException($"The assembly '{assemblyFullName}' is not registered.", assemblyFullName);
        _assemblies.Add((assemblyFullName, assembly));
        _reverse = null;
        _forward = null;
        _resolved.Clear();
    }

    /// <summary>Gets the prefix that declares a namespace.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <returns>The prefix, which is empty for the default namespace and for a namespace that the stream does not declare.</returns>
    internal string GetPrefix(string xmlNamespace) => _prefixes.TryGetValue(xmlNamespace, out var prefix) ? prefix : string.Empty;

    /// <summary>Gets the prefix with which a type is named.</summary>
    /// <param name="clrNamespace">The CLR namespace of the type.</param>
    /// <param name="assemblyFullName">The full name of the assembly that defines the type.</param>
    /// <returns>The prefix, which is empty for the default namespace and when no declared namespace holds the type.</returns>
    internal string GetTypePrefix(string clrNamespace, string assemblyFullName) =>
        clrNamespace == MarkupClrNamespace
        && (assemblyFullName.StartsWith(PresentationFrameworkAssembly, StringComparison.Ordinal)
            || assemblyFullName.StartsWith(XamlAssembly, StringComparison.Ordinal))
            ? GetPrefix(DefinitionNamespace)
            : GetMappedPrefix(clrNamespace, assemblyFullName) ?? GetDefinitionPrefix(clrNamespace, SimpleName(assemblyFullName));

    /// <summary>Gets the prefix with which a type is named when only the mappings of the stream are considered.</summary>
    /// <param name="clrNamespace">The CLR namespace of the type.</param>
    /// <param name="assemblyFullName">The full name of the assembly that defines the type.</param>
    /// <returns>The prefix, or null when no mapping holds the type.</returns>
    internal string GetMappedPrefix(string clrNamespace, string assemblyFullName)
    {
        var simpleName = SimpleName(assemblyFullName);
        foreach (var mapping in _mappings)
        {
            if (mapping.ClrNamespace == clrNamespace && SimpleName(mapping.AssemblyName) == simpleName)
            {
                return GetPrefix(mapping.XmlNamespace);
            }
        }

        return null;
    }

    /// <summary>Finds the type that a name stands for.</summary>
    /// <param name="prefix">The prefix of the name, or empty for the default namespace.</param>
    /// <param name="typeName">The name of the type without prefix.</param>
    /// <param name="assemblyName">Receives the full name of the assembly that defines the type, as the stream names it.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <returns>Whether the type was found.</returns>
    internal bool TryResolveType(string prefix, string typeName, out string assemblyName, out string typeFullName)
    {
        assemblyName = null;
        typeFullName = null;
        return TryGetNamespace(prefix, out var xmlNamespace)
            && TryResolveTypeInNamespace(xmlNamespace, typeName, out assemblyName, out typeFullName, out _);
    }

    /// <summary>Finds the type that a name stands for in a namespace.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="typeName">The name of the type without prefix.</param>
    /// <param name="assemblyName">Receives the full name of the assembly that defines the type, as the stream names it, or as the framework names it.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <param name="type">Receives the type.</param>
    /// <returns>Whether the type was found. The namespaces that the assemblies of the framework define resolve even when the stream has no record of the assembly.</returns>
    internal bool TryResolveTypeInNamespace(string xmlNamespace, string typeName, out string assemblyName, out string typeFullName, out Type type)
    {
        assemblyName = null;
        typeFullName = null;
        type = null;
        if (xmlNamespace is null)
        {
            return false;
        }

        ref var resolved = ref CollectionsMarshal.GetValueRefOrAddDefault(_resolved, (xmlNamespace, typeName), out var exists);
        if (!exists)
        {
            resolved = Resolve(xmlNamespace, typeName);
        }

        assemblyName = resolved.AssemblyName;
        typeFullName = resolved.TypeFullName;
        type = resolved.Type;
        return type is not null;
    }

    /// <summary>Gets the namespace that a prefix declares.</summary>
    /// <param name="prefix">The prefix, which is empty for the default namespace.</param>
    /// <param name="xmlNamespace">Receives the namespace.</param>
    /// <returns>Whether the stream declares the prefix.</returns>
    internal bool TryGetNamespace(string prefix, out string xmlNamespace)
    {
        foreach (var pair in _prefixes)
        {
            if (pair.Value == prefix)
            {
                xmlNamespace = pair.Key;
                return true;
            }
        }

        xmlNamespace = null;
        return false;
    }

    /// <summary>Finds a type in the CLR namespace of a mapping.</summary>
    /// <param name="mapping">The mapping.</param>
    /// <param name="typeName">The name of the type without namespace.</param>
    /// <param name="assemblyName">Receives the full name of the assembly.</param>
    /// <param name="type">Receives the type.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <returns>Whether the type exists.</returns>
    private static bool TryFind(Mapping mapping, string typeName, out string assemblyName, out string typeFullName, out Type type)
    {
        assemblyName = mapping.AssemblyName;
        typeFullName = mapping.ClrNamespace.Length == 0 ? typeName : $"{mapping.ClrNamespace}.{typeName}";
        type = FindType(assemblyName, typeFullName);
        return type is not null;
    }

    /// <summary>Finds a type in the first of the mappings that holds it.</summary>
    /// <param name="mappings">The mappings of one XML namespace.</param>
    /// <param name="typeName">The name of the type without namespace.</param>
    /// <param name="assemblyName">Receives the full name of the assembly.</param>
    /// <param name="typeFullName">Receives the full name of the type.</param>
    /// <param name="type">Receives the type.</param>
    /// <returns>Whether the type exists.</returns>
    private static bool TryFindIn(List<Mapping> mappings, string typeName, out string assemblyName, out string typeFullName, out Type type)
    {
        for (var i = 0; i < mappings.Count; i++)
        {
            if (TryFind(mappings[i], typeName, out assemblyName, out typeFullName, out type))
            {
                return true;
            }
        }

        assemblyName = null;
        typeFullName = null;
        type = null;
        return false;
    }

    /// <summary>Reads the namespace definitions of the assemblies that hold the known types.</summary>
    /// <returns>The mappings by XML namespace.</returns>
    private static Dictionary<string, List<Mapping>> CreateKnownDefinitions()
    {
        Dictionary<string, List<Mapping>> known = [];
        foreach (var assembly in BamlMapTable.GetKnownAssemblies())
        {
            foreach (var definition in GetDefinitions(assembly))
            {
                ref var mappings = ref CollectionsMarshal.GetValueRefOrAddDefault(known, definition.XmlNamespace, out _);
                (mappings ??= []).Add(new(definition.XmlNamespace, definition.ClrNamespace, assembly.FullName ?? string.Empty));
            }
        }

        return known;
    }

    /// <summary>Gets an assembly by the full name that a stream gives it.</summary>
    /// <param name="assemblyName">The full name of the assembly.</param>
    /// <returns>The assembly. While reflection discovery is off it is the registered assembly with the same simple name, or null when none is registered.</returns>
    private static Assembly LoadAssembly(string assemblyName)
    {
        // WPF 11 emits these full identities even for a page that uses only built-in controls.
        // RPF ships the corresponding framework assemblies with the 10.0.0.0 identity.
        const string presentationIdentity = ", Version=11.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
        const string systemIdentity = ", Version=11.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        switch (assemblyName)
        {
            case PresentationFrameworkAssembly + presentationIdentity:
                return typeof(FrameworkElement).Assembly;
            case $"PresentationCore{presentationIdentity}":
                return typeof(UIElement).Assembly;
            case $"WindowsBase{presentationIdentity}":
                return typeof(DependencyObject).Assembly;
            case XamlAssembly + systemIdentity:
                return typeof(System.Xaml.XamlType).Assembly;
        }

        if (assemblyName == $"System.Windows.Controls.Ribbon{systemIdentity}")
        {
            assemblyName = "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        }

        if (RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            var known = BamlMapTable.GetKnownAssemblies();
            for (var index = 0; index < known.Length; index++)
            {
                if (string.Equals(assemblyName, known[index].FullName, StringComparison.Ordinal))
                {
                    return known[index];
                }
            }

            return Assembly.Load(assemblyName);
        }

        var simpleName = SimpleName(assemblyName);
        var registered = RPF.XamlSchemaTypeRegistry.GetRegisteredAssemblies();
        for (var i = 0; i < registered.Length; i++)
        {
            if (string.Equals(registered[i].GetName().Name, simpleName, StringComparison.Ordinal))
            {
                return registered[i];
            }
        }

        return null;
    }

    /// <summary>Gets the namespace definitions of an assembly.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The attributes of the assembly, or the registered ones while reflection discovery is off.</returns>
    private static XmlnsDefinitionAttribute[] GetDefinitions(Assembly assembly) =>
        RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? [.. assembly.GetCustomAttributes<XmlnsDefinitionAttribute>()]
            : RPF.XamlSchemaTypeRegistry.GetRegisteredDefinitions(assembly);

    /// <summary>Finds the type that a name stands for in a namespace, without the cache.</summary>
    /// <param name="xmlNamespace">The XML namespace.</param>
    /// <param name="typeName">The name of the type without prefix.</param>
    /// <returns>The type, with a null type when it was not found.</returns>
    private ResolvedType Resolve(string xmlNamespace, string typeName)
    {
        string assemblyName;
        string typeFullName;
        Type type;
        foreach (var mapping in _mappings)
        {
            if (mapping.XmlNamespace == xmlNamespace && TryFind(mapping, typeName, out assemblyName, out typeFullName, out type))
            {
                return new(assemblyName, typeFullName, type);
            }
        }

        EnsureDefinitions();
        if (_forward.TryGetValue(xmlNamespace, out var definitions) && TryFindIn(definitions, typeName, out assemblyName, out typeFullName, out type))
        {
            return new(assemblyName, typeFullName, type);
        }

        return s_knownDefinitions.Value.TryGetValue(xmlNamespace, out var known) && TryFindIn(known, typeName, out assemblyName, out typeFullName, out type)
            ? new(assemblyName, typeFullName, type)
            : default;
    }

    /// <summary>Gets the prefix of the first declared namespace that defines a CLR namespace of an assembly of the stream.</summary>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="simpleName">The simple name of the assembly.</param>
    /// <returns>The prefix, or an empty string.</returns>
    private string GetDefinitionPrefix(string clrNamespace, string simpleName)
    {
        EnsureDefinitions();
        if (!_reverse.TryGetValue(clrNamespace + KeySeparator + simpleName, out var namespaces))
        {
            return string.Empty;
        }

        foreach (var xmlNamespace in namespaces)
        {
            if (_prefixes.TryGetValue(xmlNamespace, out var prefix))
            {
                return prefix;
            }
        }

        return string.Empty;
    }

    /// <summary>Reads the namespace definitions of the assemblies of the stream when that has not been done.</summary>
    private void EnsureDefinitions()
    {
        if (_reverse is not null && _forward is not null)
        {
            return;
        }

        _reverse = [];
        _forward = [];
        for (var index = 0; index < _assemblies.Count; index++)
        {
            var entry = _assemblies[index];
            AddDefinitions(entry.Name, entry.Assembly);
        }
    }

    /// <summary>Adds the namespace definitions of an assembly.</summary>
    /// <param name="assemblyName">The full name of the assembly as the stream names it.</param>
    /// <param name="assembly">The assembly resolved when reading the record.</param>
    private void AddDefinitions(string assemblyName, Assembly assembly)
    {
        var simpleName = SimpleName(assemblyName);
        foreach (var definition in GetDefinitions(assembly))
        {
            ref var namespaces = ref CollectionsMarshal.GetValueRefOrAddDefault(_reverse, definition.ClrNamespace + KeySeparator + simpleName, out _);
            (namespaces ??= []).Add(definition.XmlNamespace);
            ref var mappings = ref CollectionsMarshal.GetValueRefOrAddDefault(_forward, definition.XmlNamespace, out _);
            (mappings ??= []).Add(new(definition.XmlNamespace, definition.ClrNamespace, assemblyName));
        }
    }

    /// <summary>A mapping of an XML namespace to a CLR namespace of an assembly.</summary>
    /// <param name="XmlNamespace">The XML namespace.</param>
    /// <param name="ClrNamespace">The CLR namespace.</param>
    /// <param name="AssemblyName">The full name of the assembly.</param>
    private readonly record struct Mapping(string XmlNamespace, string ClrNamespace, string AssemblyName);

    /// <summary>A type that was looked up.</summary>
    /// <param name="AssemblyName">The full name of the assembly, as the stream or the framework names it.</param>
    /// <param name="TypeFullName">The full name of the type.</param>
    /// <param name="Type">The type, or null when it was not found.</param>
    private readonly record struct ResolvedType(string AssemblyName, string TypeFullName, Type Type);
}

#nullable restore annotations
