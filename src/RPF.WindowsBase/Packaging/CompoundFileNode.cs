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
    /// <summary>Initializes a new instance of the <see cref="CompoundFileNode"/> class.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="isStorage">Whether the element is a storage.</param>
    /// <param name="content">The stream content, or <see langword="null"/> for a storage.</param>
    private CompoundFileNode(string name, bool isStorage, CompoundFileStreamContent? content)
    {
        Name = name;
        IsStorage = isStorage;
        Content = content;
        Children = isStorage ? new(CompoundFileNameComparer.Instance) : null;
    }

    /// <summary>Gets the element name, which keeps its casing.</summary>
    internal string Name { get; }

    /// <summary>Gets a value indicating whether the element is a storage.</summary>
    internal bool IsStorage { get; }

    /// <summary>Gets the children of a storage, ordered by the directory name rule, or <see langword="null"/> for a stream.</summary>
    internal SortedDictionary<string, CompoundFileNode>? Children { get; }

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
    /// <returns>The node.</returns>
    internal static CompoundFileNode CreateStorage(string name) => new(name, isStorage: true, content: null);

    /// <summary>Creates a stream node.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="content">The stream content.</param>
    /// <returns>The node.</returns>
    internal static CompoundFileNode CreateStream(string name, CompoundFileStreamContent content) => new(name, isStorage: false, content);

    /// <summary>Determines whether this node or any element below it holds stream content that has been modified.</summary>
    /// <returns><see langword="true"/> when a modified stream is found.</returns>
    internal bool HasModifiedContent()
    {
        if (Content is { IsModified: true })
        {
            return true;
        }

        if (Children is null)
        {
            return false;
        }

        foreach (var child in Children.Values)
        {
            if (child.HasModifiedContent())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Releases the content of this node and of every stream below it.</summary>
    internal void ReleaseContents()
    {
        if (Children is { } children)
        {
            foreach (var child in children.Values)
            {
                child.ReleaseContents();
            }
        }

        Content?.Dispose();
    }
}
