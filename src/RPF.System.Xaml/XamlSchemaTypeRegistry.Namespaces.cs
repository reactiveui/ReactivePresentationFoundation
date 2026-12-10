// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace RPF;

/// <summary>Registers the XAML namespace manifests of assemblies for registered-only schema lookup.</summary>
public static partial class XamlSchemaTypeRegistry
{
    /// <summary>The namespace declarations registered for each assembly.</summary>
    private static readonly Dictionary<Assembly, XmlnsEntry> XmlnsEntries = [];

    /// <summary>The assemblies known to the registry, so that repeated registration does not copy the snapshot.</summary>
    private static readonly HashSet<Assembly> KnownAssemblies = [];

    /// <summary>The type manifests that are built on first use.</summary>
    private static readonly Dictionary<(Assembly Assembly, string Namespace), Func<Type[]>> PendingManifests = [];

    /// <summary>The latest immutable snapshot of the known assemblies, in registration order.</summary>
    private static Assembly[] _assemblies = [];

    /// <summary>Registers the namespace declarations of an assembly.</summary>
    /// <param name="assembly">The assembly that declares the attributes.</param>
    /// <param name="attributes">The <see cref="XmlnsDefinitionAttribute"/>, <see cref="XmlnsPrefixAttribute"/> and
    /// <see cref="XmlnsCompatibleWithAttribute"/> instances the assembly declares.</param>
    /// <remarks>Registered-only schema lookup reads these instead of the assembly's custom attributes. A repeated call adds the
    /// declarations that are not registered yet. The RPF registration generator calls this at module initialization for every
    /// assembly that declares one of the attributes. The registry keeps the assembly alive for the lifetime of the process.</remarks>
    public static void RegisterXmlnsAttributes(Assembly assembly, params Attribute[] attributes)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(attributes);
        var definitions = new List<XmlnsDefinitionAttribute>(attributes.Length);
        var prefixes = new List<XmlnsPrefixAttribute>();
        var compatibilities = new List<XmlnsCompatibleWithAttribute>();
        foreach (var attribute in attributes)
        {
            if (attribute is XmlnsDefinitionAttribute definition)
            {
                definitions.Add(definition);
            }
            else if (attribute is XmlnsPrefixAttribute prefix)
            {
                prefixes.Add(prefix);
            }
            else if (attribute is XmlnsCompatibleWithAttribute compatibility)
            {
                compatibilities.Add(compatibility);
            }
            else
            {
                throw new ArgumentException("Only XmlnsDefinition, XmlnsPrefix and XmlnsCompatibleWith attributes can be registered.", nameof(attributes));
            }
        }

