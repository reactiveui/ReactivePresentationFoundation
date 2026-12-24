// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Media.Imaging;

/// <summary>Stores bitmap metadata using portable metadata query schemas.</summary>
/// <remarks>
/// Constructed metadata supports GIF graphics-control and image-descriptor queries. Metadata read from
/// decoded JPEG, TIFF, JPEG XR (wmphoto), PNG and GIF files answers WIC query paths and the photo property policies read-only.
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes BitmapMetadata as an inheritable class.")]
public partial class BitmapMetadata : ImageMetadata, IEnumerable<string>
{
    /// <summary>The formats whose queries resolve over a block tree.</summary>
    private static readonly string[] TreeFormats =
    [
        "jpg", "png", "tiff", "wmphoto", "ifd", "exif", "gps", "xmp", "iptc", "app1", "irb", "8bimiptc", "tEXt", "xmpalt", "xmpbag", "xmpseq",
    ];

    /// <summary>Stores the canonical container or schema name.</summary>
    private readonly string _format;

    /// <summary>Stores the location represented by this query reader.</summary>
    private readonly string _location;

    /// <summary>Stores query values independently from dependency properties.</summary>
    private MetadataNode _node = new();

    /// <summary>Whether queries resolve over a decoded block tree with WIC query paths.</summary>
    private bool _treeMode;

    /// <summary>Whether the metadata comes from a decoder and rejects modification.</summary>
    private bool _readOnly;

    /// <summary>Whether the metadata storage has a fixed size, which the TIFF decoder and encoder report as WIC does.</summary>
    private bool _fixedSize;

    /// <summary>Initializes a new instance of the <see cref="BitmapMetadata"/> class.</summary>
    /// <param name="containerFormat">The WIC short name of the metadata container or schema.</param>
    public BitmapMetadata(string containerFormat)
    {
        ArgumentNullException.ThrowIfNull(containerFormat);
        _format = CanonicalizeFormat(containerFormat);
        _location = IsContainer(_format) ? "/" : $"/{_format}";
        _node = _format == GraphicsControlSchema ? CreateGifSchema(_format) : new MetadataNode();
        _treeMode = IsTreeFormat(_format);
        _node.Format = _treeMode ? _format : null;
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapMetadata"/> class over a decoded block tree.</summary>
    /// <param name="format">The WIC short name of the block.</param>
    /// <param name="location">The location of the block.</param>
    /// <param name="node">The block.</param>
    /// <param name="readOnly">Whether the metadata rejects modification.</param>
    /// <param name="fixedSize">Whether the metadata storage has a fixed size.</param>
    internal BitmapMetadata(string format, string location, MetadataNode node, bool readOnly, bool fixedSize = false)
    {
        _format = format;
        _location = location;
        _node = node;
        _treeMode = true;
        _readOnly = readOnly;
        _fixedSize = fixedSize;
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
            return _fixedSize;
        }
    }

    /// <summary>Gets whether the underlying metadata reader is read-only.</summary>
    public bool IsReadOnly
    {
        get
        {
            ReadPreamble();
            return _readOnly;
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
    protected override Freezable CreateInstanceCore() => _treeMode ? new BitmapMetadata(_format, _location, new MetadataNode(), false) : new BitmapMetadata(_format);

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
            names.Add(MetadataQuery.EntryName(name));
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
        "wmphoto" => "wmphoto",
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
        LogicalScreenSchema => LogicalScreenSchema,
        _ => throw new ArgumentException("The metadata format short name is not recognized."),
    };

    /// <summary>Identifies formats whose query location is the container root.</summary>
    /// <param name="format">The canonical short name.</param>
    /// <returns>Whether the format is a bitmap container.</returns>
    private static bool IsContainer(string format) => format is "jpg" or "png" or "tiff" or "wmphoto" or "gif" or "bmp" or "ico" or "webp" or "heif";

    /// <summary>Identifies the formats whose queries resolve over a block tree.</summary>
    /// <param name="format">The canonical short name.</param>
    /// <returns>Whether the format is a tree format.</returns>
    private static bool IsTreeFormat(string format) => Array.IndexOf(TreeFormats, format) >= 0;

    /// <summary>Copies all portable schema storage from a clone source.</summary>
    /// <param name="sourceFreezable">The source metadata.</param>
    private void CopyMetadata(Freezable sourceFreezable)
    {
        var source = (BitmapMetadata)sourceFreezable;
        _node = source._node.Copy();
        _treeMode = source._treeMode;
        _fixedSize = source._fixedSize;
    }
}
