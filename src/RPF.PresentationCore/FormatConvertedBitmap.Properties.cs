// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Defines format-converted bitmap dependency properties.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <summary>Identifies the source bitmap dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(BitmapSource),
        typeof(FormatConvertedBitmap),
        new UIPropertyMetadata(null, SourceChanged, CoerceSource));

    /// <summary>Identifies the destination format dependency property.</summary>
    public static readonly DependencyProperty DestinationFormatProperty = DependencyProperty.Register(
        nameof(DestinationFormat),
        typeof(PixelFormat),
        typeof(FormatConvertedBitmap),
        new UIPropertyMetadata(PixelFormats.Pbgra32, DestinationFormatChanged, CoerceDestinationFormat));

    /// <summary>Identifies the destination palette dependency property.</summary>
    public static readonly DependencyProperty DestinationPaletteProperty = DependencyProperty.Register(
        nameof(DestinationPalette),
        typeof(BitmapPalette),
        typeof(FormatConvertedBitmap),
        new UIPropertyMetadata(null, DestinationPaletteChanged, CoerceDestinationPalette));

    /// <summary>Identifies the alpha threshold dependency property.</summary>
    public static readonly DependencyProperty AlphaThresholdProperty = DependencyProperty.Register(
        nameof(AlphaThreshold),
        typeof(double),
        typeof(FormatConvertedBitmap),
        new UIPropertyMetadata(0D, AlphaThresholdChanged, CoerceAlphaThreshold));

    /// <summary>Stores an effective source change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void SourceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var bitmap = (FormatConvertedBitmap)owner;
        var source = (BitmapSource)args.NewValue;
        if (ReferenceEquals(bitmap._source, source))
        {
            return;
        }

        bitmap._source = source;
        bitmap._downloadLink ??= new(bitmap, static target => ((FormatConvertedBitmap)target).OnSourceDownloadCompleted());
        bitmap._downloadLink.SetSource(source);
    }

    /// <summary>Stores an effective destination format change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void DestinationFormatChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((FormatConvertedBitmap)owner)._destinationFormat = (PixelFormat)args.NewValue;

    /// <summary>Stores an effective destination palette change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void DestinationPaletteChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((FormatConvertedBitmap)owner)._destinationPalette = (BitmapPalette)args.NewValue;

    /// <summary>Stores an effective alpha threshold change.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="args">The effective value change.</param>
    private static void AlphaThresholdChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((FormatConvertedBitmap)owner)._alphaThreshold = (double)args.NewValue;

    /// <summary>Coerces the source outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceSource(DependencyObject owner, object value)
    {
        var bitmap = (FormatConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._source;
    }

    /// <summary>Coerces default destination formats and changes outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceDestinationFormat(DependencyObject owner, object value)
    {
        var bitmap = (FormatConvertedBitmap)owner;
        if (bitmap._clearing)
        {
            return value;
        }

        if (!bitmap._initializing)
        {
            return bitmap._destinationFormat;
        }

        var format = (PixelFormat)value;
        if (format != PixelFormats.Default && format != default(PixelFormat))
        {
            return value;
        }

        return bitmap._source is null ? bitmap._destinationFormat : bitmap._source.Format;
    }

    /// <summary>Coerces the destination palette outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceDestinationPalette(DependencyObject owner, object value)
    {
        var bitmap = (FormatConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._destinationPalette;
    }

    /// <summary>Coerces the alpha threshold outside initialization.</summary>
    /// <param name="owner">The bitmap.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceAlphaThreshold(DependencyObject owner, object value)
    {
        var bitmap = (FormatConvertedBitmap)owner;
        return bitmap._initializing || bitmap._clearing ? value : bitmap._alphaThreshold;
    }
}

#nullable restore annotations
