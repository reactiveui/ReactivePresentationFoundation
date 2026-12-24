// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;

namespace System.Windows.Media.Imaging;

/// <summary>Provides portable GIF metadata query operations.</summary>
public partial class BitmapMetadata
{
    /// <summary>The canonical graphics-control extension schema name.</summary>
    private const string GraphicsControlSchema = "grctlext";

    /// <summary>The canonical image-descriptor schema name.</summary>
    private const string ImageDescriptorSchema = "imgdesc";

    /// <summary>The number of split segments in a schema-local leaf query.</summary>
    private const int LeafQuerySegmentCount = 2;

    /// <summary>The number of split segments in a container schema-leaf query.</summary>
    private const int ContainerLeafQuerySegmentCount = 3;

    /// <summary>Determines whether a metadata query resolves to a stored value or schema.</summary>
    /// <param name="query">The absolute metadata query.</param>
    /// <returns>Whether the value exists.</returns>
    public bool ContainsQuery(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        ReadPreamble();
        return _treeMode ? ContainsTreeQuery(query) : ContainsPortableQuery(query);
    }

    /// <summary>Retrieves a metadata value or a reader for a nested schema.</summary>
    /// <param name="query">The absolute metadata query.</param>
    /// <returns>The value, a schema reader, or null when a supported query is absent.</returns>
#nullable disable annotations
    public object GetQuery(string query)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(query);
        ReadPreamble();
        if (_treeMode)
        {
            return GetTreeQuery(query);
        }

        if (IsNestedGifPath(query) || IsEmptyPolicyQuery(query))
        {
            return null;
        }

        ValidateQuery(query);
        if (!TryResolveQuery(query, out var node, out var name))
        {
            return null;
        }

        if (!node.Values.TryGetValue(name, out var value))
        {
            if (node.Values.Count != 0)
            {
                ValidateKnownLeaf(query, node, name);
            }

            return null;
        }

        if (value is not MetadataNode schema)
        {
            return value;
        }

        var result = new BitmapMetadata(name) { _node = schema };
        if (IsFrozen)
        {
            result.Freeze();
        }

        return result;
    }

    /// <summary>Removes an existing supported metadata value or schema.</summary>
    /// <param name="query">The absolute metadata query.</param>
    public void RemoveQuery(string query)
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(query);
        VerifyWritable();
        if (IsWritableTree)
        {
            RemoveTreeQuery(query);
            return;
        }

        if (IsNestedGifPath(query))
        {
            return;
        }

        ValidateQuery(query);
        if (!TryResolveQuery(query, out var node, out var name))
        {
            return;
        }

        ValidateKnownLeaf(query, node, name);
        if (IsLeafNode(node) && node.Values.ContainsKey(name))
        {
            throw new NotSupportedException("The GIF metadata field cannot be removed.");
        }

        _ = node.Values.Remove(name);
    }

    /// <summary>Sets a typed value in a supported metadata schema.</summary>
    /// <param name="query">The absolute metadata query.</param>
    /// <param name="value">The exactly typed metadata value.</param>
#nullable disable annotations
    public void SetQuery(string query, object value)
