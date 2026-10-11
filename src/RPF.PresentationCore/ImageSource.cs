// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Media;

/// <summary>Describes an image in device independent units.</summary>
[System.ComponentModel.TypeConverter(typeof(ImageSourceConverter))]
[System.Windows.Markup.ValueSerializer(typeof(ImageSourceValueSerializer))]
public abstract class ImageSource : Animatable, IFormattable
{
    /// <summary>The device independent resolution.</summary>
    private const float DefaultDpi = 96;

    /// <summary>The reciprocal of the largest exactly represented single precision integer.</summary>
    private const float InverseFloatPrecision = 1.0F / 0x00FFFFFF;

    /// <summary>Initializes a new instance of the <see cref="ImageSource"/> class.</summary>
    internal ImageSource()
    {
    }

    /// <summary>Gets the width in device independent units.</summary>
    public abstract double Width { get; }

    /// <summary>Gets the height in device independent units.</summary>
    public abstract double Height { get; }

    /// <summary>Gets the image metadata, when present.</summary>
    public abstract ImageMetadata? Metadata { get; }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new ImageSource Clone() => (ImageSource)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new ImageSource CloneCurrentValue() => (ImageSource)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString()
    {
        ReadPreamble();
        return FormatImage();
    }

    /// <summary>Formats the image using its object representation.</summary>
    /// <param name="provider">The optional format provider.</param>
    /// <returns>The object representation.</returns>
    public string ToString(IFormatProvider? provider)
    {
        ReadPreamble();
        return FormatImage();
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF declares the explicit interface parameter as provider.")]
    string IFormattable.ToString(string? format, IFormatProvider? provider)
    {
        ReadPreamble();
        return FormatImage();
    }

    /// <summary>Reports whether a URI can represent this image.</summary>
    /// <returns>Whether URI serialization is available.</returns>
    internal virtual bool CanSerializeImage() => false;

    /// <summary>Formats the image reference or resource identity.</summary>
    /// <returns>The image representation.</returns>
    internal virtual string FormatImage() => base.ToString()!;

    /// <summary>Converts pixels to device independent units using WPF's single precision calculation.</summary>
    /// <param name="dpi">The resolution in dots per inch.</param>
    /// <param name="pixels">The pixel count.</param>
    /// <returns>The size in device independent units.</returns>
    protected static double PixelsToDIPs(double dpi, int pixels)
    {
        var resolution = (float)dpi;
        return resolution < 0 || Math.Abs(resolution) <= DefaultDpi * InverseFloatPrecision
            ? pixels
            : pixels * (DefaultDpi / resolution);
    }
}
