// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlReader.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Follows the keys of deferred content, which list the static resources that the value of each key refers to by number. A property of
/// a value that has the record PropertyWithStaticResourceId takes its resource from the list of the key of the value.
/// </summary>
internal sealed class BamlDeferredKeyTracker
{
    /// <summary>The bit of the flags of an optimized static resource that marks a type extension as the key.</summary>
    internal const int TypeExtensionFlag = 1;

    /// <summary>The bit of the flags of an optimized static resource that marks a static extension as the key.</summary>
    internal const int StaticExtensionFlag = 2;

    /// <summary>The deferred contents that are open, the innermost last.</summary>
    private readonly List<Scope> _scopes = [];

    /// <summary>Determines whether the key of a static resource is a type extension.</summary>
    /// <param name="flags">The flags of the resource.</param>
    /// <returns>Whether the key is a type extension.</returns>
    internal static bool IsTypeExtension(int flags) => (flags & TypeExtensionFlag) != 0;

    /// <summary>Determines whether the key of a static resource is a static extension.</summary>
    /// <param name="flags">The flags of the resource.</param>
    /// <returns>Whether the key is a static extension.</returns>
    internal static bool IsStaticExtension(int flags) => (flags & StaticExtensionFlag) != 0;

    /// <summary>Notes a record before the node of the record is added to the tree.</summary>
    /// <param name="record">The record.</param>
    /// <param name="depth">The number of open nodes.</param>
    internal void Observe(BamlRecord record, int depth)
    {
        if (record.Type == BamlRecordType.DeferableContentStart)
        {
            _scopes.Add(new(depth));
            return;
        }

        if (_scopes.Count > 0 && _scopes[^1].Depth == depth)
        {
            _scopes[^1].Observe(record);
        }
    }

    /// <summary>Ends the deferred contents that the closing of a node ended.</summary>
    /// <param name="depth">The number of open nodes that remain.</param>
    internal void Closed(int depth)
    {
        while (_scopes.Count > 0 && _scopes[^1].Depth > depth)
        {
            _scopes.RemoveAt(_scopes.Count - 1);
        }
    }

    /// <summary>Gets a static resource of the key of the value that is open.</summary>
    /// <param name="resourceId">The number of the resource in the list of the key.</param>
    /// <param name="flags">Receives the flags of the resource: 1 when its key is a type extension, 2 when it is a static extension.</param>
    /// <param name="valueId">Receives the identifier of the key of the resource.</param>
    /// <returns>Whether the resource exists and is an optimized static resource.</returns>
    internal bool TryGetStaticResource(short resourceId, out int flags, out short valueId)
    {
        flags = 0;
        valueId = 0;
        var resource = _scopes.Count == 0 ? null : _scopes[^1].GetResource(resourceId);
        if (resource is null)
        {
            return false;
        }

        flags = (int)resource.Numbers[0];
        valueId = (short)resource.Numbers[1];
        return true;
    }

    /// <summary>The keys and values of one deferred content.</summary>
    private sealed class Scope
    {
        /// <summary>The static resources of each key; a resource that is not optimized is null.</summary>
        private readonly List<List<BamlRecord>> _keys = [];

        /// <summary>The number of the value that is open, or -1 before the first value.</summary>
        private int _value = -1;

        /// <summary>Initializes a new instance of the <see cref="Scope"/> class.</summary>
        /// <param name="depth">The number of open nodes that hold the content.</param>
        internal Scope(int depth) => Depth = depth;

        /// <summary>Gets the number of open nodes that hold the content.</summary>
        internal int Depth { get; }

        /// <summary>Notes a record that is a direct child of the node that holds the content.</summary>
        /// <param name="record">The record.</param>
        internal void Observe(BamlRecord record)
        {
            var type = record.Type;
            if (type is BamlRecordType.ElementStart or BamlRecordType.NamedElementStart)
            {
                _value++;
            }
            else if (_value < 0)
            {
                ObserveKeyRecord(record);
            }
        }

        /// <summary>Gets a static resource of the key of the open value.</summary>
        /// <param name="resourceId">The number of the resource.</param>
        /// <returns>The record, or null when there is none or the resource is not optimized.</returns>
        internal BamlRecord GetResource(short resourceId) =>
            _value >= 0 && _value < _keys.Count && resourceId >= 0 && resourceId < _keys[_value].Count ? _keys[_value][resourceId] : null;

        /// <summary>Notes a record that comes before the first value of the content: a key or a static resource of a key.</summary>
        /// <param name="record">The record.</param>
        private void ObserveKeyRecord(BamlRecord record)
        {
            var type = record.Type;
            if (type is BamlRecordType.DefAttributeKeyString or BamlRecordType.DefAttributeKeyType or BamlRecordType.KeyElementStart)
            {
                _keys.Add([]);
            }
            else if (_keys.Count > 0 && type is BamlRecordType.OptimizedStaticResource or BamlRecordType.StaticResourceStart)
            {
                _keys[^1].Add(type == BamlRecordType.OptimizedStaticResource ? record : null);
            }
        }
    }
}

#nullable restore annotations
