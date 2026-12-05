// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Net.Cache;

#nullable disable annotations

namespace System.Windows.Media.Imaging;

/// <summary>Dependency properties and decode options of <see cref="BitmapImage"/>.</summary>
public sealed partial class BitmapImage : IUriContext
{
    /// <summary>Identifies the <see cref="CacheOption"/> dependency property.</summary>
    public static readonly DependencyProperty CacheOptionProperty = DependencyProperty.Register(
        nameof(CacheOption),
        typeof(BitmapCacheOption),
        typeof(BitmapImage),
        new UIPropertyMetadata(BitmapCacheOption.Default, static (o, e) => ((BitmapImage)o)._cacheOption = (BitmapCacheOption)e.NewValue));

    /// <summary>Identifies the <see cref="UriSource"/> dependency property.</summary>
    public static readonly DependencyProperty UriSourceProperty = DependencyProperty.Register(
        nameof(UriSource),
        typeof(Uri),
        typeof(BitmapImage),
        new UIPropertyMetadata(null, static (o, e) => ((BitmapImage)o)._uriSource = (Uri)e.NewValue));

    /// <summary>Identifies the <see cref="StreamSource"/> dependency property.</summary>
    public static readonly DependencyProperty StreamSourceProperty = DependencyProperty.Register(
        nameof(StreamSource),
        typeof(Stream),
        typeof(BitmapImage),
        new UIPropertyMetadata(null, static (o, e) => ((BitmapImage)o)._streamSource = (Stream)e.NewValue));

    /// <summary>Identifies the <see cref="DecodePixelWidth"/> dependency property.</summary>
    public static readonly DependencyProperty DecodePixelWidthProperty = DependencyProperty.Register(
        nameof(DecodePixelWidth),
        typeof(int),
        typeof(BitmapImage),
        new UIPropertyMetadata(0),
        static value => (int)value >= 0);

    /// <summary>Identifies the <see cref="DecodePixelHeight"/> dependency property.</summary>
    public static readonly DependencyProperty DecodePixelHeightProperty = DependencyProperty.Register(
        nameof(DecodePixelHeight),
        typeof(int),
        typeof(BitmapImage),
        new UIPropertyMetadata(0),
        static value => (int)value >= 0);

    /// <summary>Identifies the <see cref="Rotation"/> dependency property.</summary>
    public static readonly DependencyProperty RotationProperty = DependencyProperty.Register(
        nameof(Rotation),
        typeof(Rotation),
        typeof(BitmapImage),
        new UIPropertyMetadata(Rotation.Rotate0),
        static value => (Rotation)value is >= Rotation.Rotate0 and <= Rotation.Rotate270);

    /// <summary>Identifies the <see cref="SourceRect"/> dependency property.</summary>
    public static readonly DependencyProperty SourceRectProperty = DependencyProperty.Register(
        nameof(SourceRect),
        typeof(Int32Rect),
        typeof(BitmapImage),
        new UIPropertyMetadata(Int32Rect.Empty));

    /// <summary>Identifies the <see cref="UriCachePolicy"/> dependency property.</summary>
    public static readonly DependencyProperty UriCachePolicyProperty = DependencyProperty.Register(
        nameof(UriCachePolicy),
        typeof(RequestCachePolicy),
        typeof(BitmapImage),
        new UIPropertyMetadata(null));

    /// <summary>Stores the base URI used to resolve a relative source.</summary>
    private Uri _baseUri;

    /// <summary>Initializes a new instance of the <see cref="BitmapImage"/> class with a cache policy for the URI request.</summary>
    /// <param name="uriSource">The source URI.</param>
    /// <param name="uriCachePolicy">The cache policy for URI requests.</param>
    public BitmapImage(Uri uriSource, RequestCachePolicy uriCachePolicy)
    {
        ArgumentNullException.ThrowIfNull(uriSource);
        BeginInit();
        UriSource = uriSource;
        UriCachePolicy = uriCachePolicy;
        EndInit();
    }

