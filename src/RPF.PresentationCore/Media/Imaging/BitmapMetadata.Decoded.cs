// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media.Imaging;

/// <summary>Provides WIC metadata query paths over the block tree of a decoded image.</summary>
public partial class BitmapMetadata
{
    /// <summary>The error reported for a query that does not start with a slash.</summary>
    private const string RelativeQueryError = "Relative metadata queries are not supported.";

    /// <summary>The error reported when a decoder-supplied metadata object is modified.</summary>
    private const string ReadOnlyError = "The bitmap metadata is read-only.";

    /// <summary>Gets the root block of the metadata tree.</summary>
    internal MetadataNode RootNode => _node;

    /// <summary>Gets the canonical short name of the metadata format without a thread-access check.</summary>
    internal string FormatName => _format;

    /// <summary>Gets a value indicating whether writes are applied to the block tree rather than the constructed GIF schemas.</summary>
    private bool IsWritableTree => _treeMode && _format != "gif";

    /// <summary>Creates frozen, read-only metadata for a decoded container or frame.</summary>
    /// <param name="root">The root block produced by a metadata reader.</param>
    /// <param name="fixedSize">Whether the metadata storage has a fixed size.</param>
    /// <returns>The frozen metadata.</returns>
    internal static BitmapMetadata CreateDecoded(MetadataNode root, bool fixedSize = false)
    {
        var metadata = new BitmapMetadata(root.Format ?? "unknown", "/", root, true, fixedSize);
        metadata.Freeze();
        return metadata;
    }

    /// <summary>Creates the empty, writable container metadata of an encoder.</summary>
    /// <param name="format">The WIC short name of the container.</param>
    /// <param name="fixedSize">Whether the encoder reports its metadata storage as fixed size.</param>
    /// <returns>The metadata.</returns>
    internal static BitmapMetadata CreateEncoderMetadata(string format, bool fixedSize) => new(format) { _fixedSize = fixedSize };

    /// <summary>Resolves a query over the block tree.</summary>
    /// <param name="query">The query or policy name.</param>
    /// <returns>The value, a nested metadata object, or null when the query is absent.</returns>
    private object? GetTreeQuery(string query)
    {
        if (MetadataPolicy.IsPolicy(query))
        {
            return IsContainer(_format) ? MetadataPolicy.Read(_node, _format, query) : null;
        }

        if (!query.StartsWith('/'))
        {
            throw new NotSupportedException(RelativeQueryError);
        }

        var segments = MetadataQuery.Split(query);
        if (segments.Count == 0)
        {
            return null;
        }

        if (IsContainer(_format) && !MetadataQuery.IsRecognizedRoot(_format, segments[0]))
        {
            throw new IOException("The query does not identify a recognized metadata schema.");
        }

        return MetadataQuery.TryResolve(_node, segments, out var value, out var path) ? ToResult(value, path) : null;
    }

    /// <summary>Converts a stored entry to the object a query returns.</summary>
    /// <param name="value">The stored entry.</param>
    /// <param name="path">The stored keys of the entry the query found.</param>
    /// <returns>A nested metadata object for a block, a copy of an array, or the value.</returns>
    private object? ToResult(object? value, List<string> path) => value switch
    {
        MetadataNode child => CreateNested(child, path),
        Array array => array.Clone(),
        _ => value,
    };

    /// <summary>Determines whether a query resolves to an entry or a policy value.</summary>
    /// <param name="query">The query or policy name.</param>
    /// <returns>Whether the query exists.</returns>
    private bool ContainsTreeQuery(string query)
    {
        if (MetadataPolicy.IsPolicy(query))
        {
            return IsContainer(_format) && MetadataPolicy.GetSources(_format, query).Length > 0 && MetadataPolicy.Read(_node, _format, query) is not null;
        }

        if (!query.StartsWith('/'))
        {
            return false;
        }

        var segments = MetadataQuery.Split(query);
        return MetadataQuery.TryResolve(_node, segments, out _);
    }

    /// <summary>Creates the metadata object of a nested block that shares the block storage.</summary>
    /// <param name="child">The nested block.</param>
    /// <param name="path">The stored keys of the block the query found.</param>
    /// <returns>The nested metadata, frozen when this object is frozen.</returns>
    private BitmapMetadata CreateNested(MetadataNode child, List<string> path)
    {
        var parent = _location.TrimEnd('/');
        var location = $"{parent}/{string.Join('/', path)}";
        var name = path[^1];
        var bracket = name.IndexOf('[');
        var result = new BitmapMetadata(child.Format ?? (bracket < 0 ? name : name[..bracket]), location, child, _readOnly);
        if (IsFrozen)
        {
            result.Freeze();
        }

        return result;
    }

    /// <summary>Rejects modification of read-only metadata.</summary>
    private void VerifyWritable()
    {
        if (!_readOnly)
        {
            return;
        }

        throw new InvalidOperationException(ReadOnlyError);
    }

    /// <summary>Applies a query write to the block tree.</summary>
    /// <param name="query">The query or policy name.</param>
    /// <param name="value">The value.</param>
    private void SetTreeQuery(string query, object value)
    {
        if (MetadataPolicy.IsPolicy(query))
        {
            if (!IsContainer(_format))
            {
                throw new NotSupportedException("Policies apply to containers only.");
            }

            MetadataPolicyWriter.Write(_node, _format, query, value);
            return;
        }

        if (!query.StartsWith('/'))
        {
            throw new NotSupportedException(RelativeQueryError);
        }

        MetadataWriter.Set(_node, _format, IsContainer(_format), query, value);
    }

    /// <summary>Applies a query removal to the block tree.</summary>
    /// <param name="query">The query.</param>
    private void RemoveTreeQuery(string query)
    {
        if (MetadataPolicy.IsPolicy(query))
        {
            if (!IsContainer(_format))
            {
                throw new NotSupportedException("Policies apply to containers only.");
            }

            MetadataPolicyWriter.Remove(_node, _format, query);
            return;
        }

        if (!query.StartsWith('/'))
        {
            throw new NotSupportedException(RelativeQueryError);
        }

        MetadataWriter.Remove(_node, query);
    }

    /// <summary>Stores a field of a constructed GIF comment or application extension.</summary>
    /// <param name="schema">The canonical schema name.</param>
    /// <param name="field">The field name.</param>
    /// <param name="value">The value.</param>
    private void SetGifExtension(string schema, string field, object value)
    {
        var (name, valid) = GifExtensionField(schema, field, value);
        if (!valid)
        {
            throw new ArgumentException("The value has the wrong type for this metadata field.");
        }

        if (_node.Values.GetValueOrDefault(schema) is not MetadataNode block)
        {
            block = new();
            _node.Values[schema] = block;
        }

        block.Values[name] = value;
    }
}
