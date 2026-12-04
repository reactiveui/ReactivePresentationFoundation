// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Net.Cache;

namespace System.Windows.Media.Imaging;

/// <summary>Represents an individual bitmap frame and its associated metadata.</summary>
public abstract partial class BitmapFrame : BitmapSource, IUriContext
{
    /// <summary>Initializes a new instance of the <see cref="BitmapFrame"/> class.</summary>
    protected BitmapFrame()
    {
    }

    /// <summary>Gets or sets the base URI of this frame.</summary>
    public abstract Uri? BaseUri { get; set; }

    /// <summary>Gets the color profiles associated with the frame, when present.</summary>
    public abstract ReadOnlyCollection<ColorContext>? ColorContexts { get; }

    /// <summary>Gets the decoder that owns this frame, when present.</summary>
    public abstract BitmapDecoder? Decoder { get; }

    /// <summary>Gets the frame's thumbnail, when present.</summary>
    public abstract BitmapSource? Thumbnail { get; }

    /// <summary>Gets or sets whether the pixels of the frame were already converted through the embedded color profile, so that a cached bitmap built from it does not convert them again.</summary>
    internal bool IsColorCorrected { get; set; }

    /// <summary>Creates the first bitmap frame from a stream.</summary>
    /// <param name="bitmapStream">The caller-owned image stream.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Stream bitmapStream) => Create(bitmapStream, BitmapCreateOptions.None, BitmapCacheOption.Default);

    /// <summary>Creates the first bitmap frame from a stream with the requested options.</summary>
    /// <param name="bitmapStream">The caller-owned image stream.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap cache option.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);
        return BitmapDecoder.Create(bitmapStream, createOptions, cacheOption).Frames[0];
    }

    /// <summary>Creates the first bitmap frame from an image URI.</summary>
    /// <param name="bitmapUri">The image URI.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Uri bitmapUri) => Create(bitmapUri, BitmapCreateOptions.None, BitmapCacheOption.Default, null);

    /// <summary>Creates the first bitmap frame from an image URI with a request cache policy.</summary>
    /// <param name="bitmapUri">The image URI.</param>
    /// <param name="uriCachePolicy">The optional request cache policy.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Uri bitmapUri, RequestCachePolicy? uriCachePolicy) => Create(bitmapUri, BitmapCreateOptions.None, BitmapCacheOption.Default, uriCachePolicy);

    /// <summary>Creates the first bitmap frame from an image URI with the requested options.</summary>
    /// <param name="bitmapUri">The image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap cache option.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption) => Create(bitmapUri, createOptions, cacheOption, null);

    /// <summary>Creates the first bitmap frame from an image URI with the requested options and cache policy.</summary>
    /// <param name="bitmapUri">The image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap cache option.</param>
    /// <param name="uriCachePolicy">The optional request cache policy.</param>
    /// <returns>The first decoded frame.</returns>
    public static BitmapFrame Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption, RequestCachePolicy? uriCachePolicy)
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);
        return BitmapDecoder.Create(bitmapUri, createOptions, cacheOption, uriCachePolicy).Frames[0];
    }

    /// <summary>Creates a frame that retains the source's pixels and clones its bitmap metadata.</summary>
    /// <param name="source">The bitmap source.</param>
    /// <returns>The frame.</returns>
    public static BitmapFrame Create(BitmapSource source) => Create(source, null);

    /// <summary>Creates a frame that retains source pixels and a thumbnail, and clones source metadata.</summary>
    /// <param name="source">The bitmap source.</param>
    /// <param name="thumbnail">The optional thumbnail.</param>
    /// <returns>The frame.</returns>
    public static BitmapFrame Create(BitmapSource source, BitmapSource? thumbnail)
    {
        ArgumentNullException.ThrowIfNull(source);
        BitmapMetadata? metadata;
        try
        {
            metadata = source.Metadata as BitmapMetadata;
        }
        catch (NotSupportedException)
        {
            // WPF permits sources whose metadata reader is unsupported.
            metadata = null;
        }

        return Create(source, thumbnail, metadata?.Clone(), null);
    }

    /// <summary>Creates a frame that retains source pixels and the supplied metadata objects.</summary>
    /// <param name="source">The bitmap source.</param>
    /// <param name="thumbnail">The optional thumbnail.</param>
    /// <param name="metadata">The optional bitmap metadata.</param>
    /// <param name="colorContexts">The optional color profiles.</param>
    /// <returns>The frame.</returns>
    public static BitmapFrame Create(BitmapSource source, BitmapSource? thumbnail, BitmapMetadata? metadata, ReadOnlyCollection<ColorContext>? colorContexts)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.IsDownloading)
        {
            source = CachedBitmap.FromRawSnapshot(source);
            source.Freeze();
        }

        return new SourceBitmapFrame(source, thumbnail, metadata, colorContexts, null);
    }

    /// <summary>Creates a writer for updating metadata in the original encoded image.</summary>
    /// <returns>The metadata writer, or null for a frame created from a bitmap source.</returns>
    public abstract InPlaceBitmapMetadataWriter? CreateInPlaceBitmapMetadataWriter();

    /// <summary>Associates a decoded pixel source with its owning decoder.</summary>
    /// <param name="source">The decoded pixel source.</param>
    /// <param name="decoder">The owning decoder.</param>
    /// <param name="frameIndex">The frame index in decoded order.</param>
    /// <param name="metadata">The metadata read from the encoded container, or null to use the pixel source's.</param>
    /// <param name="colorContexts">The profiles embedded in the encoded container, or null.</param>
    /// <returns>The decoded frame.</returns>
    internal static BitmapFrame CreateDecoded(
        BitmapSource source,
        BitmapDecoder decoder,
        int frameIndex = 0,
        BitmapMetadata? metadata = null,
        ReadOnlyCollection<ColorContext>? colorContexts = null) =>
        new SourceBitmapFrame(source, null, metadata ?? source.Metadata as BitmapMetadata, colorContexts, decoder, frameIndex);

    /// <summary>Creates a mutable one-pixel frame while the owning decoder downloads.</summary>
    /// <param name="decoder">The downloading decoder.</param>
    /// <returns>The stable placeholder frame.</returns>
    internal static BitmapFrame CreateDownloading(BitmapDecoder decoder)
    {
        const int Stride = 4;
        const int Dpi = 96;
        var source = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Pbgra32, null, new byte[Stride], Stride);
        source.Freeze();
        return CreateDecoded(source, decoder);
    }

    /// <summary>Rebinds the original placeholder to its completed pixels and decoder.</summary>
    /// <param name="source">The independently owned completed frame.</param>
    /// <param name="decoder">The completed decoder.</param>
    internal void CompleteDownload(BitmapSource source, BitmapDecoder decoder) => ((SourceBitmapFrame)this).SetDownloadedSource(source, decoder);

    /// <summary>Publishes the pixel replacement before completion events.</summary>
    internal void RaiseDownloadedChanged() => WritePostscript();
}
