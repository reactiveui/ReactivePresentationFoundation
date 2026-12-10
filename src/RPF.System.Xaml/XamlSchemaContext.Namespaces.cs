// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Markup;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides namespace discovery for the schema context.</summary>
public partial class XamlSchemaContext
{
    /// <summary>The cached enumeration results, including empty collections.</summary>
    private readonly ConcurrentDictionary<string, ICollection<XamlType>> _namespaceTypes = new(StringComparer.Ordinal);

    /// <summary>The cached CLR namespace assembly resolutions, including null.</summary>
    private readonly ConcurrentDictionary<string, Assembly[]> _clrAssemblies = new(StringComparer.Ordinal);

    /// <summary>The preferred prefixes discovered or generated so far.</summary>
    private readonly ConcurrentDictionary<string, string> _prefixes = new(StringComparer.Ordinal);

    /// <summary>The latest immutable namespace enumeration snapshot.</summary>
    private NamespaceSnapshot _namespaceSnapshot;

    /// <summary>Gets the XML namespaces defined by assemblies in this context.</summary>
    /// <returns>An immutable namespace snapshot.</returns>
    public virtual IEnumerable<string> GetAllXamlNamespaces()
    {
        var assemblies = new List<Assembly>();
        var namespaces = new List<string>();
        foreach (Assembly assembly in GetAssemblies())
        {
            bool mapped = false;
            foreach (var definition in GetDefinitions(assembly))
            {
                mapped = true;
                if (!namespaces.Contains(definition.XmlNamespace))
                {
                    namespaces.Add(definition.XmlNamespace);
                }
            }

            if (mapped)
            {
                assemblies.Add(assembly);
            }
        }

        var snapshot = System.Threading.Volatile.Read(ref _namespaceSnapshot);
        if (snapshot?.Matches(assemblies) == true)
        {
            return snapshot.Value;
        }

        IEnumerable<string> result = namespaces.AsReadOnly();
        var published = System.Threading.Interlocked.CompareExchange(ref _namespaceSnapshot, new(assemblies, result), snapshot);
        return published?.Matches(assemblies) == true ? published.Value : result;
    }

