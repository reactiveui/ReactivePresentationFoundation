// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Media.Imaging;

/// <summary>Stores bitmap metadata using portable metadata query schemas.</summary>
/// <remarks>
/// The portable implementation currently supports GIF graphics-control and image-descriptor
/// queries. Other metadata schemas and container policy mappings are not yet implemented.
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes BitmapMetadata as an inheritable class.")]
public partial class BitmapMetadata : ImageMetadata, IEnumerable<string>
{
    /// <summary>Stores the canonical container or schema name.</summary>
    private readonly string _format;

    /// <summary>Stores the location represented by this query reader.</summary>
    private readonly string _location;

    /// <summary>Stores query values independently from dependency properties.</summary>
    private MetadataNode _node = new();

    /// <summary>Initializes a new instance of the <see cref="BitmapMetadata"/> class.</summary>
    /// <param name="containerFormat">The WIC short name of the metadata container or schema.</param>
    public BitmapMetadata(string containerFormat)
    {
        ArgumentNullException.ThrowIfNull(containerFormat);
        _format = CanonicalizeFormat(containerFormat);
        _location = IsContainer(_format) ? "/" : $"/{_format}";
        _node = _format == GraphicsControlSchema ? CreateGifSchema(_format) : new MetadataNode();
    }

    /// <summary>Gets the canonical metadata format name.</summary>
    public string Format
    {
        get
        {
            ReadPreamble();
            return _format;
        }
    }

    /// <summary>Gets whether the metadata storage has a fixed size.</summary>
    public bool IsFixedSize
    {
        get
        {
            ReadPreamble();
            return false;
        }
    }

    /// <summary>Gets whether the underlying metadata reader is read-only.</summary>
    public bool IsReadOnly
    {
        get
        {
            ReadPreamble();
            return false;
        }
    }

    /// <summary>Gets the location represented by this metadata query reader.</summary>
    public string Location
    {
        get
        {
            ReadPreamble();
            return _location;
        }
    }

    /// <summary>Creates a mutable, independent copy of the metadata.</summary>
    /// <returns>A deep copy of the stored metadata schemas.</returns>
    public new BitmapMetadata Clone() => (BitmapMetadata)base.Clone();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapMetadata(_format);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyMetadata(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyMetadata(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyMetadata(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyMetadata(sourceFreezable);
    }

    /// <inheritdoc/>
    IEnumerator<string> IEnumerable<string>.GetEnumerator()
    {
        ReadPreamble();
        var names = new List<string>(_node.Values.Count);
        foreach (var name in _node.Values.Keys)
        {
            names.Add($"/{name}");
        }

        return names.GetEnumerator();
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<string>)this).GetEnumerator();

    /// <summary>Recognizes canonical WIC short names without accepting codec file extensions.</summary>
    /// <param name="containerFormat">The requested short name.</param>
    /// <returns>The canonical short name.</returns>
    private static string CanonicalizeFormat(string containerFormat) => containerFormat.ToLowerInvariant() switch
    {
        "jpg" => "jpg",
        "png" => "png",
        "tiff" => "tiff",
        "gif" => "gif",
        "bmp" => "bmp",
        "ico" => "ico",
        "webp" => "webp",
        "heif" => "heif",
        "unknown" => "unknown",
        "exif" => "exif",
        "ifd" => "ifd",
        "xmp" => "xmp",
        "iptc" => "iptc",
        "app1" => "app1",
        "text" => "tEXt",
        "xmpalt" => "xmpalt",
        "xmpbag" => "xmpbag",
        "xmpseq" => "xmpseq",
        "gps" => "gps",
        "irb" => "irb",
        "8bimiptc" => "8bimiptc",
        GraphicsControlSchema => GraphicsControlSchema,
        ImageDescriptorSchema => ImageDescriptorSchema,
        _ => throw new ArgumentException("The metadata format short name is not recognized."),
    };

    /// <summary>Identifies formats whose query location is the container root.</summary>
    /// <param name="format">The canonical short name.</param>
    /// <returns>Whether the format is a bitmap container.</returns>
    private static bool IsContainer(string format) => format is "jpg" or "png" or "tiff" or "gif" or "bmp" or "ico" or "webp" or "heif";

    /// <summary>Copies all portable schema storage from a clone source.</summary>
    /// <param name="sourceFreezable">The source metadata.</param>
    private void CopyMetadata(Freezable sourceFreezable) => _node = ((BitmapMetadata)sourceFreezable)._node.Copy();

    /// <summary>Owns the metadata values for one schema.</summary>
    private sealed class MetadataNode
    {
        /// <summary>Gets the ordered schema entries.</summary>
        internal Dictionary<string, object> Values { get; } = [with(comparer: StringComparer.OrdinalIgnoreCase)];

        /// <summary>Copies a schema and every nested schema without sharing mutable dictionaries.</summary>
        /// <returns>The independent schema.</returns>
        internal MetadataNode Copy()
        {
            var result = new MetadataNode();
            foreach (var (name, value) in Values)
            {
                result.Values.Add(name, value is MetadataNode child ? child.Copy() : value);
            }

            return result;
        }
    }
}
