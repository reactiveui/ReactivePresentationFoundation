// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.BuildTools;

/// <summary>Supplemental full-identity metadata routing; never a migration build receipt.</summary>
public static partial class WindowsBaseMigrationGuard
{
    /// <summary>The only independently pinned external route owner in this bounded mode.</summary>
    private const string ObjectModel = "System.ObjectModel";

    /// <summary>All seven historical names, including the markup attribute owned by ObjectModel.</summary>
    private static readonly string[] ObjectModelNames =
    [
        "System.Collections.ObjectModel.ObservableCollection`1",
        "System.Collections.ObjectModel.ReadOnlyObservableCollection`1",
        "System.Collections.Specialized.INotifyCollectionChanged",
        "System.Collections.Specialized.NotifyCollectionChangedAction",
        "System.Collections.Specialized.NotifyCollectionChangedEventArgs",
        "System.Collections.Specialized.NotifyCollectionChangedEventHandler",
        "System.Windows.Markup.ValueSerializerAttribute",
    ];

    /// <summary>Immutable reference-metadata pins independently retained by the v178 review.</summary>
    private static readonly string[] ObjectModelHashes =
    [
        "5dbc8e545f86595d144613766d0ca1a2b370ff66d6d9fb53daf4cb6ea686969e",
        "6d598772ae652034005469cfe615c6f4787434176c19b6249d69699d0e26dd94",
        "3a591e043cd443761537580084f714392bb3278176c9a19f1be8700a29ef6f56",
        "b5212ee7a27fb40ca7ed416c2b39572c271c1009f0873abc0e8d9dc7bc1cfd16",
    ];

    /// <summary>Checks the immutable pin with the same function used by production metadata input validation.</summary>
    private static void RequireExternalDigest(byte[] bytes, string expected)
    {
        if (Digest(bytes) != expected)
        {
            throw new InvalidDataException("External SHA256 mismatch.");
        }
    }

    /// <summary>Constructs the exact per-target physical ObjectModel identity, retaining its version.</summary>
    private static Identity ObjectModelIdentity(int major) => new(ObjectModel, $"{major}.0.0.0", string.Empty, "b03f5f7f11d50a3a");

    /// <summary>Adds an unambiguous physical image; no version roll-forward or simple-name substitution occurs.</summary>
    private static void AddExternalNode(Dictionary<Identity, ExternalRouteNode> graph, ExternalRouteNode node)
    {
        foreach (var identity in graph.Keys)
        {
            if (identity.Name == node.Identity.Name)
            {
                throw new InvalidDataException($"Ambiguous route image {node.Identity.Name}.");
            }
        }

        graph.Add(node.Identity, node);
    }

    /// <summary>Extends duplicate public/protected ownership checks to the independent external metadata.</summary>
    private static void ValidateExternalDefinitionOwners(Dictionary<Identity, ExternalRouteNode> graph)
    {
        Dictionary<string, Identity> owners = new(StringComparer.Ordinal);
        foreach (var node in graph.Values)
        {
            foreach (var name in node.Accessible)
            {
                if (!owners.TryAdd(name, node.Identity))
                {
                    throw new InvalidDataException($"Ambiguous accessible definition {name}: {owners[name]} and {node.Identity}.");
                }
            }
        }
    }

    /// <summary>Requires the seven exact canonical names to forward directly to the independently pinned real owner.</summary>
    private static void RequireObjectModelRoutes(Dictionary<Identity, ExternalRouteNode> graph, Identity canonical, Identity expected)
    {
        if (!graph.TryGetValue(canonical, out var source) || !graph.TryGetValue(expected, out var destination))
        {
            throw new InvalidDataException("Missing canonical or pinned ObjectModel image.");
        }

        foreach (var name in ObjectModelNames)
        {
            if (source.Definitions.Contains(name) || !source.Exports.TryGetValue(name, out var target) || target != expected ||
                !destination.Accessible.Contains(name) || destination.Exports.ContainsKey(name) ||
                ResolveExternalRoute(graph, canonical, name, []) != expected)
            {
                throw new InvalidDataException($"Wrong canonical ObjectModel route: {name}; expected direct {expected}.");
            }
        }
    }

    /// <summary>Follows every hop by complete identity and exact nested/generic metadata name.</summary>
    private static Identity ResolveExternalRoute(Dictionary<Identity, ExternalRouteNode> graph, Identity owner, string name, List<Identity> hops)
    {
        HashSet<Identity> active = [];
        while (true)
        {
            if (!active.Add(owner))
            {
                throw new InvalidDataException($"ExportedType route cycle: {owner}:{name}.");
            }

            hops.Add(owner);
            if (!graph.TryGetValue(owner, out var image))
            {
                throw new InvalidDataException($"Missing exact route image: {owner}:{name}.");
            }

            var defined = image.Definitions.Contains(name);
            var exported = image.Exports.TryGetValue(name, out var target);
            if (defined && exported)
            {
                throw new InvalidDataException($"Ambiguous definition/export: {owner}:{name}.");
            }

            if (defined)
            {
                return owner;
            }

            if (!exported)
            {
                throw new InvalidDataException($"Missing destination type: {owner}:{name}.");
            }

            owner = target!;
        }
    }

    /// <summary>A single physical image's raw and accessible TypeDefs plus all ExportedType routes.</summary>
    private sealed record ExternalRouteNode(Identity Identity, HashSet<string> Definitions, HashSet<string> Accessible, Dictionary<string, Identity> Exports);
}
