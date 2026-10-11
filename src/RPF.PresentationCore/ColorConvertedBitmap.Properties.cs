// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Defines the color-converted bitmap dependency properties.</summary>
public sealed partial class ColorConvertedBitmap
{
    /// <summary>Identifies the source bitmap dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(BitmapSource),
        typeof(ColorConvertedBitmap),
        new UIPropertyMetadata(null, SourceChanged, CoerceSource));

    /// <summary>Identifies the source color context dependency property.</summary>
    public static readonly DependencyProperty SourceColorContextProperty = DependencyProperty.Register(
        nameof(SourceColorContext),
        typeof(ColorContext),
        typeof(ColorConvertedBitmap),
        new UIPropertyMetadata(null, SourceContextChanged, CoerceSourceContext));

    /// <summary>Identifies the destination color context dependency property.</summary>
    public static readonly DependencyProperty DestinationColorContextProperty = DependencyProperty.Register(
        nameof(DestinationColorContext),
        typeof(ColorContext),
        typeof(ColorConvertedBitmap),
        new UIPropertyMetadata(null, DestinationContextChanged, CoerceDestinationContext));

    /// <summary>Identifies the destination format dependency property.</summary>
    public static readonly DependencyProperty DestinationFormatProperty = DependencyProperty.Register(
        nameof(DestinationFormat),
        typeof(PixelFormat),
        typeof(ColorConvertedBitmap),
        new UIPropertyMetadata(PixelFormats.Pbgra32, DestinationFormatChanged, CoerceDestinationFormat));

    /// <summary>Stores an effective source change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void SourceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var bitmap = (ColorConvertedBitmap)owner;
        var source = (BitmapSource)args.NewValue;
        if (ReferenceEquals(bitmap._source, source))
        {
            return;
        }

        bitmap._source = source;
        bitmap._downloadLink ??= new(bitmap, static target => ((ColorConvertedBitmap)target).OnSourceDownloadCompleted());
        bitmap._downloadLink.SetSource(source);
    }

    /// <summary>Stores an effective source context change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void SourceContextChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((ColorConvertedBitmap)owner)._sourceContext = (ColorContext)args.NewValue;

    /// <summary>Stores an effective destination context change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void DestinationContextChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((ColorConvertedBitmap)owner)._destinationContext = (ColorContext)args.NewValue;

    /// <summary>Stores an effective destination format change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void DestinationFormatChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((ColorConvertedBitmap)owner)._destinationFormat = (PixelFormat)args.NewValue;

    /// <summary>Coerces the source outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSource(DependencyObject owner, object value)
    {
        var bitmap = (ColorConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._source;
    }

    /// <summary>Coerces the source context outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSourceContext(DependencyObject owner, object value)
    {
        var bitmap = (ColorConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._sourceContext;
    }

    /// <summary>Coerces the destination context outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceDestinationContext(DependencyObject owner, object value)
    {
        var bitmap = (ColorConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._destinationContext;
    }

    /// <summary>Coerces the destination format outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceDestinationFormat(DependencyObject owner, object value)
    {
        var bitmap = (ColorConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._destinationFormat;
    }
}

#nullable restore annotations
