// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Net;
using System.Net.Http;

namespace System.Windows.Media.Imaging;

/// <summary>Provides synchronous host-backed container snapshots.</summary>
public abstract partial class BitmapDecoder
{
    /// <summary>Creates a decoder with a stable, frozen frame collection.</summary>
    /// <param name="bytes">The encoded image data.</param>
    /// <param name="host">The complete-container decoder.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <param name="cacheOption">The requested cache option.</param>
    /// <param name="sourceUri">The optional original file URI.</param>
    /// <param name="originalWritable">Whether the original stream was writable.</param>
    /// <returns>The initialized decoder.</returns>
    internal static BitmapDecoder CreateSnapshot(byte[] bytes, IImageFrameDecoder host, BitmapCreateOptions options, BitmapCacheOption cacheOption, Uri? sourceUri, bool originalWritable)
    {
        ValidateOnLoad(bytes, host, cacheOption);
        var container = new DecodedContainer(bytes, host, options, cacheOption, sourceUri, originalWritable);
        var result = CreateDecoder(container);
        result.Initialize(options, cacheOption);
        return result;
    }

    /// <summary>Reads and validates a container for a format-specific decoder constructor.</summary>
    /// <param name="stream">The encoded source, which remains open.</param>
    /// <param name="expected">The container format the decoder requires.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <param name="cacheOption">The requested cache option.</param>
    /// <returns>The owned container.</returns>
    internal static DecodedContainer OpenContainer(Stream stream, BitmapContainerFormat expected, BitmapCreateOptions options, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var start = stream.CanSeek ? stream.Position : 0;
        var bytes = ReadEncodedBytes(stream);
        var container = Open(bytes, expected, GetFrameDecoder(bytes), options, cacheOption, null, stream.CanWrite);
        container.AttachSource(stream, start, cacheOption);
        return container;
    }

    /// <summary>Reads and validates a container from a URI for a format-specific decoder constructor.</summary>
    /// <remarks>As in WPF, the URI is read synchronously: a file, a relative path, a package, FTP, HTTP or HTTPS.</remarks>
    /// <param name="uri">The encoded source URI.</param>
    /// <param name="expected">The container format the decoder requires.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <param name="cacheOption">The requested cache option.</param>
    /// <returns>The owned container.</returns>
    internal static DecodedContainer OpenContainer(Uri uri, BitmapContainerFormat expected, BitmapCreateOptions options, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (uri.IsAbsoluteUri && !MS.Internal.XpsLoadingContext.IsUriAllowedInCurrentContext(uri))
        {
            throw new FileFormatException("The bitmap URI references a resource outside the originating XPS package.");
        }

        var bytes = IsHttpUri(uri) ? ReadHttpBytes(uri) : ReadDecoderUriBytes(uri);
        return Open(bytes, expected, GetFrameDecoder(bytes), options, cacheOption, uri, false);
    }

    /// <summary>Returns the registered frame decoder, or the managed JPEG XR decoder for JPEG XR data when the host registers none.</summary>
    /// <param name="bytes">The encoded container.</param>
    /// <returns>The frame decoder.</returns>
    internal static IImageFrameDecoder GetFrameDecoder(ReadOnlySpan<byte> bytes)
    {
        if (ImageServices.RegisteredDecoder is IImageFrameDecoder host)
        {
            return host;
        }

        return JpegXrContainer.IsJpegXr(bytes) ? JpegXrFrameDecoder.Instance : GetFrameDecoder();
    }

    /// <summary>Decodes frames immediately only for OnLoad without DelayCreation, as WPF does; unrecognized data is always decoded so that the host can reject it.</summary>
    /// <param name="options">The bitmap creation options.</param>
    /// <param name="cacheOption">The requested cache option.</param>
    internal void Initialize(BitmapCreateOptions options, BitmapCacheOption cacheOption)
    {
        var deferred = (options & BitmapCreateOptions.DelayCreation) != 0 || cacheOption != BitmapCacheOption.OnLoad;
        if (deferred && _container is { Format: not BitmapContainerFormat.Unknown })
        {
            return;
        }

        _ = Frames;
    }