    /// <summary>Gets or sets the base URI against which a relative <see cref="UriSource"/> is resolved.</summary>
    public Uri BaseUri
    {
        get
        {
            ReadPreamble();
            return _baseUri;
        }

        set
        {
            VerifyInitializing();
            _baseUri = value;
        }
    }

    /// <summary>Gets or sets the pixel width to decode to; zero keeps the natural size.</summary>
    public int DecodePixelWidth
    {
        get => (int)GetValue(DecodePixelWidthProperty);
        set
        {
            VerifyInitializing();
            SetValue(DecodePixelWidthProperty, value);
        }
    }

    /// <summary>Gets or sets the pixel height to decode to; zero keeps the natural size.</summary>
    public int DecodePixelHeight
    {
        get => (int)GetValue(DecodePixelHeightProperty);
        set
        {
            VerifyInitializing();
            SetValue(DecodePixelHeightProperty, value);
        }
    }

    /// <summary>Gets or sets the rotation applied when decoding.</summary>
    public Rotation Rotation
    {
        get => (Rotation)GetValue(RotationProperty);
        set
        {
            VerifyInitializing();
            SetValue(RotationProperty, value);
        }
    }

    /// <summary>Gets or sets the rectangle of the source to decode.</summary>
    public Int32Rect SourceRect
    {
        get => (Int32Rect)GetValue(SourceRectProperty);
        set
        {
            VerifyInitializing();
            SetValue(SourceRectProperty, value);
        }
    }

    /// <summary>Gets or sets the cache policy for URI requests.</summary>
    [TypeConverter(typeof(RequestCachePolicyConverter))]
    public RequestCachePolicy UriCachePolicy
    {
        get => (RequestCachePolicy)GetValue(UriCachePolicyProperty);
        set
        {
            VerifyInitializing();
            SetValue(UriCachePolicyProperty, value);
        }
    }

    /// <inheritdoc/>
    Uri IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    /// <summary>Resolves a relative source against <see cref="BaseUri"/>.</summary>
    /// <param name="uri">The source URI.</param>
    /// <returns>The resolved URI.</returns>
    private Uri ResolveAgainstBase(Uri uri) =>
        !uri.IsAbsoluteUri && _baseUri is { IsAbsoluteUri: true } ? new Uri(_baseUri, uri) : uri;

    /// <summary>Crops, scales and rotates a decoded bitmap as the decode options say, and gives the result the pixel format of the options.</summary>
    /// <param name="decoded">The decoded bitmap.</param>
    /// <param name="preserveBmpNative">Whether the native pixels of a BMP file replace the display pixels.</param>
    /// <returns>The bitmap to adopt.</returns>
    private BitmapSource ApplyDecodeOptions(BitmapSource decoded, out bool preserveBmpNative)
    {
        var transformed = BitmapDecodeTransform.Apply(decoded, SourceRect, Rotation, DecodePixelWidth, DecodePixelHeight);
        bool unchanged = ReferenceEquals(transformed, decoded);
        preserveBmpNative = unchanged && (_createOptions & BitmapCreateOptions.PreservePixelFormat) != 0;
        return unchanged ? transformed : ToTargetFormat(transformed);
    }

    /// <summary>Applies the decode options to a decoded bitmap and adopts the result.</summary>
    /// <param name="decoded">The decoded bitmap.</param>
    /// <param name="deferred">Whether the result replaces a deferred snapshot, which is allowed after initialization.</param>
    private void InstallDecoded(BitmapSource decoded, bool deferred)
    {
        var formatted = ApplyDecodeOptions(decoded, out bool preserveBmpNative);
        if (deferred)
        {
            SetDeferredSnapshot(formatted);
        }
        else
        {
            InitializeFrom(formatted);
        }

        if (!preserveBmpNative)
        {
            return;
        }

        if (deferred)
        {
            PreserveDeferredBmpNativeFormat();
        }
        else
        {
            PreserveBmpNativeFormat();
        }
    }
}
