// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Net.Cache;
using System.Windows.Threading;

namespace System.Windows.Media.Imaging;

/// <summary>Provides access to the frames in a bitmap container.</summary>
/// <remarks>
/// RPF currently loads streams, absolute file URIs and registered package resources synchronously through the rendering host's
/// <see cref="IImageFrameDecoder"/>. Returned frames are frozen, independently owned snapshots.
/// All cache options retain independent pixel snapshots; DelayCreation defers frame decoding.
/// WPF source-stream lifetime rules, network downloads, URI decoder caching and format-specific decoder runtime types are not implemented.
/// Container metadata, codec information, color contexts, global palettes, previews and thumbnails
/// require host capabilities that are not yet available and report <see cref="NotSupportedException"/>.
/// </remarks>
public abstract partial class BitmapDecoder : DispatcherObject
{
    /// <summary>The maximum encoded payload accepted by the portable snapshot decoder.</summary>
    private const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>The independently owned decoded container.</summary>
    private readonly DecodedContainer? _container;

    /// <summary>The completion subscribers; synchronous loading does not raise download events.</summary>
    private EventHandler? _downloadCompleted;

    /// <summary>The failure subscribers; synchronous failures are thrown by the factory.</summary>
    private EventHandler<ExceptionEventArgs>? _downloadFailed;

    /// <summary>The progress subscribers; synchronous loading does not raise download events.</summary>
    private EventHandler<DownloadProgressEventArgs>? _downloadProgress;

    /// <summary>Initializes a new instance of the <see cref="BitmapDecoder"/> class.</summary>
    protected BitmapDecoder()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapDecoder"/> class backed by an independently owned container.</summary>
    /// <param name="container">The container state.</param>
    private BitmapDecoder(DecodedContainer container) => _container = container;

    /// <summary>Finalizes an instance of the <see cref="BitmapDecoder"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1002", Justification = "WPF exposes a protected finalizer; this implementation has no unmanaged state to release.")]
    ~BitmapDecoder()
    {
    }

    /// <summary>Occurs when an asynchronous download completes.</summary>
    public virtual event EventHandler? DownloadCompleted
    {
        add
        {
            _ = GetContainer();
            _downloadCompleted += value;
        }

        remove
        {
            _ = GetContainer();
            _downloadCompleted -= value;
        }
    }

    /// <summary>Occurs when an asynchronous download fails.</summary>
    public virtual event EventHandler<ExceptionEventArgs>? DownloadFailed
    {
        add
        {
            _ = GetContainer();
            _downloadFailed += value;
        }

        remove
        {
            _ = GetContainer();
            _downloadFailed -= value;
        }
    }

    /// <summary>Occurs when an asynchronous download reports progress.</summary>
    public virtual event EventHandler<DownloadProgressEventArgs>? DownloadProgress
    {
        add
        {
            _ = GetContainer();
            _downloadProgress += value;
        }

        remove
        {
            _ = GetContainer();
            _downloadProgress -= value;
        }
    }

    /// <summary>Gets information identifying the container codec.</summary>
    public virtual BitmapCodecInfo CodecInfo => GetUnavailableValue<BitmapCodecInfo>(nameof(CodecInfo));

    /// <summary>Gets the color contexts embedded in the container.</summary>
    public virtual ReadOnlyCollection<ColorContext>? ColorContexts => GetContainer().HasKnownOptionalValues ? null : GetUnavailableValue<ReadOnlyCollection<ColorContext>>(nameof(ColorContexts));

    /// <summary>Gets the frozen frames in container order.</summary>
    public virtual ReadOnlyCollection<BitmapFrame> Frames => GetContainer().GetFrames(this);

    /// <summary>Gets a value indicating whether image data is downloading.</summary>
    public virtual bool IsDownloading
    {
        get
        {
            _ = GetContainer();
            return false;
        }
    }

    /// <summary>Gets the metadata applying to the container.</summary>
    public virtual BitmapMetadata? Metadata => GetContainer().HasNoContainerMetadata ? null : GetUnavailableValue<BitmapMetadata>(nameof(Metadata));

    /// <summary>Gets the global palette applying to the container.</summary>
    public virtual BitmapPalette? Palette => GetContainer().GetPalette();

    /// <summary>Gets the global preview image.</summary>
    public virtual BitmapSource? Preview => GetContainer().HasKnownOptionalValues ? null : GetUnavailableValue<BitmapSource>(nameof(Preview));

