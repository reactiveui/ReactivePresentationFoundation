// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media.Imaging;

/// <summary>Applies <c>SetQuery</c> and <c>RemoveQuery</c> operations to a metadata block tree.</summary>
internal static class MetadataWriter
{
    /// <summary>The identifier type of XMP array items.</summary>
    private const string ArrayItemPrefix = "{ulong=";

    /// <summary>The language alternative format.</summary>
    private const string AltFormat = "xmpalt";

    /// <summary>The ordered array format.</summary>
    private const string SeqFormat = "xmpseq";

    /// <summary>The unordered array format.</summary>
    private const string BagFormat = "xmpbag";

    /// <summary>The XMP block name.</summary>
    private const string XmpBlock = "xmp";

    /// <summary>Stores a value or a block at a query path, creating the blocks on the way.</summary>
    /// <param name="root">The block the query is relative to.</param>
    /// <param name="format">The short name of the metadata object that owns the root.</param>
    /// <param name="isContainer">Whether the root is a container whose first segment must be a known block.</param>
    /// <param name="query">The query, which starts with a slash.</param>
    /// <param name="value">The value, or a <see cref="BitmapMetadata"/> to store as a block.</param>
    /// <exception cref="IOException">The first segment is not a block of the container.</exception>
    /// <exception cref="NotSupportedException">The query has no segments to write to.</exception>
    /// <exception cref="ArgumentException">The value type cannot be stored.</exception>
    internal static void Set(MetadataNode root, string format, bool isContainer, string query, object value)
    {
        var segments = MetadataQuery.Split(query);
        if (segments.Count == 0)
        {
            ReplaceContent(root, value);
            return;
        }

        if (isContainer && !MetadataQuery.IsRecognizedRoot(format, segments[0]))
        {
            throw new IOException("The query does not identify a recognized metadata schema.");
        }

        var node = root;
        var inXmp = format == XmpBlock;
        for (var i = 0; i < segments.Count - 1; i++)
        {
            inXmp |= string.Equals(segments[i], XmpBlock, StringComparison.OrdinalIgnoreCase);
            node = GetOrCreateBlock(node, segments[i], segments[i + 1], inXmp);
        }

        Store(node, segments[^1], value, inXmp);
    }

    /// <summary>Removes the entry at a query path.</summary>
    /// <param name="root">The block the query is relative to.</param>
    /// <param name="query">The query.</param>
    internal static void Remove(MetadataNode root, string query)
    {
        var segments = MetadataQuery.Split(query);
        if (segments.Count == 0)
        {
            return;
        }

        var node = root;
        for (var i = 0; i < segments.Count - 1; i++)
        {
            if (node.Values.GetValueOrDefault(segments[i]) is not MetadataNode child)
            {
                return;
            }

            node = child;
        }

        _ = node.Values.Remove(segments[^1]);
    }

    /// <summary>Gets a nested block, creating it when absent.</summary>
    /// <param name="parent">The parent block.</param>
    /// <param name="name">The block name.</param>
    /// <param name="next">The following segment, which decides the type of a new XMP array.</param>
    /// <param name="inXmp">Whether the parent is inside an XMP block.</param>
    /// <returns>The block.</returns>
    private static MetadataNode GetOrCreateBlock(MetadataNode parent, string name, string next, bool inXmp)
    {
        if (parent.Values.GetValueOrDefault(name) is MetadataNode existing)
        {
            return existing;
        }

        var created = new MetadataNode { Format = inXmp ? XmpBlockFormat(parent, name, next) : null };
        parent.Values[name] = created;
        created.Format ??= name;
        return created;
    }

    /// <summary>Chooses the format of a new block below an XMP block.</summary>
    /// <param name="parent">The parent block.</param>
    /// <param name="name">The new block name.</param>
    /// <param name="next">The segment addressing the first entry of the new block.</param>
    /// <returns>The block format.</returns>
    private static string XmpBlockFormat(MetadataNode parent, string name, string next)
    {
        if (string.Equals(name, XmpBlock, StringComparison.OrdinalIgnoreCase))
        {
            return XmpBlock;
        }

        if (!next.StartsWith(ArrayItemPrefix, StringComparison.Ordinal))
        {
            return parent.Format == XmpBlock ? AltFormat : "xmpstruct";
        }

        return name is "dc:subject" ? BagFormat : SeqFormat;
    }

    /// <summary>Stores the final segment of a query.</summary>
    /// <param name="node">The block that owns the entry.</param>
    /// <param name="name">The entry name.</param>
    /// <param name="value">The value or block.</param>
    /// <param name="inXmp">Whether the block is inside an XMP block.</param>
    private static void Store(MetadataNode node, string name, object value, bool inXmp)
    {
        if (value is BitmapMetadata other)
        {
            var copy = other.RootNode.Copy();
            copy.Format = other.FormatName;
            node.Values[name] = copy;
            return;
        }

        if (!MetadataValues.IsSupported(value, inXmp))
        {
            throw new ArgumentException("The value type cannot be stored in this metadata block.");
        }

        node.Values[name] = value is Array array ? array.Clone() : value;
    }

    /// <summary>Replaces the content of the root block with a copy of another metadata object.</summary>
    /// <param name="root">The root block.</param>
    /// <param name="value">The source metadata.</param>
    private static void ReplaceContent(MetadataNode root, object value)
    {
        if (value is not BitmapMetadata other)
        {
            throw new NotSupportedException("A metadata object is required to replace the root.");
        }

        root.Values.Clear();
        foreach (var (key, entry) in other.RootNode.Copy().Values)
        {
            root.Values.Add(key, entry);
        }
    }
}
