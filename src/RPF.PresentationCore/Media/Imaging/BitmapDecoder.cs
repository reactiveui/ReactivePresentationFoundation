// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Net.Cache;
using System.Windows.Threading;

namespace System.Windows.Media.Imaging;

/// <summary>Provides access to the frames in a bitmap container.</summary>
/// <remarks>
/// RPF loads streams, absolute file URIs and registered package resources synchronously through the rendering host's
/// <see cref="IImageFrameDecoder"/>. Returned frames are frozen, independently owned snapshots.
/// All cache options retain independent pixel snapshots; frames are decoded on first use unless the cache option is OnLoad without DelayCreation (docs/graphics/images-and-bitmaps.md).
/// HTTP and HTTPS URIs and streams that cannot seek (a closed stream included) produce an asynchronous late-bound decoder. URI decoder caching is not implemented.
/// GIF container metadata and the metadata of JPEG, TIFF, PNG and GIF frames are read from the encoded bytes (see docs/graphics/images-and-bitmaps.md).
/// The global palette, color contexts, preview, thumbnail and metadata follow the native decoders (docs/graphics/images-and-bitmaps.md): they are null for every built-in
/// format except the GIF palette and metadata; only a container whose format is not known reports <see cref="NotSupportedException"/>, and so does the preview of JPEG XR.
/// </remarks>
public abstract partial class BitmapDecoder : DispatcherObject
{
    /// <summary>The text of a built-in decoder without a URI.</summary>
    private const string ImageText = "image";

    /// <summary>The maximum encoded payload accepted by the portable snapshot decoder.</summary>
    private const int MaximumEncodedBytes = 32 * 1024 * 1024;

    /// <summary>The independently owned decoded container.</summary>
    private readonly DecodedContainer? _container;

    /// <summary>The URI retained by an asynchronous wrapper.</summary>
    private readonly Uri? _sourceUri;

    /// <summary>Whether this decoder is the initialized asynchronous wrapper.</summary>
    private readonly bool _isLateBound;

    /// <summary>The completion subscribers; synchronous loading does not raise download events.</summary>
    private EventHandler? _downloadCompleted;

    /// <summary>The failure subscribers; synchronous failures are thrown by the factory.</summary>
    private EventHandler<ExceptionEventArgs>? _downloadFailed;

    /// <summary>The progress subscribers; synchronous loading does not raise download events.</summary>
    private EventHandler<DownloadProgressEventArgs>? _downloadProgress;

    /// <summary>Initializes a new instance of the <see cref="BitmapDecoder"/> class for an asynchronous download.</summary>
    /// <param name="sourceUri">The original absolute image URI, or null for a stream that cannot seek.</param>
    internal BitmapDecoder(Uri? sourceUri)
    {
        _sourceUri = sourceUri;
        _isLateBound = true;
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapDecoder"/> class backed by an independently owned container.</summary>
    /// <param name="container">The container state.</param>
    internal BitmapDecoder(DecodedContainer container) => _container = container;

    /// <summary>Initializes a new instance of the <see cref="BitmapDecoder"/> class.</summary>
    protected BitmapDecoder()
    {
    }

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
            VerifyEventAccess();
            _downloadCompleted += value;
        }

