// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;

namespace RPF;

/// <summary>Registers constructed CLR types used by XAML schema lookup.</summary>
/// <remarks>
/// When RPF.XamlSchemaDynamicCodeFallbackEnabled is false, register every closed generic type and
/// array shape used by schema lookup. Missing registrations throw rather than selecting a later
/// namespace. Registration keeps the supplied types alive for the lifetime of the process.
/// While <see cref="ReflectionFallbackEnabled"/> is false, every searched CLR namespace must also be registered with a complete manifest
/// using <see cref="RegisterNamespace(Assembly, string, Type[])"/>, and every XAML namespace through <see cref="RegisterXmlnsAttributes"/>.
/// The RPF registration generator does both at module initialization for an assembly that declares XmlnsDefinition attributes.
/// </remarks>
public static partial class XamlSchemaTypeRegistry
{
    /// <summary>Synchronizes registration and lookup.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Registered closed generic types.</summary>
    private static readonly Dictionary<Type, List<Type>> GenericTypes = [];

    /// <summary>Registered array types, indexed by their exact element type.</summary>
    private static readonly Dictionary<Type, List<Type>> ArrayTypes = [];

    /// <summary>Complete type manifests for opted-in CLR namespace lookup.</summary>
    private static readonly Dictionary<(Assembly Assembly, string Namespace), Dictionary<string, Type>> NamespaceTypes = [];

    /// <summary>Gets whether schema lookup can construct types using dynamic code.</summary>
    [FeatureSwitchDefinition("RPF.XamlSchemaDynamicCodeFallbackEnabled")]
    public static bool DynamicCodeFallbackEnabled =>
        !AppContext.TryGetSwitch("RPF.XamlSchemaDynamicCodeFallbackEnabled", out var enabled) || enabled;

    /// <summary>Gets whether schema lookup may discover XAML namespaces and CLR types through assembly reflection.</summary>
    /// <remarks>
    /// This follows RPF.ReflectionFallbackEnabled, which the build assets turn off for trimmed and Native AOT publishes and which defaults to off
    /// without dynamic code. While it is off, schema lookup reads the namespace declarations and type manifests that assemblies register,
    /// and reports a namespace that nothing registered.
    /// </remarks>
    [FeatureSwitchDefinition("RPF.ReflectionFallbackEnabled")]
    [FeatureGuard(typeof(RequiresUnreferencedCodeAttribute))]
    public static bool ReflectionFallbackEnabled => XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;

