// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// One element of the persistent directory tree of a compound file container: either a storage with children, or a stream with content.
/// </summary>
internal sealed class CompoundFileNode
{
    /// <summary>The immediate children of an already materialized storage.</summary>
    private readonly SortedDictionary<string, CompoundFileNode>? _children;

    /// <summary>The immediate children of a storage loaded on its first use.</summary>
    private readonly Lazy<SortedDictionary<string, CompoundFileNode>>? _deferredChildren;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileNode"/> class.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="isStorage">Whether the element is a storage.</param>
    /// <param name="content">The stream content, or <see langword="null"/> for a storage.</param>
    /// <param name="loadChildren">The optional loader for an existing storage's children.</param>
    private CompoundFileNode(string name, bool isStorage, CompoundFileStreamContent? content, Func<SortedDictionary<string, CompoundFileNode>>? loadChildren = null)
    {
        Name = name;
        IsStorage = isStorage;
        Content = content;
        _children = isStorage && loadChildren is null ? new(CompoundFileNameComparer.Instance) : null;
        _deferredChildren = loadChildren is null ? null : new(loadChildren);
    }

    /// <summary>Gets the element name, which keeps its casing.</summary>
    internal string Name { get; }

    /// <summary>Gets a value indicating whether the element is a storage.</summary>
    internal bool IsStorage { get; }

    /// <summary>Gets the children of a storage, ordered by the directory name rule, or <see langword="null"/> for a stream.</summary>
    internal SortedDictionary<string, CompoundFileNode>? Children => _deferredChildren?.Value ?? _children;

    /// <summary>Gets the content of a stream, or <see langword="null"/> for a storage.</summary>
    internal CompoundFileStreamContent? Content { get; }

    /// <summary>Gets or sets the class identifier of the element.</summary>
    internal Guid ClassId { get; set; }

    /// <summary>Gets or sets the user-defined state bits of the element.</summary>
    internal uint StateBits { get; set; }

    /// <summary>Gets or sets the creation time as a FILETIME value, or zero when unknown.</summary>
    internal long CreationTime { get; set; }

    /// <summary>Gets or sets the modification time as a FILETIME value, or zero when unknown.</summary>
    internal long ModificationTime { get; set; }

    /// <summary>Gets or sets the first sector of the element in the most recent commit, used while committing.</summary>
    internal int StartSector { get; set; }

    /// <summary>Creates a storage node with no children.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="loadChildren">The optional loader for an existing storage's children.</param>
    /// <returns>The node.</returns>
    internal static CompoundFileNode CreateStorage(string name, Func<SortedDictionary<string, CompoundFileNode>>? loadChildren = null)
        => new(name, isStorage: true, content: null, loadChildren);

    /// <summary>Creates a stream node.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="content">The stream content.</param>
    /// <returns>The node.</returns>
    internal static CompoundFileNode CreateStream(string name, CompoundFileStreamContent content) => new(name, isStorage: false, content);

    /// <summary>Determines whether this node or any element below it holds stream content that has been modified.</summary>
    /// <returns><see langword="true"/> when a modified stream is found.</returns>
    internal bool HasModifiedContent()
    {
        foreach (var node in EnumerateLoadedNodes())
        {
            if (node.Content is { IsModified: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Releases the content of this node and of every stream below it.</summary>
    internal void ReleaseContents()
    {
        foreach (var node in EnumerateLoadedNodes())
        {
            node.Content?.Dispose();
        }
    }

    /// <summary>Visits loaded nodes without opening deferred subtrees or recursing through their hierarchy.</summary>
    /// <returns>The materialized storage nodes and streams.</returns>
    private IEnumerable<CompoundFileNode> EnumerateLoadedNodes()
    {
        var pending = new Stack<CompoundFileNode>();
        pending.Push(this);
        while (pending.TryPop(out var node))
        {
            yield return node;
            var children = node._deferredChildren is { IsValueCreated: true } loaded ? loaded.Value : node._children;
            if (children is null)
            {
                continue;
            }

            foreach (var child in children.Values)
            {
                pending.Push(child);
            }
        }
    }
}
