// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using MS.Internal;

namespace System.Windows.Media.Imaging;

/// <summary>Loads a first-frame bitmap from a URI or caller-owned stream.</summary>
public sealed partial class BitmapImage : BitmapSource, ISupportInitialize
{
    /// <summary>Stores initialization state or image data.</summary>
    private bool _initializing;

    /// <summary>Stores initialization state or image data.</summary>
    private bool _initialized;

    /// <summary>Tracks clearing the creation options local value.</summary>
    private bool _clearingCreateOptions;

    /// <summary>Stores initialization state or image data.</summary>
    private Uri? _uriSource;

    /// <summary>Stores initialization state or image data.</summary>
    private Stream? _streamSource;

    /// <summary>Stores the selected cache option.</summary>
    private BitmapCacheOption _cacheOption;

    /// <summary>The last effective creation options.</summary>
    private BitmapCreateOptions _createOptions;

    /// <summary>Initializes a new instance of the <see cref="BitmapImage"/> class.</summary>
    public BitmapImage() { }

    /// <summary>Initializes a new instance of the <see cref="BitmapImage"/> class.</summary>
    /// <param name="uriSource">The source URI.</param>
    public BitmapImage(Uri uriSource)
    {
        ArgumentNullException.ThrowIfNull(uriSource);
        BeginInit();
        UriSource = uriSource;
        EndInit();
    }

    /// <summary>Gets or sets the source URI during initialization.</summary>
    public Uri? UriSource
    {
        get
        {
            ReadPreamble();
            return _uriSource;
        }

        set
        {
            VerifyInitializing();
            SetValue(UriSourceProperty, value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the caller-owned source stream during initialization.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Stream? StreamSource
    {
        get
        {
            ReadPreamble();
            return _streamSource;
        }

        set
        {
            VerifyInitializing();
            SetValue(StreamSourceProperty, value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets the cache option.</summary>
    public BitmapCacheOption CacheOption
    {
        get
        {
            ReadPreamble();
            return _cacheOption;
        }

        set
        {
            VerifyInitializing();
            SetValue(CacheOptionProperty, value);
            WritePostscript();
        }
    }

    /// <summary>Gets or sets options used when creating the bitmap.</summary>
    public BitmapCreateOptions CreateOptions
    {
        get => (BitmapCreateOptions)GetValue(CreateOptionsProperty);
        set => SetValue(CreateOptionsProperty, value);
    }

    /// <inheritdoc/>
    public void BeginInit()
    {
        WritePreamble();
        if (_initializing || _initialized)
        {
            throw new InvalidOperationException("A bitmap can only be initialized once.");
        }

        _initializing = true;
        WritePostscript();
    }

    /// <inheritdoc/>
    public void EndInit()
    {
        VerifyInitializing();
        if ((_streamSource is null) == (_uriSource is null))
        {
            throw new InvalidOperationException("Specify exactly one bitmap source.");
        }

        _xpsOrigin = XpsLoadingContext.ActivePackageUri;
        if ((_createOptions & BitmapCreateOptions.DelayCreation) != 0)
        {
            _initializing = false;
            _initialized = true;
            _delayPending = true;
            WritePostscript();
            return;
        }

        if (_streamSource is null && _uriSource is { IsAbsoluteUri: true } remote && remote.Scheme is "http" or "https")
        {
            BeginHttpDownload(remote);
            return;
        }

        byte[] bytes;
        if (_streamSource is { } stream)
        {
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            bytes = buffer.ToArray();
        }
        else
        {
            var uri = ResolveAgainstBase(_uriSource!);
            bytes = ReadUriBytes(uri, _xpsOrigin);
        }

        IImageDecoder decoder = ImageServices.Decoder;
        InitializeDecoded(decoder is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes, _createOptions) : decoder.Decode(bytes));
        _streamSource = null;
        _initializing = false;
        _initialized = true;
        WritePostscript();
    }

    /// <summary>Creates a modifiable copy of this image, making deep copies of its values.</summary>
    /// <returns>The modifiable copy.</returns>
    public new BitmapImage Clone() => (BitmapImage)base.Clone();

    /// <summary>Creates a modifiable copy of this image from its current values.</summary>
    /// <returns>The modifiable copy.</returns>
    public new BitmapImage CloneCurrentValue() => (BitmapImage)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override bool CanSerializeImage()
    {
        ReadPreamble();
        return _uriSource is not null;
    }

    /// <inheritdoc/>
    internal override string FormatImage() => _uriSource?.ToString() ?? base.FormatImage();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BitmapImage();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.CloneCore(sourceFreezable);
        CopyInitialization((BitmapImage)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.CloneCurrentValueCore(sourceFreezable);
        CopyInitialization((BitmapImage)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.GetAsFrozenCore(sourceFreezable);
        CopyInitialization((BitmapImage)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        _initializing = true;
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyInitialization((BitmapImage)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => !_initializing && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override void ClearValueCore(DependencyProperty dp)
    {
        if (dp != CreateOptionsProperty)
        {
            base.ClearValueCore(dp);
            return;
        }

        WritePreamble();
        bool previous = _clearingCreateOptions;
        _clearingCreateOptions = true;
        try
        {
            base.ClearValueCore(dp);
        }
        finally
        {
            _clearingCreateOptions = previous;
        }
    }

    /// <summary>Copies source configuration alongside the bitmap snapshot.</summary>
    /// <param name="source">The source bitmap.</param>
    private void CopyInitialization(BitmapImage source)
    {
        _initializing = source._initializing;
        _initialized = source._initialized;
        _uriSource = source._uriSource;
        _streamSource = source._streamSource;
        _cacheOption = source._cacheOption;
        _xpsOrigin = source._xpsOrigin;
        CopyDownload(source);
        _delayPending = (_createOptions & BitmapCreateOptions.DelayCreation) != 0 && _download is null;
    }

    /// <summary>Checks that initialization is active.</summary>
    private void VerifyInitializing()
    {
        WritePreamble();
        if (_initializing && !_initialized)
        {
            return;
        }

        throw new InvalidOperationException("Bitmap properties can only be set between BeginInit and EndInit.");
    }
}