        remove
        {
            VerifyEventAccess();
            _downloadCompleted -= value;
        }
    }

    /// <summary>Occurs when an asynchronous download fails.</summary>
    public virtual event EventHandler<ExceptionEventArgs>? DownloadFailed
    {
        add
        {
            VerifyEventAccess();
            _downloadFailed += value;
        }

        remove
        {
            VerifyEventAccess();
            _downloadFailed -= value;
        }
    }

    /// <summary>Occurs when an asynchronous download reports progress.</summary>
    public virtual event EventHandler<DownloadProgressEventArgs>? DownloadProgress
    {
        add
        {
            VerifyEventAccess();
            _downloadProgress += value;
        }

        remove
        {
            VerifyEventAccess();
            _downloadProgress -= value;
        }
    }

    /// <summary>Gets information identifying the container codec.</summary>
    public virtual BitmapCodecInfo CodecInfo => GetContainer().CodecInfo ?? GetUnavailableValue<BitmapCodecInfo>(nameof(CodecInfo));

    /// <summary>Gets the color contexts embedded in the container.</summary>
    public virtual ReadOnlyCollection<ColorContext>? ColorContexts => GetContainer().GetDecoderColorContexts();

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
    public virtual BitmapMetadata? Metadata
    {
        get
        {
            VerifyAccess();
            if (_isLateBound)
            {
                // WPF's inherited metadata reader has no initialized container on a late-bound wrapper.
                ArgumentNullException.ThrowIfNull(_container);
            }

            var container = GetContainer();
            if (container.Format == BitmapContainerFormat.Gif)
            {
                return container.GetContainerMetadata();
            }

            return container.HasNoContainerMetadata ? null : GetUnavailableValue<BitmapMetadata>(nameof(Metadata));
        }
    }

    /// <summary>Gets the global palette applying to the container.</summary>
    public virtual BitmapPalette? Palette => GetContainer().GetPalette();

    /// <summary>Gets the global preview image.</summary>
    /// <remarks>The HD Photo decoder is the only built-in decoder with a preview; RPF gives the decoded first frame, which is not verified against the Windows codec.</remarks>
    public virtual BitmapSource? Preview
    {
        get
        {
            var container = GetContainer();
            if (container.HasNoDecoderPreview)
            {
                return null;
            }

            return container.Format == BitmapContainerFormat.Wmp ? container.GetFrames(this)[0] : GetUnavailableValue<BitmapSource>(nameof(Preview));
        }
    }

    /// <summary>Gets the global thumbnail image.</summary>
    public virtual BitmapSource? Thumbnail => GetContainer().HasNoDecoderThumbnail ? null : GetUnavailableValue<BitmapSource>(nameof(Thumbnail));

    /// <summary>Gets whether the decoder was created from a URI, so that its frames can be written back as that URI.</summary>
    internal bool CanSerializeToString => (_sourceUri ?? _container?.SourceUri) is not null;

    /// <summary>Creates a decoder from the remaining bytes of a caller-owned stream.</summary>
    /// <remarks>
    /// As in WPF, a stream that cannot seek gives a downloading <see cref="LateBoundBitmapDecoder"/>: the stream is read on the thread pool
    /// and closed, and the decoder completes on the dispatcher. A seekable stream is read now and remains open.
    /// </remarks>
    /// <param name="bitmapStream">The encoded image stream.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <returns>A decoder containing frozen frames, or a late-bound decoder for a stream that cannot seek.</returns>
    public static BitmapDecoder Create(Stream bitmapStream, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(bitmapStream);
        if (!bitmapStream.CanSeek)
        {
            // Without a registered host the decoder is chosen when the bytes have been read, as for an HTTP download.
            var host = ImageServices.RegisteredDecoder is null ? null : GetFrameDecoder();
            return new LateBoundBitmapDecoder(bitmapStream, host, createOptions, cacheOption);
        }

        var start = bitmapStream.Position;
        byte[] bytes = ReadEncodedBytes(bitmapStream);
        var decoder = GetFrameDecoder(bytes);
        var created = CreateSnapshot(bytes, decoder, createOptions, cacheOption, null, bitmapStream.CanWrite);
        created._container?.AttachSource(bitmapStream, start, cacheOption);
        return created;
    }

    /// <summary>Creates a decoder from a file, relative, package, FTP, HTTP or HTTPS URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <returns>A decoder containing frozen frames.</returns>
    public static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption) =>
        Create(bitmapUri, createOptions, cacheOption, null);

    /// <summary>Creates a decoder from a file, relative, package, FTP, HTTP or HTTPS URI.</summary>
    /// <param name="bitmapUri">The encoded image URI.</param>
    /// <param name="createOptions">The bitmap creation options.</param>
    /// <param name="cacheOption">The bitmap caching option.</param>
    /// <param name="uriCachePolicy">The optional network cache directives; RPF does not provide a local HTTP response cache.</param>
    /// <returns>A decoder containing frozen frames.</returns>
    public static BitmapDecoder Create(Uri bitmapUri, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption, RequestCachePolicy? uriCachePolicy)
    {
        ArgumentNullException.ThrowIfNull(bitmapUri);
        if (bitmapUri.IsAbsoluteUri && !bitmapUri.IsFile && !IsHttpUri(bitmapUri) && !IsFtpUri(bitmapUri) &&
            !string.Equals(bitmapUri.Scheme, System.IO.Packaging.PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("BitmapDecoder supports only file, relative, pack, FTP, HTTP and HTTPS URIs.");
        }

        // As in WPF, only an absolute URI is checked against the package boundary here; a relative path is checked when it is read.
        if (bitmapUri.IsAbsoluteUri && !MS.Internal.XpsLoadingContext.IsUriAllowedInCurrentContext(bitmapUri))
        {
            throw new FileFormatException("The bitmap URI references a resource outside the originating XPS package.");
        }

        if (IsHttpUri(bitmapUri))
        {
            // Without a registered host the decoder is chosen when the bytes arrive, so that a JPEG XR download uses the managed decoder.
            var host = ImageServices.RegisteredDecoder is null ? null : GetFrameDecoder();
            return new LateBoundBitmapDecoder(bitmapUri, host, createOptions, cacheOption, uriCachePolicy);
        }

        byte[] bytes = BitmapImage.ReadUriBytes(bitmapUri, MS.Internal.XpsLoadingContext.ActivePackageUri, ReadEncodedBytes);
        return CreateSnapshot(bytes, GetFrameDecoder(bytes), createOptions, cacheOption, bitmapUri, false);
    }

    /// <summary>Creates a writer that edits metadata in the original encoded source.</summary>
    /// <returns>The metadata writer.</returns>
    public virtual InPlaceBitmapMetadataWriter CreateInPlaceBitmapMetadataWriter() => CreateInPlaceWriter(0, true);

    /// <inheritdoc/>
    public override string ToString()
    {
        VerifyAccess();
        if (_sourceUri is not null)
        {
            return _sourceUri.ToString();
        }

        if (_container is null)
        {
            // WPF formats a built-in decoder without a URI, a late-bound one included, as SafeSecurityHelper.IMAGE.
            return _isLateBound ? ImageText : base.ToString()!;
        }

        return _container.SourceUri?.ToString() ?? ImageText;
    }

    /// <summary>Creates a writer that edits the metadata of one frame in the original stream.</summary>
    /// <param name="frameIndex">The frame index.</param>
    /// <param name="containerLevel">Whether the writer edits the container metadata instead of the frame metadata.</param>
    /// <returns>The writer.</returns>
    internal InPlaceBitmapMetadataWriter CreateInPlaceWriter(int frameIndex, bool containerLevel = false)
    {
        var container = GetContainer();
        VerifyOriginalWritable();
        return container.CreateInPlaceWriter(this, frameIndex, containerLevel);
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

    /// <summary>Preserves the dispatcher check used by WPF when reading pixels from a network source.</summary>
    internal void VerifyNetworkPixelAccess()
    {
        var uri = _sourceUri ?? _container?.SourceUri;
        if (uri is null || !IsHttpUri(uri))
        {
            return;
        }

        VerifyAccess();
    }

    /// <summary>Seals a built-in decoder after initialization.</summary>
    internal abstract void SealObject();

    /// <summary>Notifies decoder subscribers after frame completion has been published.</summary>
    internal void RaiseDownloadCompleted() => _downloadCompleted?.Invoke(this, null!);

    /// <summary>Notifies decoder subscribers after frame failure has been published.</summary>
    /// <param name="args">The failure notification.</param>
    internal void RaiseDownloadFailed(ExceptionEventArgs args) => _downloadFailed?.Invoke(this, args);

    /// <summary>Notifies decoder subscribers after frame progress has been published.</summary>
    /// <param name="args">The progress notification.</param>
    internal void RaiseDownloadProgress(DownloadProgressEventArgs args) => _downloadProgress?.Invoke(this, args);

    /// <summary>Identifies the FTP scheme, which is read synchronously.</summary>
    /// <param name="uri">The image URI, which may be relative.</param>
    /// <returns>Whether the URI is absolute and uses FTP.</returns>
    private static bool IsFtpUri(Uri uri) => uri.IsAbsoluteUri && string.Equals(uri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase);

    /// <summary>Identifies supported network schemes.</summary>
    /// <param name="uri">The image URI, which may be relative.</param>
    /// <returns>Whether the URI is absolute and uses HTTP or HTTPS.</returns>
    private static bool IsHttpUri(Uri uri) => uri.IsAbsoluteUri && uri.Scheme is "http" or "https";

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

    /// <summary>Allows subscriptions on initialized snapshot and late-bound decoders.</summary>
    private void VerifyEventAccess()
    {
        VerifyAccess();
        if (_isLateBound)
        {
            return;
        }

        _ = GetContainer();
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
