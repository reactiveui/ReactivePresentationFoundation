// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace System.Windows.Media.Imaging;

/// <summary>Encodes <see cref="BitmapFrame"/> instances into a bitmap container.</summary>
/// <remarks>
/// PNG, BMP, GIF, TIFF and baseline JPEG are encoded natively. Windows Media Photo (JPEG XR) is
/// encoded by <see cref="WmpBitmapEncoder"/> with the managed port of the jxrlib encoder.
/// JPEG XR supports frame metadata, an embedded thumbnail and a color profile. See docs/graphics/images-and-bitmaps.md.
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1496", Justification = "WPF declares BitmapEncoder abstract.")]
public abstract class BitmapEncoder : DispatcherObject
{
    /// <summary>The built-in container format, or unknown for custom and unregistered encoders.</summary>
    private readonly BitmapContainerFormat _format;

    /// <summary>Whether this encoder is one of the built-in encoders.</summary>
    private readonly bool _isBuiltIn;

    /// <summary>Whether <see cref="Save"/> already completed.</summary>
    private bool _hasSaved;

    /// <summary>Initializes a new instance of the <see cref="BitmapEncoder"/> class for a built-in format.</summary>
    /// <param name="format">The container format.</param>
    internal BitmapEncoder(BitmapContainerFormat format)
    {
        _format = format;
        _isBuiltIn = true;
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapEncoder"/> class.</summary>
    protected BitmapEncoder()
    {
    }

    /// <summary>Gets information identifying the encoder.</summary>
    public virtual BitmapCodecInfo CodecInfo
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return field ??= _format == BitmapContainerFormat.Unknown
                ? throw new NotSupportedException("No bitmap codec is registered for this container format.")
                : new BuiltInBitmapCodecInfo(_format, true);
        }
    }

    /// <summary>Gets or sets the color contexts of the container.</summary>
    public virtual ReadOnlyCollection<ColorContext>? ColorContexts
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return null;
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            throw new InvalidOperationException("The encoder does not support container color contexts.");
        }
    }

    /// <summary>Gets or sets the frames to encode.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF exposes a settable Frames collection.")]
    public virtual IList<BitmapFrame> Frames
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return field ??= [];
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

#nullable disable annotations
    /// <summary>Gets or sets the metadata of the container.</summary>
    public virtual BitmapMetadata Metadata
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            var name = BitmapContainers.GetMetadataName(_format);
            return field ??= name is null ? null : BitmapMetadata.CreateEncoderMetadata(name, _format == BitmapContainerFormat.Tiff);
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            ArgumentNullException.ThrowIfNull(value);
            var name = BitmapContainers.GetMetadataName(_format);
            if (name is null || value.Format != name)
            {
                throw new InvalidOperationException("The metadata is not compatible with the encoder's container format.");
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the global palette.</summary>
    public virtual BitmapPalette Palette
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return field;
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

    /// <summary>Gets or sets the global preview.</summary>
    public virtual BitmapSource Preview
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return null;
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            throw new InvalidOperationException("The encoder does not support a global preview.");
        }
    }

    /// <summary>Gets or sets the global thumbnail.</summary>
    public virtual BitmapSource Thumbnail
    {
        get
        {
            VerifyAccess();
            EnsureBuiltIn();
            return field;
        }

        set
        {
            VerifyAccess();
            EnsureBuiltIn();
            ArgumentNullException.ThrowIfNull(value);
            if (_format is not (BitmapContainerFormat.Jpeg or BitmapContainerFormat.Tiff))
            {
                throw new InvalidOperationException("The encoder does not support a global thumbnail.");
            }

            field = value;
        }
    }
#nullable restore annotations

    /// <summary>Gets the container metadata of the save in progress.</summary>
    internal BitmapMetadata? ContainerMetadata { get; private set; }

    /// <summary>Creates an encoder for a container format.</summary>
    /// <param name="containerFormat">The container format GUID.</param>
    /// <returns>The encoder, or an encoder that cannot save when the container is not built in.</returns>
    public static BitmapEncoder Create(Guid containerFormat)
    {
        if (containerFormat == Guid.Empty)
        {
            throw new ArgumentException("The container format must not be empty.", nameof(containerFormat));
        }

        return BitmapContainers.FromGuid(containerFormat) switch
        {
            BitmapContainerFormat.Bmp => new BmpBitmapEncoder(),
            BitmapContainerFormat.Gif => new GifBitmapEncoder(),
            BitmapContainerFormat.Jpeg => new JpegBitmapEncoder(),
            BitmapContainerFormat.Png => new PngBitmapEncoder(),
            BitmapContainerFormat.Tiff => new TiffBitmapEncoder(),
            BitmapContainerFormat.Wmp => new WmpBitmapEncoder(),
            _ => new UnknownBitmapEncoder(),
        };
    }

    /// <summary>Encodes the frames to a stream.</summary>
    /// <param name="stream">The destination stream.</param>
    public virtual void Save(Stream stream)
    {
        VerifyAccess();
        EnsureBuiltIn();
        ArgumentNullException.ThrowIfNull(stream);
        if (_hasSaved)
        {
            throw new InvalidOperationException("The encoder can save only once.");
        }

        var source = Frames;
        if (source.Count == 0)
        {
            throw new NotSupportedException("The encoder has no frames to save.");
        }

        // WIC saves just the first JPEG XR frame, without reading later sources.
        int count = _format == BitmapContainerFormat.Wmp ? 1 : source.Count;
        var pixels = new List<EncoderFrame>(count);
        for (int i = 0; i < count; i++)
        {
            var frame = source[i];
            var encoderFrame = CreateEncoderFrame(frame);
            encoderFrame.Metadata = frame.Metadata as BitmapMetadata;
            if (_format == BitmapContainerFormat.Tiff && frame.Thumbnail is { } thumbnail)
            {
                encoderFrame.Thumbnail = EncoderFrame.From(thumbnail);
            }
            else if (_format == BitmapContainerFormat.Wmp)
            {
                encoderFrame.ColorProfile = frame.ColorContexts is { Count: > 0 } contexts ? contexts[0] : null;
                encoderFrame.Thumbnail = frame.Thumbnail is { } preview ? CreateEncoderFrame(preview) : null;
            }

            pixels.Add(encoderFrame);
        }

        ContainerMetadata = Metadata;

        var bytes = Encode(pixels);
        stream.Write(bytes, 0, bytes.Length);
        _hasSaved = true;
    }

    /// <summary>Extracts the pixels of a frame for <see cref="Encode"/>.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The pixels.</returns>
    internal virtual EncoderFrame CreateEncoderFrame(BitmapSource frame) => EncoderFrame.From(frame);

    /// <summary>Encodes frames into the container bytes.</summary>
    /// <param name="frames">The frame pixels.</param>
    /// <returns>The encoded container.</returns>
    internal virtual byte[] Encode(IReadOnlyList<EncoderFrame> frames) =>
        throw new NotSupportedException("No bitmap codec is registered for this container format.");

    /// <summary>Rejects custom encoders, which inherit no built-in state.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF base encoder members throw NotImplementedException for custom encoders.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF base encoder members throw NotImplementedException for custom encoders.")]
    private void EnsureBuiltIn()
    {
        if (_isBuiltIn)
        {
            return;
        }

        throw new NotImplementedException();
    }
}
