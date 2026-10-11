// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Maps CLR types to XML namespace URIs and default prefixes for the markup writer.</summary>
internal static class MarkupNamespaceCache
{
    /// <summary>The XAML language namespace.</summary>
    internal const string XamlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The XML namespace that holds xml:space and xml:lang.</summary>
    internal const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The namespace of xmlns declarations.</summary>
    internal const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

    /// <summary>The prefix of CLR namespace URIs.</summary>
    private const string ClrUriPrefix = "clr-namespace:";

    /// <summary>The prefix used for the XAML language namespace when no assembly declares one.</summary>
    private const string XamlPrefix = "x";

    /// <summary>The fallback prefix of namespaces that have no usable name.</summary>
    private const string AssemblyPrefix = "assembly";

    /// <summary>The CLR namespace to XML namespace mappings of each assembly.</summary>
    private static readonly Dictionary<Assembly, Dictionary<string, string>> XmlnsDefinitions = [];

    /// <summary>The declared default prefix of each XML namespace.</summary>
    private static readonly Dictionary<string, string> DefaultPrefixes = [];

    /// <summary>Guards the caches.</summary>
    private static readonly Lock SyncObject = new();

    /// <summary>Gets the XML namespace URI of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The namespace URI.</returns>
    internal static string GetNamespaceUriFor(Type type)
    {
        lock (SyncObject)
        {
            var assemblyName = type.Assembly.GetName().Name;
            if (type.Namespace is null)
            {
                return $"{ClrUriPrefix};assembly={assemblyName}";
            }

            var namespaceToUri = GetMappingsFor(type.Assembly);
            return namespaceToUri.TryGetValue(type.Namespace, out var result) ? result : $"{ClrUriPrefix}{type.Namespace};assembly={assemblyName}";
        }
    }

    /// <summary>Gets the default prefix of an XML namespace.</summary>
    /// <param name="uri">The namespace URI.</param>
    /// <returns>The prefix.</returns>
    internal static string GetDefaultPrefixFor(string uri)
    {
        lock (SyncObject)
        {
            if (DefaultPrefixes.TryGetValue(uri, out var declared))
            {
                return declared;
            }

            return uri == XamlNamespace ? XamlPrefix : GetUndeclaredPrefix(uri);
        }
    }

    /// <summary>Gets the prefix of a namespace that no assembly declares a prefix for.</summary>
    /// <param name="uri">The namespace URI.</param>
    /// <returns>The prefix built from the CLR namespace, or the assembly prefix.</returns>
    private static string GetUndeclaredPrefix(string uri) => uri.StartsWith(ClrUriPrefix, StringComparison.Ordinal) ? GetClrPrefix(uri) : AssemblyPrefix;

    /// <summary>Builds the prefix of a CLR namespace URI from the capital letters of the namespace.</summary>
    /// <param name="uri">The CLR namespace URI.</param>
    /// <returns>The prefix.</returns>
    private static string GetClrPrefix(string uri)
    {
        var end = uri.IndexOf(';', StringComparison.Ordinal);
        var ns = end < 0 ? uri.AsSpan(ClrUriPrefix.Length) : uri.AsSpan(ClrUriPrefix.Length, end - ClrUriPrefix.Length);
        var builder = new StringBuilder();
        foreach (var c in ns)
        {
            if (c is >= 'A' and <= 'Z')
            {
                _ = builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.Length > 0 ? builder.ToString() : AssemblyPrefix;
    }

    /// <summary>Gets the CLR namespace to XML namespace mappings of an assembly.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The mappings.</returns>
    private static Dictionary<string, string> GetMappingsFor(Assembly assembly)
    {
        if (XmlnsDefinitions.TryGetValue(assembly, out var namespaceToUri))
        {
            return namespaceToUri;
        }

        foreach (var prefix in assembly.GetCustomAttributes<XmlnsPrefixAttribute>())
        {
            DefaultPrefixes[prefix.XmlNamespace] = prefix.Prefix;
        }

        namespaceToUri = [];
        XmlnsDefinitions[assembly] = namespaceToUri;
        foreach (var definition in assembly.GetCustomAttributes<XmlnsDefinitionAttribute>())
        {
            RecordDefinition(namespaceToUri, definition);
        }

        return namespaceToUri;
    }

    /// <summary>Records a definition in the mappings of its assembly, or of the assembly it names.</summary>
    /// <param name="namespaceToUri">The mappings of the assembly that has the attribute.</param>
    /// <param name="definition">The definition to record.</param>
    private static void RecordDefinition(Dictionary<string, string> namespaceToUri, XmlnsDefinitionAttribute definition)
    {
        if (definition.AssemblyName is null)
        {
            AddDefinition(namespaceToUri, definition);
            return;
        }

        var referenced = TryLoadAssembly(definition.AssemblyName);
        if (referenced is null)
        {
            return;
        }

        GetMappingsFor(referenced)[definition.ClrNamespace] = definition.XmlNamespace;
    }

    /// <summary>Records a definition, letting the namespace with the shorter default prefix win when a CLR namespace has several.</summary>
    /// <param name="namespaceToUri">The mappings of the assembly.</param>
    /// <param name="definition">The definition to record.</param>
    private static void AddDefinition(Dictionary<string, string> namespaceToUri, XmlnsDefinitionAttribute definition)
    {
        if (namespaceToUri.TryGetValue(definition.ClrNamespace, out var previousBestNamespace) &&
            DefaultPrefixes.ContainsKey(previousBestNamespace) &&
            !HasShorterPrefix(definition.XmlNamespace, previousBestNamespace))
        {
            return;
        }

        namespaceToUri[definition.ClrNamespace] = definition.XmlNamespace;
    }

    /// <summary>Gets a value indicating whether the default prefix of a namespace is shorter than that of another one.</summary>
    /// <param name="candidate">The namespace that may have the shorter prefix.</param>
    /// <param name="other">The namespace to compare with.</param>
    /// <returns>True when both have a default prefix and the one of the candidate is shorter.</returns>
    private static bool HasShorterPrefix(string candidate, string other) =>
        DefaultPrefixes.TryGetValue(candidate, out var candidatePrefix) &&
        DefaultPrefixes.TryGetValue(other, out var otherPrefix) &&
        otherPrefix.Length > candidatePrefix.Length;

    /// <summary>Loads the assembly that an XmlnsDefinition names, when runtime assembly loading is available.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The assembly, or null when it cannot be loaded.</returns>
    private static Assembly TryLoadAssembly(string assemblyName) =>
        RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled ? LoadWithReflection(assemblyName) : null;

    /// <summary>Loads an assembly by name.</summary>
    /// <param name="assemblyName">The assembly name.</param>
    /// <returns>The assembly, or null when it cannot be loaded.</returns>
    [RequiresUnreferencedCode("Loading an assembly named by an XmlnsDefinition requires runtime assembly loading.")]
    private static Assembly LoadWithReflection(string assemblyName)
    {
        try
        {
            return Assembly.Load(new AssemblyName(assemblyName));
        }
        catch (Exception ex) when (ex is IO.FileNotFoundException or IO.FileLoadException or BadImageFormatException)
        {
            return null;
        }
    }
}