#nullable restore annotations
    {
        WritePreamble();
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(value);
        VerifyWritable();
        if (IsWritableTree)
        {
            SetTreeQuery(query, value);
        }
        else
        {
            SetPortableQuery(query, value);
        }

        WritePostscript();
    }

    /// <summary>Builds the fields exposed by a newly materialized GIF schema.</summary>
    /// <param name="schema">The GIF schema name.</param>
    /// <returns>The schema with its native default field values.</returns>
    private static MetadataNode CreateGifSchema(string schema)
    {
        var node = new MetadataNode();
        if (schema == GraphicsControlSchema)
        {
            node.Values.Add("Disposal", (byte)0);
            node.Values.Add("UserInputFlag", false);
            node.Values.Add("TransparencyFlag", false);
            node.Values.Add("Delay", (ushort)0);
            node.Values.Add("TransparentColorIndex", (byte)0);
        }
        else
        {
            node.Values.Add("Left", (ushort)0);
            node.Values.Add("Top", (ushort)0);
            node.Values.Add("Width", (ushort)0);
            node.Values.Add("Height", (ushort)0);
            node.Values.Add("LocalColorTableFlag", false);
            node.Values.Add("InterlaceFlag", false);
            node.Values.Add("SortFlag", false);
            node.Values.Add("LocalColorTableSize", (byte)0);
        }

        return node;
    }

    /// <summary>Materializes descriptor defaults after its first valid field assignment.</summary>
    /// <param name="schema">The GIF schema name.</param>
    /// <param name="node">The schema storage.</param>
    private static void EnsureDescriptorDefaults(string schema, MetadataNode node)
    {
        if (schema != ImageDescriptorSchema || node.Values.Count != 0)
        {
            return;
        }

        foreach (var (name, value) in CreateGifSchema(schema).Values)
        {
            node.Values.Add(name, value);
        }
    }

    /// <summary>Validates field spelling and its required WIC variant type.</summary>
    /// <param name="schema">The GIF schema name.</param>
    /// <param name="leaf">The field name.</param>
    /// <param name="value">The proposed field value.</param>
    /// <returns>The canonical field name.</returns>
    private static string ValidateGifValue(string schema, string leaf, object value)
    {
        var fields = CreateGifSchema(schema).Values;
        foreach (var (name, defaultValue) in fields)
        {
            if (!string.Equals(name, leaf, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (defaultValue.GetType() != value.GetType())
            {
                throw new ArgumentException("The value has the wrong type for this metadata field.");
            }

            return name;
        }

        throw new ArgumentException("The GIF metadata field is not recognized.");
    }

    /// <summary>Recognizes the portable GIF schema names.</summary>
    /// <param name="name">The candidate schema name.</param>
    /// <returns>Whether the name identifies a supported GIF schema.</returns>
    private static bool IsGifSchemaName(string name) =>
        string.Equals(name, GraphicsControlSchema, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, ImageDescriptorSchema, StringComparison.OrdinalIgnoreCase);

    /// <summary>Recognizes other GIF schemas whose absent values can be queried.</summary>
    /// <param name="name">The candidate schema name.</param>
    /// <returns>Whether the schema belongs to the GIF container.</returns>
    private static bool IsAdditionalGifSchemaName(string name) =>
        string.Equals(name, "logscrdesc", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "commentext", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "appext", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "plaintext", StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies common non-camera WPF property policies.</summary>
    /// <param name="query">The property policy query.</param>
    /// <returns>Whether the policy is a supported empty common property.</returns>
    private static bool IsCommonPolicy(string query) => query is
        "System.ApplicationName" or "System.Author" or "System.Comment" or "System.Copyright" or "System.Keywords" or "System.Title";

    /// <summary>Identifies camera and rating property policies.</summary>
    /// <param name="query">The property policy query.</param>
    /// <returns>Whether the policy is a supported empty camera property.</returns>
    private static bool IsCameraPolicy(string query) => query is
        "System.Photo.CameraManufacturer" or "System.Photo.CameraModel" or "System.Photo.DateTaken" or "System.SimpleRating";

    /// <summary>Sets a field of the constructed GIF schemas.</summary>
    /// <param name="query">The absolute metadata query.</param>
    /// <param name="value">The exactly typed metadata value.</param>
    private void SetPortableQuery(string query, object value)
    {
        if (IsNestedGifPath(query))
        {
            throw new ArgumentException(UnknownFieldError);
        }

        ValidateQuery(query);
        var segments = query.Split('/');
        if (_format == LogicalScreenSchema)
        {
            SetScreenField(segments[1], value);
            return;
        }

        SetGifQuery(segments, value);
    }

    /// <summary>Writes a validated GIF container or block path.</summary>
    /// <param name="segments">The query segments.</param>
    /// <param name="value">The value of the field.</param>
    private void SetGifQuery(string[] segments, object value)
    {
        var schemaName = _format == "gif" ? segments[1].ToLowerInvariant() : _format;
        if (_format == "gif" && segments.Length == LeafQuerySegmentCount)
        {
            throw new FileFormatException("A GIF metadata block cannot be replaced with this value.");
        }

        var leaf = _format == "gif" && segments.Length == ContainerLeafQuerySegmentCount ? segments[2] : segments[1];
        if (_format == "gif" && segments.Length == ContainerLeafQuerySegmentCount && IsExtensionSchemaName(schemaName))
        {
            SetGifExtension(schemaName, leaf, value);
            return;
        }

        if (!IsGifSchemaName(schemaName))
        {
            throw new NotSupportedException("The metadata schema has no portable writer implementation.");
        }

        StoreGifField(schemaName, leaf, value);
    }

    /// <summary>Stores a validated field of a constructed GIF schema.</summary>
    /// <param name="schemaName">The canonical schema name.</param>
    /// <param name="leaf">The field name as written.</param>
    /// <param name="value">The exactly typed metadata value.</param>
    private void StoreGifField(string schemaName, string leaf, object value)
    {
        var node = _node;
        if (_format == "gif")
        {
            ref var existing = ref CollectionsMarshal.GetValueRefOrAddDefault(_node.Values, schemaName, out _);
            existing ??= schemaName == GraphicsControlSchema ? CreateGifSchema(schemaName) : new MetadataNode();
            node = (MetadataNode)existing;
        }

        var canonicalLeaf = ValidateGifValue(schemaName, leaf, value);
        EnsureDescriptorDefaults(schemaName, node);
        node.Values[canonicalLeaf] = value;
    }

    /// <summary>Determines whether a query resolves in the constructed GIF schemas.</summary>
    /// <param name="query">The absolute metadata query.</param>
    /// <returns>Whether the value exists.</returns>
    private bool ContainsPortableQuery(string query)
    {
        if (!TryResolveQuery(query, out var node, out var name))
        {
            return false;
        }

        if (node.Values.ContainsKey(name))
        {
            return true;
        }

        if (node.Values.Count != 0)
        {
            ValidateKnownLeaf(query, node, name);
        }

        return false;
    }

    /// <summary>Identifies a nested path on a standalone GIF metadata block.</summary>
    /// <param name="query">The query path.</param>
    /// <returns>Whether the query traverses a child of a leaf block.</returns>
    private bool IsNestedGifPath(string query) =>
        _format is GraphicsControlSchema or ImageDescriptorSchema or LogicalScreenSchema && query.StartsWith('/') && query.AsSpan(1).Contains('/');

    /// <summary>Determines whether a node represents a supported GIF leaf schema.</summary>
    /// <param name="node">The resolved query node.</param>
    /// <returns>Whether the node contains GIF schema leaves.</returns>
    private bool IsLeafNode(MetadataNode node) => _format == LogicalScreenSchema || IsGifSchemaName(_format) || (_format == "gif" && !ReferenceEquals(node, _node));

    /// <summary>Identifies supported unset WPF policy properties in newly created metadata.</summary>
    /// <param name="query">The property policy query.</param>
    /// <returns>Whether the policy is available and has no portable value.</returns>
    private bool IsEmptyPolicyQuery(string query)
    {
        if (_format is not ("jpg" or "png" or "tiff"))
        {
            return false;
        }

        return IsCommonPolicy(query) || IsCameraPolicy(query) || (query == "System.Subject" && _format != "png");
    }

    /// <summary>Rejects unknown fields on an existing supported GIF schema.</summary>
    /// <param name="query">The requested path.</param>
    /// <param name="node">The resolved schema.</param>
    /// <param name="name">The field name.</param>
    private void ValidateKnownLeaf(string query, MetadataNode node, string name)
    {
        if (!IsLeafNode(node))
        {
            return;
        }

        var schema = _format == "gif" ? query.Split('/')[1].ToLowerInvariant() : _format;
        if (schema == LogicalScreenSchema)
        {
            foreach (var field in LogicalScreenFields)
            {
                if (string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            throw new ArgumentException(UnknownFieldError);
        }

        if (!IsGifSchemaName(schema) || CreateGifSchema(schema).Values.ContainsKey(name))
        {
            return;
        }

        throw new ArgumentException("The GIF metadata field is not recognized.");
    }

    /// <summary>Checks query syntax and rejects schemas that have no portable implementation.</summary>
    /// <param name="query">The query to validate.</param>
    private void ValidateQuery(string query)
    {
        if (!query.StartsWith('/'))
        {
            throw new NotSupportedException("Metadata policy mappings and relative queries are not supported.");
        }

        var segments = query.Split('/');
        if (_format == "gif")
        {
            if (!IsGifSchemaName(segments[1]) && !IsAdditionalGifSchemaName(segments[1]))
            {
                throw new IOException("The query does not identify a recognized GIF metadata schema.");
            }

            if (segments.Length <= ContainerLeafQuerySegmentCount)
            {
                return;
            }
        }
        else if ((_format == LogicalScreenSchema || IsGifSchemaName(_format)) && segments.Length == LeafQuerySegmentCount)
        {
            return;
        }

        throw new NotSupportedException("The metadata schema or query path has no portable implementation.");
    }

    /// <summary>Resolves a supported path without throwing for absent or malformed queries.</summary>
    /// <param name="query">The requested query.</param>
    /// <param name="node">The schema owning the requested entry.</param>
    /// <param name="name">The final query segment.</param>
    /// <returns>Whether the query can be resolved in the available schema tree.</returns>
    private bool TryResolveQuery(string query, out MetadataNode node, out string name)
    {
        node = _node;
        name = string.Empty;
        if (!query.StartsWith('/'))
        {
            return false;
        }

        var segments = query.Split('/');
        if (segments.Length == LeafQuerySegmentCount)
        {
            name = segments[1];
            return true;
        }

        if (_format != "gif" || segments.Length != ContainerLeafQuerySegmentCount || !_node.Values.TryGetValue(segments[1], out var child) || child is not MetadataNode schema)
        {
            return false;
        }

        node = schema;
        name = segments[2];
        return true;
    }
}