    /// <summary>Registers the complete set of CLR types discoverable in one assembly namespace.</summary>
    /// <param name="assembly">The assembly searched by schema lookup, including its type forwarders.</param>
    /// <param name="clrNamespace">The exact CLR namespace, or an empty string for the global namespace.</param>
    /// <param name="types">All types the schema may look up in this namespace, including open generic definitions.</param>
    /// <remarks>Missing entries are treated as absent. Include forwarded types and every type that can shadow a later namespace mapping.
    /// Register an empty manifest for an intentionally empty namespace. A manifest cannot be replaced after publication.</remarks>
    public static void RegisterNamespace(Assembly assembly, string clrNamespace, params Type[] types)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(clrNamespace);
        ArgumentNullException.ThrowIfNull(types);
        var manifest = BuildManifest(clrNamespace, types);
        lock (Gate)
        {
            NoteAssembly(assembly);
            if (NamespaceTypes.TryGetValue((assembly, clrNamespace), out var existing))
            {
                if (!ManifestMatches(existing, manifest))
                {
                    throw new InvalidOperationException("The namespace already has a different schema type manifest.");
                }

                return;
            }

            _ = PendingManifests.Remove((assembly, clrNamespace));
            NamespaceTypes.Add((assembly, clrNamespace), manifest);
        }
    }

    /// <summary>Registers a closed type, its generic arguments and their intermediate array shapes.</summary>
    /// <param name="type">The exact closed generic or array type.</param>
    /// <remarks>This overload also accepts rank-one non-vector array identities that cannot be expressed as a C# type argument.</remarks>
    public static void Register(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.ContainsGenericParameters)
        {
            throw new ArgumentException("A schema type registration must be closed.", nameof(type));
        }

        lock (Gate)
        {
            var pending = new Stack<Type>();
            var visited = new HashSet<Type>();
            pending.Push(type);
            while (pending.TryPop(out var current))
            {
                if (!visited.Add(current))
                {
                    continue;
                }

                if (current.IsArray)
                {
                    var element = current.GetElementType()!;
                    Add(ArrayTypes, element, current);
                    pending.Push(element);
                }
                else if (current.IsConstructedGenericType)
                {
                    Add(GenericTypes, current.GetGenericTypeDefinition(), current);
                    foreach (var argument in current.GenericTypeArguments)
                    {
                        pending.Push(argument);
                    }
                }
            }
        }
    }

    /// <summary>Finds a CLR type in a previously published complete namespace manifest.</summary>
    /// <param name="assembly">The declaring assembly.</param>
    /// <param name="clrNamespace">The declaring CLR namespace.</param>
    /// <param name="name">The full CLR type name.</param>
    /// <returns>The registered type, or null when absent from the manifest.</returns>
    /// <exception cref="System.Xaml.XamlSchemaException">No manifest is registered for the namespace.</exception>
    internal static Type? FindType(Assembly assembly, string clrNamespace, string name) => GetManifest(assembly, clrNamespace).GetValueOrDefault(name);

    /// <summary>Finds a registered closed type for the selected generic definition.</summary>
    /// <param name="definition">The selected open generic definition.</param>
    /// <param name="arguments">The exact ordered arguments.</param>
    /// <returns>The registered closed type.</returns>
    internal static Type CloseGeneric(Type definition, Type[] arguments)
    {
        lock (Gate)
        {
            if (GenericTypes.TryGetValue(definition, out var candidates))
            {
                foreach (var candidate in candidates)
                {
                    if (candidate.GenericTypeArguments.AsSpan().SequenceEqual(arguments))
                    {
                        return candidate;
                    }
                }
            }
        }

        throw new InvalidOperationException($"Register the closed type for '{definition}' with RPF.XamlSchemaTypeRegistration<T>.Register() before registered-only schema lookup.");
    }

    /// <summary>Finds the registered array shape for an exact element type.</summary>
    /// <param name="element">The selected element type.</param>
    /// <param name="rank">The requested rank, where one means a vector and minus one means a rank-one non-vector.</param>
    /// <returns>The registered array type.</returns>
    internal static Type MakeArray(Type element, int rank)
    {
        lock (Gate)
        {
            if (ArrayTypes.TryGetValue(element, out var candidates))
            {
                foreach (var candidate in candidates)
                {
                    if (candidate.GetArrayRank() == (rank == -1 ? 1 : rank) &&
                        (rank != 1 || candidate.IsSZArray) && (rank != -1 || !candidate.IsSZArray))
                    {
                        return candidate;
                    }
                }
            }
        }

        throw new InvalidOperationException($"Register the array of '{element}' with rank {rank} using RPF.XamlSchemaTypeRegistration<T>.Register() before registered-only schema lookup.");
    }

    /// <summary>Builds a manifest from the supplied types.</summary>
    /// <param name="clrNamespace">The exact CLR namespace.</param>
    /// <param name="types">The types of the namespace.</param>
    /// <returns>The manifest, keyed by full CLR type name.</returns>
    private static Dictionary<string, Type> BuildManifest(string clrNamespace, Type[] types)
    {
        var manifest = new Dictionary<string, Type>(types.Length, StringComparer.Ordinal);
        foreach (var type in types)
        {
            ArgumentNullException.ThrowIfNull(type);
            if (!IsInClrNamespace(type, clrNamespace) || type.FullName is not { } name)
            {
                throw new ArgumentException("Each type must have a CLR name in the supplied namespace.", nameof(types));
            }

            if (!manifest.TryAdd(name, type))
            {
                throw new ArgumentException("A namespace manifest cannot contain duplicate CLR type names.", nameof(types));
            }
        }

        return manifest;
    }

    /// <summary>Checks that a type belongs to a CLR namespace.</summary>
    /// <param name="type">The type, possibly nested.</param>
    /// <param name="clrNamespace">The exact CLR namespace.</param>
    /// <returns>Whether the type or, for a nested type, its outermost declaring type is in the namespace.</returns>
    /// <remarks>Native AOT reports an empty <see cref="Type.Namespace"/> for a type that is nested in a nested type, so a nested type is checked through the top-level type that declares it.</remarks>
    private static bool IsInClrNamespace(Type type, string clrNamespace)
    {
        if ((type.Namespace ?? string.Empty) == clrNamespace)
        {
            return true;
        }

        var outermost = type;
        while (outermost.DeclaringType is { } declaring)
        {
            outermost = declaring;
        }

        return outermost != type && (outermost.Namespace ?? string.Empty) == clrNamespace;
    }

    /// <summary>Checks that a repeated namespace registration contains the same identities.</summary>
    /// <param name="existing">The published manifest.</param>
    /// <param name="candidate">The proposed manifest.</param>
    /// <returns>Whether both manifests have the same entries.</returns>
    private static bool ManifestMatches(Dictionary<string, Type> existing, Dictionary<string, Type> candidate)
    {
        if (existing.Count != candidate.Count)
        {
            return false;
        }

        foreach (var item in candidate)
        {
            if (!existing.TryGetValue(item.Key, out var value) || value != item.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds a type once to a registration bucket.</summary>
    /// <param name="registry">The destination registry.</param>
    /// <param name="key">The definition or element type.</param>
    /// <param name="type">The exact constructed type.</param>
    private static void Add(Dictionary<Type, List<Type>> registry, Type key, Type type)
    {
        ref var value = ref CollectionsMarshal.GetValueRefOrAddDefault(registry, key, out _);
        var entries = value ??= [];

        if (entries.Contains(type))
        {
            return;
        }

        entries.Add(type);
    }
}