    /// <summary>Gets all types defined in a XAML namespace.</summary>
    /// <param name="xamlNamespace">The namespace URI.</param>
    /// <returns>An immutable collection of descriptors.</returns>
    public virtual ICollection<XamlType> GetAllXamlTypes(string xamlNamespace)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace, "key");
        if (_namespaceTypes.TryGetValue(xamlNamespace, out var cached))
        {
            return cached;
        }

        var result = new List<XamlType>();
        bool bound = false;
        foreach (var binding in GetNamespaceBindings(xamlNamespace))
        {
            bound = true;
            AddNamespaceTypes(result, binding.Assembly, binding.ClrNamespace);
        }

        if (!bound)
        {
            ThrowIfNotRegistered(xamlNamespace);
        }

        return _namespaceTypes.GetOrAdd(xamlNamespace, result.AsReadOnly());
    }

    /// <summary>Gets the preferred prefix for a namespace URI.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <returns>The declared or generated prefix.</returns>
    public virtual string GetPreferredPrefix(string xmlns)
    {
        ArgumentNullException.ThrowIfNull(xmlns);
        string prefix = null;
        foreach (Assembly assembly in GetAssemblies())
        {
            foreach (var attribute in GetPrefixes(assembly))
            {
                if (attribute.XmlNamespace == xmlns)
                {
                    prefix = prefix is null ? attribute.Prefix : ChoosePrefix(prefix, attribute.Prefix);
                }
            }
        }

        prefix ??= GeneratePrefix(xmlns);
        return _prefixes.AddOrUpdate(xmlns, static (_, candidate) => candidate, static (_, existing, candidate) => ChoosePrefix(existing, candidate), prefix);
    }

    /// <summary>Finds a known namespace compatible with the supplied namespace.</summary>
    /// <param name="xamlNamespace">The requested namespace.</param>
    /// <param name="compatibleNamespace">The compatible namespace, or null.</param>
    /// <returns>Whether the resulting namespace exists.</returns>
    public virtual bool TryGetCompatibleXamlNamespace(string xamlNamespace, out string compatibleNamespace)
    {
        ArgumentNullException.ThrowIfNull(xamlNamespace);
        if (_compatibleNamespaces.TryGetValue(xamlNamespace, out compatibleNamespace))
        {
            return true;
        }

        compatibleNamespace = FindCompatibleNamespace(xamlNamespace) ?? xamlNamespace;
        using var bindings = GetNamespaceBindings(compatibleNamespace).GetEnumerator();
        if (bindings.MoveNext())
        {
            compatibleNamespace = _compatibleNamespaces.GetOrAdd(xamlNamespace, compatibleNamespace);
            return true;
        }

        compatibleNamespace = null;
        return false;
    }

    /// <summary>Parses the CLR namespace URI grammar.</summary>
    /// <param name="uri">The URI to parse.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="assemblyName">The optional assembly identity.</param>
    /// <returns>Whether the URI is a CLR namespace URI.</returns>
    internal static bool TryParseClrNamespace(string uri, out string clrNamespace, out string assemblyName)
    {
        clrNamespace = null;
        assemblyName = null;
        const string start = "clr-namespace:";
        if (!uri.StartsWith(start, StringComparison.Ordinal))
        {
            return false;
        }

        int separator = uri.IndexOf(';');
        if (separator < 0)
        {
            clrNamespace = uri[start.Length..];
            return true;
        }

        const string assembly = ";assembly=";
        if (!uri.AsSpan(separator).StartsWith(assembly, StringComparison.Ordinal))
        {
            return false;
        }

        clrNamespace = uri[start.Length..separator];
        assemblyName = uri[(separator + assembly.Length)..];
        return true;
    }

    /// <summary>Gets the namespace list for a CLR type.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The immutable namespace list.</returns>
    internal IList<string> GetXamlNamespaces(Type type)
    {
        var result = new List<string>();
        if (XamlLanguage.IsBuiltInType(type))
        {
            result.Add(XamlLanguage.Xaml2006Namespace);
        }

        foreach (var attribute in GetDefinitions(type.Assembly))
        {
            if (attribute.ClrNamespace == (type.Namespace ?? string.Empty) && !result.Contains(attribute.XmlNamespace))
            {
                result.Add(attribute.XmlNamespace);
            }
        }

        string assemblyName = FullyQualifyAssemblyNamesInClrNamespaces ? type.Assembly.FullName : type.Assembly.GetName().Name;
        result.Add($"clr-namespace:{type.Namespace};assembly={assemblyName}");
        return result.AsReadOnly();
    }

    /// <summary>Reads namespace definitions declared on an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The namespace definitions.</returns>
    private static IEnumerable<XmlnsDefinitionAttribute> GetDefinitions(Assembly assembly) =>
        RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled
            ? assembly.GetCustomAttributes<XmlnsDefinitionAttribute>()
            : RPF.XamlSchemaTypeRegistry.GetRegisteredDefinitions(assembly);

    /// <summary>Reads preferred prefixes declared on an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The prefix declarations.</returns>
    private static IEnumerable<XmlnsPrefixAttribute> GetPrefixes(Assembly assembly) =>
        RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled
            ? assembly.GetCustomAttributes<XmlnsPrefixAttribute>()
            : RPF.XamlSchemaTypeRegistry.GetRegisteredPrefixes(assembly);

    /// <summary>Reads namespace compatibility declarations on an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The compatibility declarations.</returns>
    private static IEnumerable<XmlnsCompatibleWithAttribute> GetCompatibilities(Assembly assembly) =>
        RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled
            ? assembly.GetCustomAttributes<XmlnsCompatibleWithAttribute>()
            : RPF.XamlSchemaTypeRegistry.GetRegisteredCompatibilities(assembly);

    /// <summary>Chooses the shortest prefix, with an ordinal tie break.</summary>
    /// <param name="first">The first prefix.</param>
    /// <param name="second">The second prefix.</param>
    /// <returns>The preferred prefix.</returns>
    private static string ChoosePrefix(string first, string second)
    {
        if (first.Length != second.Length)
        {
            return first.Length < second.Length ? first : second;
        }

        return string.CompareOrdinal(first, second) < 0 ? first : second;
    }

    /// <summary>Generates a prefix from a CLR namespace URI.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <returns>The generated prefix.</returns>
    private static string GeneratePrefix(string xmlns)
    {
        if (xmlns == XamlLanguage.Xaml2006Namespace)
        {
            return "x";
        }

        if (!TryParseClrNamespace(xmlns, out string clrNamespace, out string assemblyName))
        {
            return "p";
        }

        if (string.IsNullOrEmpty(assemblyName))
        {
            return "local";
        }

        var prefix = new StringBuilder();
        foreach (string segment in clrNamespace.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            _ = prefix.Append(char.ToLowerInvariant(segment[0]));
        }

        string result = prefix.ToString();
        if (result.Length == 0)
        {
            return "local";
        }

        return result is "x" or "xml" ? "p" : result;
    }

    /// <summary>Resolves a CLR type and closes any generic arguments.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="name">The XAML type name.</param>
    /// <param name="arguments">The CLR generic arguments.</param>
    /// <param name="extensionFallback">Whether to search the Extension-suffixed name.</param>
    /// <returns>The CLR type, or null.</returns>
    private static Type ResolveType(Assembly assembly, string clrNamespace, string name, Type[] arguments, bool extensionFallback)
    {
        int arrayStart = name.IndexOf('[', StringComparison.Ordinal);
        if (arrayStart < 0)
        {
            return ResolveNonArrayType(assembly, clrNamespace, name, arguments, extensionFallback);
        }

        if (arguments.Length == 0)
        {
            return ResolveNonGenericArrayType(assembly, clrNamespace, name, arrayStart, extensionFallback);
        }

        Type type = ResolveNonArrayType(assembly, clrNamespace, name[..arrayStart], arguments, extensionFallback);
        return ResolveArraySuffixes(type, name, arrayStart, allowNonVector: false);
    }

    /// <summary>Resolves a nongeneric array while retaining normal CLR lookup by default.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The declaring CLR namespace.</param>
    /// <param name="name">The XAML name including array suffixes.</param>
    /// <param name="arrayStart">The first array suffix.</param>
    /// <param name="extensionFallback">Whether to search the extension name.</param>
    /// <returns>The resolved array type, or null.</returns>
    private static Type ResolveNonGenericArrayType(Assembly assembly, string clrNamespace, string name, int arrayStart, bool extensionFallback)
    {
        Type[] noArguments = [];
        if (RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled && RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled)
        {
            return ResolveNonArrayType(assembly, clrNamespace, name, noArguments, extensionFallback);
        }

        if (!RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled)
        {
            var exact = ResolveNonArrayType(assembly, clrNamespace, name, noArguments, extensionFallback);
            if (exact is not null)
            {
                return exact;
            }
        }

        var end = arrayStart;
        while (end < name.Length)
        {
            if (ReadArrayRank(name, ref end, allowNonVector: true) == 0)
            {
                return null;
            }
        }

        Type type = ResolveNonArrayType(assembly, clrNamespace, name[..arrayStart], noArguments, extensionFallback);
        return ResolveArraySuffixes(type, name, arrayStart, allowNonVector: true);
    }

    /// <summary>Applies array suffixes in order to a resolved CLR element type.</summary>
    /// <param name="type">The element type, or null.</param>
    /// <param name="name">The complete XAML name.</param>
    /// <param name="arrayStart">The next suffix position.</param>
    /// <param name="allowNonVector">Whether rank-one non-vector suffixes are accepted.</param>
    /// <returns>The resolved array type, or null.</returns>
    private static Type ResolveArraySuffixes(Type type, string name, int arrayStart, bool allowNonVector)
    {
        while (type is not null && arrayStart < name.Length)
        {
            int rank = ReadArrayRank(name, ref arrayStart, allowNonVector);
            if (rank == 0)
            {
                return null;
            }

            type = RuntimeFeature.IsDynamicCodeSupported && RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled
                ? MakeArrayWithReflection(type, rank)
                : RPF.XamlSchemaTypeRegistry.MakeArray(type, rank);
        }

        return type;
    }

    /// <summary>Constructs the requested array shape using runtime reflection.</summary>
    /// <param name="type">The array element type.</param>
    /// <param name="rank">The rank, where one means a vector and minus one means a rank-one non-vector.</param>
    /// <returns>The constructed array type.</returns>
    [RequiresDynamicCode("Constructing an array type at run time needs code that Native AOT may not have generated.")]
    private static Type MakeArrayWithReflection(Type type, int rank) => rank switch
    {
        -1 => type.MakeArrayType(1),
        1 => type.MakeArrayType(),
        _ => type.MakeArrayType(rank),
    };

    /// <summary>Reads one array-rank suffix after a type name.</summary>
    /// <param name="name">The type name with array suffixes.</param>
    /// <param name="position">The current suffix position.</param>
    /// <param name="allowNonVector">Whether rank-one non-vector suffixes are accepted.</param>
    /// <returns>The array rank, minus one for a rank-one non-vector, or zero for invalid syntax.</returns>
    private static int ReadArrayRank(string name, ref int position, bool allowNonVector)
    {
        char first = name[position];
        position++;
        if (first != '[')
        {
            return 0;
        }

        int rank = 1;
        bool nonVector = false;
        while (position < name.Length && name[position] != ']')
        {
            char value = name[position];
            position++;
            if (!AcceptArrayRankCharacter(value, allowNonVector, ref rank, ref nonVector))
            {
                return 0;
            }
        }

        if (position == name.Length)
        {
            return 0;
        }

        position++;
        return nonVector ? -1 : rank;
    }

    /// <summary>Reads a separator or non-vector marker within an array suffix.</summary>
    /// <param name="value">The next suffix character.</param>
    /// <param name="allowNonVector">Whether the non-vector marker is permitted.</param>
    /// <param name="rank">The rank accumulated so far.</param>
    /// <param name="nonVector">Whether the non-vector marker was seen.</param>
    /// <returns>Whether the character is valid in this suffix.</returns>
    private static bool AcceptArrayRankCharacter(char value, bool allowNonVector, ref int rank, ref bool nonVector)
    {
        if (value == ',' && !nonVector)
        {
            rank++;
            return true;
        }

        if (value == '*' && allowNonVector && rank == 1 && !nonVector)
        {
            nonVector = true;
            return true;
        }

        return char.IsWhiteSpace(value);
    }

    /// <summary>Resolves a CLR type name before generic array suffixes are applied.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="name">The type name without array suffixes.</param>
    /// <param name="arguments">The CLR generic arguments.</param>
    /// <param name="extensionFallback">Whether to search the Extension-suffixed name.</param>
    /// <returns>The resolved CLR type, or null.</returns>
    private static Type ResolveNonArrayType(Assembly assembly, string clrNamespace, string name, Type[] arguments, bool extensionFallback)
    {
        string clrName = string.IsNullOrEmpty(clrNamespace) ? name : $"{clrNamespace}.{name}";
        string arity = arguments.Length > 0 ? $"`{arguments.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)}" : string.Empty;
        string lookupName = extensionFallback ? $"{clrName}Extension{arity}" : clrName + arity;
        Type type = FindClrType(assembly, clrNamespace, lookupName);
        type ??= extensionFallback && arguments.Length == 0 ? GetLanguageFallback(assembly, clrNamespace, name) : null;

        return type is null || arguments.Length == 0 ? type : CloseGeneric(type, arguments);
    }

    /// <summary>Closes a generic type definition with reflection when reflection and dynamic code are available, otherwise through the registry.</summary>
    /// <param name="type">The open generic type.</param>
    /// <param name="arguments">The generic arguments.</param>
    /// <returns>The closed type.</returns>
    private static Type CloseGeneric(Type type, Type[] arguments) =>
        RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled && RuntimeFeature.IsDynamicCodeSupported && RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled
            ? type.MakeGenericType(arguments)
            : RPF.XamlSchemaTypeRegistry.CloseGeneric(type, arguments);

    /// <summary>Finds a CLR type through reflection or a complete registered namespace manifest.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The declaring CLR namespace.</param>
    /// <param name="name">The full CLR type name.</param>
    /// <returns>The resolved type, or null.</returns>
    private static Type FindClrType(Assembly assembly, string clrNamespace, string name) =>
        RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled
            ? assembly.GetType(name)
            : RPF.XamlSchemaTypeRegistry.FindType(assembly, clrNamespace, name);

    /// <summary>Returns language aliases supported by the framework assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    /// <param name="name">The XAML type name.</param>
    /// <returns>The mapped type, or null.</returns>
    private static Type GetLanguageFallback(Assembly assembly, string clrNamespace, string name) =>
        assembly == typeof(XamlLanguage).Assembly && clrNamespace == "System.Windows.Markup"
            ? name switch
            {
                "Member" => typeof(MemberDefinition),
                "Property" => typeof(PropertyDefinition),
                _ => null,
            }
            : null;

    /// <summary>Reports a namespace that no registered assembly maps, when schema lookup relies on registrations.</summary>
    /// <param name="xamlNamespace">The requested namespace URI.</param>
    /// <exception cref="XamlSchemaException">Schema lookup is registered-only and nothing registers the namespace.</exception>
    private static void ThrowIfNotRegistered(string xamlNamespace)
    {
        if (RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled ||
            XamlLanguage.XamlNamespaces.Contains(xamlNamespace) ||
            XamlLanguage.XmlNamespaces.Contains(xamlNamespace))
        {
            return;
        }

        throw new XamlSchemaException(
            $"The XAML namespace '{xamlNamespace}' is not registered. Register the assembly that maps it with " +
            "RPF.XamlSchemaTypeRegistry.RegisterXmlnsAttributes and RegisterNamespace, or build the assembly with the RPF registration generator.");
    }

    /// <summary>Finds a single compatibility mapping and detects conflicting declarations.</summary>
    /// <param name="xamlNamespace">The requested namespace.</param>
    /// <returns>The mapped namespace, or null.</returns>
    private string FindCompatibleNamespace(string xamlNamespace)
    {
        string result = null;
        foreach (Assembly assembly in GetAssemblies())
        {
            foreach (var mapping in GetCompatibilityMappings(assembly))
            {
                if (mapping.Key == xamlNamespace)
                {
                    if (result is not null && result != mapping.Value)
                    {
                        throw new XamlSchemaException($"Assemblies declare conflicting compatible namespaces for {xamlNamespace}.");
                    }

                    result = mapping.Value;
                }
            }
        }

        return result;
    }

    /// <summary>Validates compatibility declarations within one assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The valid compatibility mappings.</returns>
    private Dictionary<string, string> GetCompatibilityMappings(Assembly assembly)
    {
        var mappings = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            foreach (var attribute in GetCompatibilities(assembly))
            {
                if (!mappings.TryAdd(attribute.OldNamespace, attribute.NewNamespace))
                {
                    throw new XamlSchemaException($"Assembly {assembly.FullName} declares duplicate compatible namespaces for {attribute.OldNamespace}.");
                }
            }
        }
        catch (XamlSchemaException) when (_referenceAssemblies is null)
        {
            mappings.Clear();
        }

        return mappings;
    }

    /// <summary>Adds the descriptors of the types a CLR namespace holds, from the assembly or from its registered manifest.</summary>
    /// <param name="result">The descriptors collected so far.</param>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The CLR namespace.</param>
    private void AddNamespaceTypes(List<XamlType> result, Assembly assembly, string clrNamespace)
    {
        if (!RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled)
        {
            foreach (var type in RPF.XamlSchemaTypeRegistry.GetManifest(assembly, clrNamespace).Values)
            {
                result.Add(GetXamlType(type));
            }

            return;
        }

        foreach (Type type in assembly.GetTypes())
        {
            if (type.Namespace == clrNamespace)
            {
                result.Add(GetXamlType(type));
            }
        }
    }

    /// <summary>Resolves the assembly of a CLR namespace URI, remembering the answer for this context.</summary>
    /// <param name="xmlns">The CLR namespace URI.</param>
    /// <param name="assemblyName">The assembly identity in the URI.</param>
    /// <returns>The assembly, or null.</returns>
    private Assembly ResolveClrAssembly(string xmlns, string assemblyName)
    {
        if (_clrAssemblies.TryGetValue(xmlns, out var cached))
        {
            return cached[0];
        }

        Assembly assembly = OnAssemblyResolve(assemblyName);

        // An assembly that registers later must still be found by this context, so a missing one is not remembered in registered mode.
        return assembly is null && !RPF.XamlSchemaTypeRegistry.ReflectionFallbackEnabled ? null : _clrAssemblies.GetOrAdd(xmlns, [assembly])[0];
    }

    /// <summary>Resolves a name against the bindings of a XAML namespace, allowing the Extension suffix.</summary>
    /// <param name="bindings">The assembly and CLR namespace bindings of the XAML namespace.</param>
    /// <param name="name">The type name.</param>
    /// <param name="arguments">The generic arguments.</param>
    /// <returns>The resolved descriptor, or null.</returns>
    private XamlType ResolveWithExtensionFallback(List<(Assembly Assembly, string ClrNamespace)> bindings, string name, Type[] arguments)
    {
        foreach (var binding in bindings)
        {
            Type type = ResolveType(binding.Assembly, binding.ClrNamespace, name, arguments, extensionFallback: true);
            if (type is not null)
            {
                return GetXamlType(type);
            }
        }

        return null;
    }

    /// <summary>Enumerates assemblies and CLR namespaces bound to a XAML namespace.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <returns>The assembly and CLR namespace bindings.</returns>
    private IEnumerable<(Assembly Assembly, string ClrNamespace)> GetNamespaceBindings(string xmlns)
    {
        if (TryParseClrNamespace(xmlns, out string clrNamespace, out string assemblyName))
        {
            Assembly assembly = ResolveClrAssembly(xmlns, assemblyName);
            if (assembly is not null)
            {
                yield return (assembly, clrNamespace);
            }
        }
        else
        {
            foreach (Assembly assembly in GetAssemblies())
            {
                foreach (var definition in GetDefinitions(assembly))
                {
                    if (definition.XmlNamespace == xmlns)
                    {
                        yield return (assembly, definition.ClrNamespace);
                    }
                }
            }
        }
    }

    /// <summary>Stores namespace strings with weak references to their declaring assemblies.</summary>
    private sealed class NamespaceSnapshot
    {
        /// <summary>The assemblies contributing namespace definitions.</summary>
        private readonly WeakReference[] _assemblies;

        /// <summary>Initializes a new instance of the <see cref="NamespaceSnapshot"/> class.</summary>
        /// <param name="assemblies">The contributing assemblies.</param>
        /// <param name="value">The immutable namespace list.</param>
        internal NamespaceSnapshot(List<Assembly> assemblies, IEnumerable<string> value)
        {
            _assemblies = new WeakReference[assemblies.Count];
            for (int i = 0; i < assemblies.Count; i++)
            {
                _assemblies[i] = new(assemblies[i]);
            }

            Value = value;
        }

        /// <summary>Gets the immutable namespace list.</summary>
        internal IEnumerable<string> Value { get; }

        /// <summary>Determines whether the same contributing assemblies remain loaded.</summary>
        /// <param name="assemblies">The current contributing assemblies.</param>
        /// <returns>Whether this snapshot remains current.</returns>
        internal bool Matches(List<Assembly> assemblies)
        {
            if (_assemblies.Length != assemblies.Count)
            {
                return false;
            }

            for (int i = 0; i < assemblies.Count; i++)
            {
                if (!ReferenceEquals(_assemblies[i].Target, assemblies[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