    /// <summary>Gets the global thumbnail image.</summary>
    public virtual BitmapSource? Thumbnail => GetContainer().HasKnownOptionalValues ? null : GetUnavailableValue<BitmapSource>(nameof(Thumbnail));

    /// <summary>Creates a decoder from the remaining bytes of a caller-owned stream.</summary>
    /// <param name="bitmapStream">The readable encoded image stream, which remains open.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <returns>A decoder containing frozen frames.</returns>
    public static BitmapDecoder Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);
        var decoder = GetFrameDecoder();
        byte[] bytes = ReadEncodedBytes(bitmapStream);
        return CreateSnapshot(bytes, decoder, createOptions, cacheOption, null, bitmapStream.CanWrite);
    }

    /// <summary>Creates a decoder from an absolute file or package URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <returns>A decoder containing frozen frames.</returns>
    public static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption) =>
        Create(bitmapUri, createOptions, cacheOption, null);

    /// <summary>Creates a decoder from an absolute file or package URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <param name="uriCachePolicy">The optional network cache policy; supported URI reads do not use a network cache.</param>
    /// <returns>A decoder containing frozen frames.</returns>
    public static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption, RequestCachePolicy? uriCachePolicy)
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);
        if (!bitmapUri.IsAbsoluteUri || (!bitmapUri.IsFile && !string.Equals(bitmapUri.Scheme, System.IO.Packaging.PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NotSupportedException("BitmapDecoder currently supports only absolute file and pack URIs; relative and network URI loading are not implemented.");
        }

        if (!MS.Internal.XpsLoadingContext.IsUriAllowedInCurrentContext(bitmapUri))
        {
            throw new FileFormatException("The bitmap URI references a resource outside the originating XPS package.");
        }

        var decoder = GetFrameDecoder();
        byte[] bytes = BitmapImage.ReadUriBytes(bitmapUri, MS.Internal.XpsLoadingContext.ActivePackageUri, ReadEncodedBytes);
        return CreateSnapshot(bytes, decoder, createOptions, cacheOption, bitmapUri, false);
    }

    /// <summary>Creates a writer that edits metadata in the original encoded source.</summary>
    /// <returns>The metadata writer.</returns>
    public virtual InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter()
    {
        _ = GetContainer();
        VerifyOriginalWritable();
        throw new NotSupportedException("In-place metadata writing is not implemented by the image snapshot host.");
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        VerifyAccess();
        return _container is null ? base.ToString()! : _container.SourceUri?.ToString() ?? "Image";
    }

    /// <summary>Checks original-source writability without restricting frozen-frame thread access.</summary>
    internal void VerifyOriginalWritable()
    {
        if (_container?.OriginalWritable == true)
        {
            return;
        }

        throw new InvalidOperationException("The original bitmap source is not writable.");
    }

    /// <summary>Seals a built-in decoder after initialization.</summary>
    internal abstract void SealObject();

    /// <summary>Reads a bounded encoded snapshot while leaving the caller's stream open.</summary>
    /// <param name="stream">The encoded source.</param>
    /// <returns>The encoded bytes.</returns>
    private static byte[] ReadEncodedBytes(Stream stream)
    {
        try
        {
            return OpenTypeFontSource.ReadBoundedBytes(stream, MaximumEncodedBytes);
        }
        catch (InvalidDataException exception)
        {
            throw new FormatException("The bitmap payload exceeds the portable decoder limit.", exception);
        }
    }

    /// <summary>Checks dispatcher access and rejects unimplemented custom-decoder base operations.</summary>
    /// <returns>The decoded container state.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base decoder members throw NotImplementedException for custom decoders.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base decoder members throw NotImplementedException for custom decoders.")]
    private DecodedContainer GetContainer()
    {
        VerifyAccess();
        return _container ?? throw new NotImplementedException();
    }

    /// <summary>Reports a capability that the snapshot host cannot supply.</summary>
    /// <typeparam name="T">The required result type.</typeparam>
    /// <param name="capability">The requested capability.</param>
    /// <returns>No value; this method always throws.</returns>
    private T GetUnavailableValue<T>(string capability)
    {
        _ = GetContainer();
        throw new NotSupportedException($"BitmapDecoder {capability} is not available from the registered image snapshot host.");
    }
}
