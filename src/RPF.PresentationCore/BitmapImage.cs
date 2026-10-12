// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Loads a first-frame bitmap snapshot from a local URI or a caller-owned stream.</summary>
public sealed class BitmapImage : BitmapSource, System.ComponentModel.ISupportInitialize
{
    /// <summary>Stores initialization state or image data.</summary>
    private bool _initializing;

    /// <summary>Stores initialization state or image data.</summary>
    private bool _initialized;

    /// <summary>Stores initialization state or image data.</summary>
    private Uri? _uriSource;

    /// <summary>Stores initialization state or image data.</summary>
    private Stream? _streamSource;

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

    /// <summary>Gets or sets the local source URI during initialization.</summary>
    public Uri? UriSource
    {
        get => _uriSource; set
        {
            VerifyInitializing();
            _uriSource = value;
        }
    }

    /// <summary>Gets or sets the caller-owned source stream during initialization.</summary>
    public Stream? StreamSource
    {
        get => _streamSource; set
        {
            VerifyInitializing();
            _streamSource = value;
        }
    }

    /// <summary>Gets or sets the cache option. All modes eagerly snapshot the input.</summary>
    public BitmapCacheOption CacheOption
    {
        get;
        set
        {
            VerifyInitializing();
            field = value;
        }
    }

    /// <inheritdoc/>
    public void BeginInit()
    {
        if (_initializing || _initialized)
        {
            throw new InvalidOperationException("A bitmap can only be initialized once.");
        }

        _initializing = true;
    }

    /// <inheritdoc/>
    public void EndInit()
    {
        VerifyInitializing();
        if ((_streamSource is null) == (_uriSource is null))
        {
            throw new InvalidOperationException("Specify exactly one bitmap source.");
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
            var uri = _uriSource!;
            if (uri.IsAbsoluteUri && !uri.IsFile)
            {
                throw new NotSupportedException("Only local file and relative bitmap URIs are supported.");
            }

            bytes = File.ReadAllBytes(uri.IsAbsoluteUri ? uri.LocalPath : uri.OriginalString);
        }

        InitializeFrom(Decode(bytes));
        _streamSource = null;
        _initializing = false;
        _initialized = true;
    }

    /// <summary>Checks that initialization is active.</summary>
    private void VerifyInitializing()
    {
        if (_initializing && !_initialized)
        {
            return;
        }

        throw new InvalidOperationException("Bitmap properties can only be set between BeginInit and EndInit.");
    }
}
