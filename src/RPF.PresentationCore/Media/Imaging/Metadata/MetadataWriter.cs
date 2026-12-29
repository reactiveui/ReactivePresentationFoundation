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

    /// <summary>The prefix of a string item key.</summary>
    private const string StringKeyPrefix = "{str=";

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
            var key = MetadataKeys.WriteKey(node, segments[i], out var implied);
            node = GetOrCreateBlock(node, key, segments[i + 1], inXmp, implied);
        }

        if (MetadataKeys.IsTextKeyword(node, segments[^1]))
        {
            RenameTextKeyword(node, value);
            return;
        }

        if (MetadataPadding.IsKey(segments[^1]) && MetadataPadding.Supports(node.Format))
        {
            node.Values[MetadataPadding.PaddingPropertyName] = value is uint ? value : throw new ArgumentException("The padding must be a uint value (VT_UI4).");
            return;
        }

        var name = MetadataKeys.WriteKey(node, segments[^1], out var arrayFormat);
        Store(node, name, value, inXmp, arrayFormat);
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
            if (!MetadataKeys.TryFind(node, segments[i], out _, out var entry) || entry is not MetadataNode child)
            {
                return;
            }

            node = child;
        }

        if (!MetadataKeys.TryFind(node, segments[^1], out var last, out _))
        {
            return;
        }

        _ = node.Values.Remove(last);
    }

    /// <summary>Sets the <c>Keyword</c> item of a text block: renames the only entry, or creates an entry with empty text in an empty block.</summary>
    /// <param name="node">The <c>tEXt</c> block.</param>
    /// <param name="value">The new keyword.</param>
    /// <exception cref="ArgumentException">The value is not a non-empty string.</exception>
    /// <exception cref="NotSupportedException">The block has more than one entry.</exception>
    private static void RenameTextKeyword(MetadataNode node, object value)
    {
        if (value is not string { Length: > 0 } keyword)
        {
            throw new ArgumentException("The keyword must be a non-empty string.");
        }

        string? existing = null;
        foreach (var key in node.Values.Keys)
        {
            if (!key.StartsWith(StringKeyPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            if (existing is not null)
            {
                throw new NotSupportedException("The keyword of a text block with several entries cannot be set; address the entry by its keyword.");
            }

            existing = key;
        }

        var text = existing is null ? string.Empty : node.Values[existing];
        if (existing is not null)
        {
            _ = node.Values.Remove(existing);
        }

        node.Values[MetadataNode.StringKey(keyword)] = text;
    }

    /// <summary>Gets a nested block, creating it when absent.</summary>
    /// <param name="parent">The parent block.</param>
    /// <param name="name">The block name.</param>
    /// <param name="next">The following segment, which decides the type of a new XMP array.</param>
    /// <param name="inXmp">Whether the parent is inside an XMP block.</param>
    /// <param name="implied">The format an implied block of the segment names, or null.</param>
    /// <returns>The block.</returns>
    private static MetadataNode GetOrCreateBlock(MetadataNode parent, string name, string next, bool inXmp, string? implied)
    {
        if (parent.Format == "ifd" && name == "thumb")
        {
            throw new NotSupportedException("The thumbnail name cannot be traversed; use its numeric directory tag.");
        }

        if (parent.Values.GetValueOrDefault(name) is MetadataNode existing)
        {
            return existing;
        }

        if (parent.Format == "ifd" && name == "{ushort=330}")
        {
            throw new ArgumentException("The sub-directory must be assigned before its entries can be written.");
        }

        var created = new MetadataNode { Format = implied ?? (inXmp ? XmpBlockFormat(parent, name, next) : null) };
        parent.Values[name] = created;
        var bracket = name.IndexOf('[');
        created.Format ??= bracket < 0 ? name : name[..bracket];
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
    /// <param name="arrayFormat">The implied array format of the segment, or null.</param>
    private static void Store(MetadataNode node, string name, object value, bool inXmp, string? arrayFormat)
    {
        if (node.Format == "ifd" && name == "thumb")
        {
            name = "{ushort=330}";
        }

        if (arrayFormat is not null && inXmp && value is string or string[])
        {
            node.Values[name] = CreateArray(arrayFormat, value);
            return;
        }

        if (value is BitmapMetadata other)
        {
            other.VerifyAccess();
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

    /// <summary>Builds the XMP array block an implied block names from text.</summary>
    /// <param name="format">The array format: <c>xmpalt</c>, <c>xmpbag</c> or <c>xmpseq</c>.</param>
    /// <param name="value">A string, or an array of strings.</param>
    /// <returns>The array block; an alternative array holds its text as the default language.</returns>
    private static MetadataNode CreateArray(string format, object value)
    {
        string[] items = value is string[] many ? many : [(string)value];
        var array = new MetadataNode { Format = format };
        if (format == AltFormat)
        {
            if (items.Length > 0)
            {
                array.Values["x-default"] = items[0];
            }

            return array;
        }

        for (var i = 0; i < items.Length; i++)
        {
            array.Values.Add(MetadataNode.ItemKey("ulong", i), items[i]);
        }

        return array;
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

        other.VerifyAccess();

        root.Values.Clear();
        foreach (var (key, entry) in other.RootNode.Copy().Values)
        {
            root.Values.Add(key, entry);
        }
    }
}