        lock (Gate)
        {
            _ = XmlnsEntries.TryGetValue(assembly, out var existing);
            XmlnsEntries[assembly] = XmlnsEntry.Merge(existing, definitions, prefixes, compatibilities);
            NoteAssembly(assembly);
        }
    }

    /// <summary>Registers the complete set of CLR types of one assembly namespace, to be built when schema lookup first needs it.</summary>
    /// <param name="assembly">The assembly searched by schema lookup, including its type forwarders.</param>
    /// <param name="clrNamespace">The exact CLR namespace, or an empty string for the global namespace.</param>
    /// <param name="types">Returns all types the schema may look up in this namespace, including open generic definitions.</param>
    /// <remarks>The array has the meaning documented for <see cref="RegisterNamespace(Assembly, string, Type[])"/>. The callback runs
    /// at most once per namespace, on the first lookup that needs the manifest. A manifest that an explicit registration published
    /// earlier is kept, and an explicit registration replaces a callback that has not run yet.</remarks>
    public static void RegisterNamespace(Assembly assembly, string clrNamespace, Func<Type[]> types)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(clrNamespace);
        ArgumentNullException.ThrowIfNull(types);
        lock (Gate)
        {
            NoteAssembly(assembly);
            var key = (assembly, clrNamespace);
            if (NamespaceTypes.ContainsKey(key))
            {
                return;
            }

            PendingManifests[key] = types;
        }
    }

    /// <summary>Gets the assemblies registered for schema lookup.</summary>
    /// <returns>An immutable snapshot, in registration order.</returns>
    internal static Assembly[] GetRegisteredAssemblies() => Volatile.Read(ref _assemblies);

    /// <summary>Gets the namespace definitions registered for an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The registered definitions, or an empty array.</returns>
    internal static XmlnsDefinitionAttribute[] GetRegisteredDefinitions(Assembly assembly)
    {
        lock (Gate)
        {
            return XmlnsEntries.TryGetValue(assembly, out var entry) ? entry.Definitions : [];
        }
    }

    /// <summary>Gets the preferred prefixes registered for an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The registered prefixes, or an empty array.</returns>
    internal static XmlnsPrefixAttribute[] GetRegisteredPrefixes(Assembly assembly)
    {
        lock (Gate)
        {
            return XmlnsEntries.TryGetValue(assembly, out var entry) ? entry.Prefixes : [];
        }
    }

    /// <summary>Gets the namespace compatibility declarations registered for an assembly.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <returns>The registered declarations, or an empty array.</returns>
    internal static XmlnsCompatibleWithAttribute[] GetRegisteredCompatibilities(Assembly assembly)
    {
        lock (Gate)
        {
            return XmlnsEntries.TryGetValue(assembly, out var entry) ? entry.Compatibilities : [];
        }
    }

    /// <summary>Gets the published manifest of a CLR namespace, building it from its registered callback when needed.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The declaring CLR namespace.</param>
    /// <returns>The manifest, keyed by full CLR type name.</returns>
    /// <exception cref="XamlSchemaException">No manifest is registered for the namespace.</exception>
    internal static Dictionary<string, Type> GetManifest(Assembly assembly, string clrNamespace)
    {
        lock (Gate)
        {
            var key = (assembly, clrNamespace);
            if (NamespaceTypes.TryGetValue(key, out var manifest))
            {
                return manifest;
            }

            if (PendingManifests.TryGetValue(key, out var factory))
            {
                manifest = BuildManifest(clrNamespace, factory());
                NamespaceTypes.Add(key, manifest);
                _ = PendingManifests.Remove(key);
                return manifest;
            }
        }

        throw new XamlSchemaException(
            $"The CLR namespace '{clrNamespace}' of assembly '{assembly.FullName}' is not registered for XAML schema lookup. " +
            "Register it with RPF.XamlSchemaTypeRegistry.RegisterNamespace, or build the assembly with the RPF registration generator.");
    }

    /// <summary>Adds an assembly to the known set and refreshes the snapshot.</summary>
    /// <param name="assembly">The assembly to record; the caller holds the registry lock.</param>
    private static void NoteAssembly(Assembly assembly)
    {
        if (!KnownAssemblies.Add(assembly))
        {
            return;
        }

        var snapshot = new Assembly[_assemblies.Length + 1];
        _assemblies.CopyTo(snapshot, 0);
        snapshot[^1] = assembly;
        Volatile.Write(ref _assemblies, snapshot);
    }

    /// <summary>The namespace declarations registered for one assembly.</summary>
    /// <param name="Definitions">The XML namespace to CLR namespace mappings.</param>
    /// <param name="Prefixes">The preferred prefixes.</param>
    /// <param name="Compatibilities">The namespace compatibility declarations.</param>
    private sealed record XmlnsEntry(
        XmlnsDefinitionAttribute[] Definitions,
        XmlnsPrefixAttribute[] Prefixes,
        XmlnsCompatibleWithAttribute[] Compatibilities)
    {
        /// <summary>Adds the declarations that the existing entry does not hold yet.</summary>
        /// <param name="existing">The entry registered earlier, or null.</param>
        /// <param name="definitions">The definitions to add.</param>
        /// <param name="prefixes">The prefixes to add.</param>
        /// <param name="compatibilities">The compatibility declarations to add.</param>
        /// <returns>A new entry holding the union.</returns>
        internal static XmlnsEntry Merge(
            XmlnsEntry? existing,
            List<XmlnsDefinitionAttribute> definitions,
            List<XmlnsPrefixAttribute> prefixes,
            List<XmlnsCompatibleWithAttribute> compatibilities)
        {
            return new(
                MergeDefinitions(existing?.Definitions ?? [], definitions),
                MergePrefixes(existing?.Prefixes ?? [], prefixes),
                MergeCompatibilities(existing?.Compatibilities ?? [], compatibilities));
        }

        /// <summary>Appends the definitions that the existing array does not hold.</summary>
        /// <param name="existing">The definitions registered earlier.</param>
        /// <param name="added">The definitions to add.</param>
        /// <returns>The union, in registration order.</returns>
        private static XmlnsDefinitionAttribute[] MergeDefinitions(XmlnsDefinitionAttribute[] existing, List<XmlnsDefinitionAttribute> added)
        {
            var merged = new List<XmlnsDefinitionAttribute>(existing);
            foreach (var definition in added)
            {
                if (!ContainsDefinition(merged, definition))
                {
                    merged.Add(definition);
                }
            }

            return [.. merged];
        }

        /// <summary>Appends the prefixes that the existing array does not hold.</summary>
        /// <param name="existing">The prefixes registered earlier.</param>
        /// <param name="added">The prefixes to add.</param>
        /// <returns>The union, in registration order.</returns>
        private static XmlnsPrefixAttribute[] MergePrefixes(XmlnsPrefixAttribute[] existing, List<XmlnsPrefixAttribute> added)
        {
            var merged = new List<XmlnsPrefixAttribute>(existing);
            foreach (var prefix in added)
            {
                if (!ContainsPrefix(merged, prefix))
                {
                    merged.Add(prefix);
                }
            }

            return [.. merged];
        }

        /// <summary>Appends the compatibility declarations that the existing array does not hold.</summary>
        /// <param name="existing">The declarations registered earlier.</param>
        /// <param name="added">The declarations to add.</param>
        /// <returns>The union, in registration order.</returns>
        private static XmlnsCompatibleWithAttribute[] MergeCompatibilities(XmlnsCompatibleWithAttribute[] existing, List<XmlnsCompatibleWithAttribute> added)
        {
            var merged = new List<XmlnsCompatibleWithAttribute>(existing);
            foreach (var compatibility in added)
            {
                if (!ContainsCompatibility(merged, compatibility))
                {
                    merged.Add(compatibility);
                }
            }

            return [.. merged];
        }

        /// <summary>Checks whether a definition with the same values is present.</summary>
        /// <param name="items">The definitions so far.</param>
        /// <param name="candidate">The definition to look for.</param>
        /// <returns>Whether an equal definition is present.</returns>
        private static bool ContainsDefinition(List<XmlnsDefinitionAttribute> items, XmlnsDefinitionAttribute candidate)
        {
            foreach (var item in items)
            {
                if (item.XmlNamespace == candidate.XmlNamespace && item.ClrNamespace == candidate.ClrNamespace && item.AssemblyName == candidate.AssemblyName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks whether a prefix with the same values is present.</summary>
        /// <param name="items">The prefixes so far.</param>
        /// <param name="candidate">The prefix to look for.</param>
        /// <returns>Whether an equal prefix is present.</returns>
        private static bool ContainsPrefix(List<XmlnsPrefixAttribute> items, XmlnsPrefixAttribute candidate)
        {
            foreach (var item in items)
            {
                if (item.XmlNamespace == candidate.XmlNamespace && item.Prefix == candidate.Prefix)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks whether a compatibility declaration with the same values is present.</summary>
        /// <param name="items">The declarations so far.</param>
        /// <param name="candidate">The declaration to look for.</param>
        /// <returns>Whether an equal declaration is present.</returns>
        private static bool ContainsCompatibility(List<XmlnsCompatibleWithAttribute> items, XmlnsCompatibleWithAttribute candidate)
        {
            foreach (var item in items)
            {
                if (item.OldNamespace == candidate.OldNamespace && item.NewNamespace == candidate.NewNamespace)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