    /// <summary>Retains the first downloading frame when the real container becomes available.</summary>
    /// <param name="frame">The original mutable placeholder.</param>
    internal void RetainDownloadingFrame(BitmapFrame frame)
    {
        var container = GetContainer();
        var completedFrames = container.GetFrames(this);
        var frames = new BitmapFrame[completedFrames.Count];
        completedFrames.CopyTo(frames, 0);
        frame.CompleteDownload(frames[0], this);
        frames[0] = frame;
        container.SetFrames(Array.AsReadOnly(frames));
    }

    /// <summary>Decodes a frame thumbnail through an optional host capability.</summary>
    /// <param name="frameIndex">The frame index in decoded order.</param>
    /// <param name="frame">The immutable frame pixel snapshot.</param>
    /// <returns>A frozen thumbnail, or null when no thumbnail is available.</returns>
    internal BitmapSource? DecodeFrameThumbnail(int frameIndex, BitmapSource frame) => _container?.DecodeFrameThumbnail(frameIndex, frame);

    /// <summary>Reads known URI sources through their existing paths and registered custom request prefixes through WebRequest.</summary>
    /// <param name="uri">The image source.</param>
    /// <returns>The encoded image bytes.</returns>
    private static byte[] ReadDecoderUriBytes(Uri uri)
    {
        if (!uri.IsAbsoluteUri || uri.IsFile || IsHttpUri(uri) || IsFtpUri(uri) ||
            string.Equals(uri.Scheme, System.IO.Packaging.PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            return BitmapImage.ReadUriBytes(uri, MS.Internal.XpsLoadingContext.ActivePackageUri, ReadEncodedBytes);
        }

        var request = WebRequest.Create(uri);
        using var response = request.GetResponse();
        using var stream = response.GetResponseStream();
        return ReadEncodedBytes(stream);
    }

    /// <summary>Validates the container signature and cache-time content.</summary>
    /// <param name="bytes">The encoded bytes.</param>
    /// <param name="expected">The required format.</param>
    /// <param name="host">The frame decoder.</param>
    /// <param name="options">The creation options.</param>
    /// <param name="cacheOption">The cache option.</param>
    /// <param name="sourceUri">The optional source URI.</param>
    /// <param name="originalWritable">Whether the original stream was writable.</param>
    /// <returns>The owned container.</returns>
    private static DecodedContainer Open(
        byte[] bytes,
        BitmapContainerFormat expected,
        IImageFrameDecoder host,
        BitmapCreateOptions options,
        BitmapCacheOption cacheOption,
        Uri? sourceUri,
        bool originalWritable)
    {
        if (BitmapContainers.Detect(bytes) != expected)
        {
            throw new FileFormatException("The image data does not match the format of the decoder.");
        }

        ValidateOnLoad(bytes, host, cacheOption);
        return new(bytes, host, options, cacheOption, sourceUri, originalWritable);
    }

    /// <summary>Runs the optional host validation required by the OnLoad cache option.</summary>
    /// <param name="bytes">The encoded bytes.</param>
    /// <param name="host">The frame decoder.</param>
    /// <param name="cacheOption">The cache option.</param>
    private static void ValidateOnLoad(byte[] bytes, IImageFrameDecoder host, BitmapCacheOption cacheOption)
    {
        if (BitmapContainers.Detect(bytes) == BitmapContainerFormat.Tiff)
        {
            ImageHeaderProbe.ValidateTiffLayout(bytes);
        }

        if (cacheOption != BitmapCacheOption.OnLoad || host is not IImageContainerOnLoadValidator validator)
        {
            return;
        }

        validator.ValidateOnLoad(bytes);
    }

    /// <summary>Creates the decoder type that matches the container format.</summary>
    /// <param name="container">The owned container.</param>
    /// <returns>The format-specific decoder.</returns>
    private static BitmapDecoder CreateDecoder(DecodedContainer container) => container.Format switch
    {
        BitmapContainerFormat.Bmp => new BmpBitmapDecoder(container),
        BitmapContainerFormat.Gif => new GifBitmapDecoder(container),
        BitmapContainerFormat.Icon => new IconBitmapDecoder(container),
        BitmapContainerFormat.Jpeg => new JpegBitmapDecoder(container),
        BitmapContainerFormat.Png => new PngBitmapDecoder(container),
        BitmapContainerFormat.Tiff => new TiffBitmapDecoder(container),
        BitmapContainerFormat.Wmp => new WmpBitmapDecoder(container),
        _ => new SnapshotBitmapDecoder(container),
    };

    /// <summary>Requires a host that explicitly supports decoding the complete container.</summary>
    /// <returns>The registered frame decoder.</returns>
    private static IImageFrameDecoder GetFrameDecoder() => ImageServices.Decoder as IImageFrameDecoder ??
        throw new NotSupportedException("The rendering host must register an IImageFrameDecoder to decode complete bitmap containers.");

    /// <summary>Downloads an HTTP or HTTPS image synchronously, as the format-specific decoders of WPF do (<c>ProcessHttpFiles</c>).</summary>
    /// <param name="uri">The absolute HTTP or HTTPS URI.</param>
    /// <returns>The encoded bytes.</returns>
    /// <exception cref="WebException">The request failed or the server answered with an error status.</exception>
    private static byte[] ReadHttpBytes(Uri uri)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = MS.Internal.WebClients.Send(request);
            _ = response.EnsureSuccessStatusCode();
            using var stream = response.Content.ReadAsStream();
            return ReadEncodedBytes(stream);
        }
        catch (HttpRequestException exception)
        {
            var status = exception.StatusCode.HasValue ? WebExceptionStatus.ProtocolError : WebExceptionStatus.ConnectFailure;
            throw new WebException(exception.Message, exception, status, null);
        }
        catch (TaskCanceledException exception)
        {
            throw new WebException(exception.Message, exception, WebExceptionStatus.Timeout, null);
        }
    }

    /// <summary>Stores the decoded state separately from the public decoder contract.</summary>
    /// <param name="bytes">The owned encoded image bytes.</param>
    /// <param name="host">The captured frame decoder.</param>
    /// <param name="options">The creation options.</param>
    /// <param name="cacheOption">The cache option; <see cref="BitmapCacheOption.None"/> leaves the frame pixels as the codec produces them.</param>
    /// <param name="sourceUri">The optional source file URI.</param>
    /// <param name="originalWritable">Whether the original stream was writable.</param>
    internal sealed class DecodedContainer(byte[] bytes, IImageFrameDecoder host, BitmapCreateOptions options, BitmapCacheOption cacheOption, Uri? sourceUri, bool originalWritable)
    {
        /// <summary>The completed frame collection.</summary>
        private ReadOnlyCollection<BitmapFrame>? _frames;

        /// <summary>The cached global palette, when present.</summary>
        private BitmapPalette? _palette;

        /// <summary>The cached container-level metadata, when present.</summary>
        private BitmapMetadata? _metadata;

        /// <summary>The writable, seekable stream the container was read from, kept for in-place metadata updates.</summary>
        private Stream? _source;

        /// <summary>The position of the container within the source stream.</summary>
        private long _sourceStart;

        /// <summary>Gets the detected container format.</summary>
        internal BitmapContainerFormat Format { get; } = BitmapContainers.Detect(bytes);

        /// <summary>Gets the codec information of the detected format, or null when the format is unknown.</summary>
        internal BitmapCodecInfo? CodecInfo => Format == BitmapContainerFormat.Unknown ? null : field ??=
            OperatingSystem.IsWindows() ? NativeBitmapCodecInfo.Create(Format) : new BuiltInBitmapCodecInfo(Format, false);

        /// <summary>Gets the source file URI.</summary>
        internal Uri? SourceUri { get; } = sourceUri;

        /// <summary>Gets whether the original caller-owned stream was writable.</summary>
        internal bool OriginalWritable { get; } = originalWritable;

        /// <summary>Gets whether the native decoder of the format has no global color contexts, which is the case for every built-in format ("Creating a Bitmap Decoder").</summary>
        internal bool HasNoDecoderColorContexts => Format != BitmapContainerFormat.Unknown;

        /// <summary>Gets whether the native decoder of the format has no global preview; only the HD Photo decoder has one ("Creating a Bitmap Decoder").</summary>
        internal bool HasNoDecoderPreview => Format is not (BitmapContainerFormat.Unknown or BitmapContainerFormat.Wmp);

        /// <summary>Gets whether the native decoder of the format has no global thumbnail, which is the case for every built-in format ("Creating a Bitmap Decoder").</summary>
        internal bool HasNoDecoderThumbnail => Format != BitmapContainerFormat.Unknown;

        /// <summary>Gets whether the native decoder of the format has no global palette; only GIF has a global color table, and the HD Photo decoder reports none.</summary>
        internal bool HasNoGlobalPalette => Format is BitmapContainerFormat.Bmp or BitmapContainerFormat.Icon or BitmapContainerFormat.Png
            or BitmapContainerFormat.Jpeg or BitmapContainerFormat.Tiff or BitmapContainerFormat.Wmp;

        /// <summary>Gets whether the container format has an in-place metadata writer.</summary>
        internal bool IsWritableFormat => Format is BitmapContainerFormat.Jpeg or BitmapContainerFormat.Png or BitmapContainerFormat.Tiff or BitmapContainerFormat.Gif;

        /// <summary>Gets whether this container has no decoder-level metadata reader; GIF is the only built-in format with container metadata ("GetMetadataQueryReader").</summary>
        internal bool HasNoContainerMetadata => Format is not (BitmapContainerFormat.Unknown or BitmapContainerFormat.Gif);

        /// <summary>Publishes the completed collection containing the original downloading frame.</summary>
        /// <param name="frames">The completed frame collection.</param>
        internal void SetFrames(ReadOnlyCollection<BitmapFrame> frames) => _frames = frames;

        /// <summary>Decodes and validates an optional host-supplied thumbnail.</summary>
        /// <param name="frameIndex">The frame index.</param>
        /// <param name="frame">The immutable frame pixels.</param>
        /// <returns>The frozen thumbnail, or null.</returns>
        internal BitmapSource? DecodeFrameThumbnail(int frameIndex, BitmapSource frame)
        {
            if (Format == BitmapContainerFormat.Wmp)
            {
                return JpegXrDecoder.DecodeThumbnail(bytes, frameIndex);
            }

            if (host is not IImageFrameThumbnailDecoder thumbnailDecoder)
            {
                return null;
            }

            var thumbnail = thumbnailDecoder.DecodeFrameThumbnail(bytes, frameIndex, frame, options);
            if (thumbnail?.IsFrozen == false)
            {
                throw new InvalidOperationException("The image thumbnail decoder must return an independently owned, frozen snapshot.");
            }

            return thumbnail;
        }

        /// <summary>Keeps the source stream for in-place metadata updates when it is writable and seekable and not closed after loading.</summary>
        /// <param name="stream">The source stream.</param>
        /// <param name="start">The position of the container within the stream.</param>
        /// <param name="cacheOption">The cache option of the decoder.</param>
        internal void AttachSource(Stream stream, long start, BitmapCacheOption cacheOption)
        {
            if (cacheOption == BitmapCacheOption.OnLoad || !stream.CanWrite || !stream.CanSeek)
            {
                return;
            }

            _source = stream;
            _sourceStart = start;
        }

        /// <summary>Creates a writer that edits the metadata of one frame in the source stream.</summary>
        /// <param name="owner">The decoder that owns the frames.</param>
        /// <param name="frameIndex">The frame index.</param>
        /// <param name="container">Whether the writer edits the container metadata, which only GIF files have, instead of the frame metadata.</param>
        /// <returns>The writer.</returns>
        internal InPlaceBitmapMetadataWriter CreateInPlaceWriter(BitmapDecoder owner, int frameIndex, bool container)
        {
            var stream = _source ?? throw new InvalidOperationException("The decoder holds no writable, seekable stream; BitmapCacheOption.OnLoad releases it.");
            var start = _sourceStart;
            if (Format == BitmapContainerFormat.Gif && container)
            {
                return CreateContainerWriter(stream, start);
            }

            if (!IsWritableFormat)
            {
                throw new NotSupportedException("In-place metadata writing is implemented for JPEG, PNG, TIFF and GIF images only.");
            }

            var frames = GetFrames(owner);
            if (frameIndex >= frames.Count || frames[frameIndex].Metadata is not BitmapMetadata frameMetadata)
            {
                throw new NotSupportedException("The frame has no metadata to update.");
            }

            return CreateFrameWriter(stream, start, frameIndex, frameMetadata.RootNode.Copy());
        }

        /// <summary>Reads the container-level metadata of the file on first access.</summary>
        /// <returns>The frozen metadata, or null when the format has no container-level metadata reader.</returns>
        internal BitmapMetadata? GetContainerMetadata()
        {
            if (Format != BitmapContainerFormat.Gif)
            {
                return null;
            }

            if (_metadata is null && ImageMetadataReader.ReadGifContainer(bytes) is { } root)
            {
                _metadata = BitmapMetadata.CreateDecoded(root);
            }

            return _metadata;
        }

        /// <summary>Reads the GIF global color table without substituting a frame-local palette.</summary>
        /// <returns>The global palette or null when the supported container has none.</returns>
        internal BitmapPalette? GetPalette()
        {
            if (HasNoGlobalPalette)
            {
                return null;
            }

            if (Format != BitmapContainerFormat.Gif)
            {
                throw new NotSupportedException("The global palette of this container format is not available from the registered image snapshot host.");
            }

            const int HeaderLength = 13;
            const int GlobalTableFlag = 0x80;
            const int SizeMask = 7;
            const int ColorComponents = 3;
            const int PackedFieldsOffset = 10;
            const int GreenOffset = 1;
            const int BlueOffset = 2;
            if (bytes.Length < HeaderLength)
            {
                throw new FormatException("The GIF logical screen descriptor is incomplete.");
            }

            if ((bytes[PackedFieldsOffset] & GlobalTableFlag) == 0)
            {
                return null;
            }

            if (_palette is not null)
            {
                return _palette;
            }

            var count = 1 << ((bytes[PackedFieldsOffset] & SizeMask) + 1);
            if (bytes.Length < HeaderLength + (count * ColorComponents))
            {
                throw new FormatException("The GIF global color table is incomplete.");
            }

            var colors = new Color[count];
            for (var i = 0; i < count; i++)
            {
                var offset = HeaderLength + (i * ColorComponents);
                colors[i] = Color.FromRgb(bytes[offset], bytes[offset + GreenOffset], bytes[offset + BlueOffset]);
            }

            _palette = new(colors);
            return _palette;
        }

        /// <summary>Decodes and freezes the container frames on first access.</summary>
        /// <param name="owner">The decoder associated with every frame.</param>
        /// <returns>The stable frame collection.</returns>
        internal ReadOnlyCollection<BitmapFrame> GetFrames(BitmapDecoder owner)
        {
            if (_frames is not null)
            {
                return _frames;
            }

            var snapshots = DecodeHostFrames();
            if (snapshots.Count == 0)
            {
                throw new FormatException("The bitmap container does not contain any frames.");
            }

            var metadataRoots = ImageMetadataReader.ReadFrames(bytes, Format);
            var frames = new BitmapFrame[snapshots.Count];
            for (var i = 0; i < frames.Length; i++)
            {
                var snapshot = snapshots[i];
                if (snapshot?.IsFrozen != true)
                {
                    throw new InvalidOperationException("The image frame decoder must return independently owned, frozen frame snapshots.");
                }

                var root = i < metadataRoots.Count ? metadataRoots[i] : null;
                var contexts = EmbeddedColorProfiles.Read(bytes, Format, i, root);
                var corrected = ApplyColorProfile(ref snapshot, contexts);
                snapshot = SelectDisplayFormat(snapshot);

                var frame = BitmapFrame.CreateDecoded(snapshot, owner, i, root is null ? null : BitmapMetadata.CreateDecoded(root, Format == BitmapContainerFormat.Tiff), contexts);
                frame.IsColorCorrected = corrected;
                frame.Freeze();
                frames[i] = frame;
            }

            _frames = Array.AsReadOnly(frames);
            return _frames;
        }

        /// <summary>Gets the color contexts of the container, which no built-in native decoder reports; the profile of an image is a property of its frames.</summary>
        /// <returns>Null for a built-in format; <see cref="NotSupportedException"/> is thrown for a container whose codec is not known.</returns>
        internal ReadOnlyCollection<ColorContext>? GetDecoderColorContexts() => HasNoDecoderColorContexts
            ? null
            : throw new NotSupportedException($"BitmapDecoder {nameof(BitmapDecoder.ColorContexts)} is not available from the registered image snapshot host.");

        /// <summary>Decodes the frames with the host, and gives a failure the exception that WPF throws for the same data.</summary>
        /// <returns>The frames.</returns>
        private IReadOnlyList<BitmapSource> DecodeHostFrames()
        {
            if (bytes.Length == 0)
            {
                throw ImagingFailures.NoComponent();
            }

            try
            {
                return Format == BitmapContainerFormat.Wmp ? JpegXrDecoder.DecodeFrames(bytes) : host.DecodeFrames(bytes, options);
            }
            catch (Exception failure) when (ImagingFailures.IsMappable(failure))
            {
                var mapped = ImagingFailures.FromDecodeFailure(failure, Format);
                if (ReferenceEquals(mapped, failure))
                {
                    throw;
                }

                throw mapped;
            }
        }

        /// <summary>Chooses the WIC display layout unless original samples were requested.</summary>
        /// <param name="snapshot">The decoded frame.</param>
        /// <returns>The frame in the requested layout.</returns>
        private BitmapSource SelectDisplayFormat(BitmapSource snapshot)
        {
            return (options & BitmapCreateOptions.PreservePixelFormat) != 0 ? snapshot : Format switch
            {
                BitmapContainerFormat.Tiff => CachedBitmap.ToRenderingFormat(TiffDisplayConversion.Convert(snapshot)),
                BitmapContainerFormat.Wmp when snapshot.Format == PixelFormats.Cmyk32 => CachedBitmap.ToRenderingFormat(snapshot),
                _ => snapshot,
            };
        }

        /// <summary>Converts the pixels of a frame through its embedded profile when the options of the decoder ask for it.</summary>
        /// <param name="snapshot">The frame pixels; replaced by the converted pixels.</param>
        /// <param name="contexts">The color contexts of the frame.</param>
        /// <returns>Whether the pixels were converted.</returns>
        private bool ApplyColorProfile(ref BitmapSource snapshot, ReadOnlyCollection<ColorContext>? contexts)
        {
            if ((options & BitmapCreateOptions.IgnoreColorProfile) != 0 || cacheOption == BitmapCacheOption.None)
            {
                return false;
            }

            var converted = ColorProfileConversion.Convert(snapshot, ColorProfileConversion.FirstContext(contexts));
            var changed = !ReferenceEquals(converted, snapshot);
            snapshot = converted;
            return changed;
        }

        /// <summary>Creates the writer of the container metadata of a GIF file.</summary>
        /// <param name="stream">The source stream.</param>
        /// <param name="start">The position of the container within the stream.</param>
        /// <returns>The writer.</returns>
        private InPlaceBitmapMetadataWriter CreateContainerWriter(Stream stream, long start)
        {
            var metadata = GetContainerMetadata() ?? throw new NotSupportedException("The GIF file has no container metadata to update.");
            return new("gif", metadata.RootNode.Copy(), root => InPlaceGifUpdater.TrySave(stream, start, -1, root));
        }

        /// <summary>Creates the writer of a frame for the format of the container.</summary>
        /// <param name="stream">The source stream.</param>
        /// <param name="start">The position of the container within the stream.</param>
        /// <param name="frameIndex">The frame index.</param>
        /// <param name="copy">The copy of the frame metadata that the writer edits.</param>
        /// <returns>The writer.</returns>
        private InPlaceBitmapMetadataWriter CreateFrameWriter(Stream stream, long start, int frameIndex, MetadataNode copy)
        {
            return Format switch
            {
                BitmapContainerFormat.Jpeg => new("jpg", copy, root => InPlaceJpegUpdater.TrySave(stream, start, root)),
                BitmapContainerFormat.Png => new("png", copy, root => InPlacePngUpdater.TrySave(stream, start, root)),
                BitmapContainerFormat.Tiff => new("tiff", copy, root => InPlaceTiffUpdater.TrySave(stream, start, frameIndex, root)),
                _ => new("gif", copy, root => InPlaceGifUpdater.TrySave(stream, start, frameIndex, root)),
            };
        }
    }

    /// <summary>Adapts owned host snapshots to the WPF decoder surface.</summary>
    /// <param name="container">The owned container state.</param>
    private sealed class SnapshotBitmapDecoder(DecodedContainer container) : BitmapDecoder(container)
    {
        /// <inheritdoc/>
        internal override void SealObject()
        {
        }
    }
}
