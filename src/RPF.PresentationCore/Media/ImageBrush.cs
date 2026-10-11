// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Paints an area with image content.</summary>
public sealed class ImageBrush : TileBrush
{
    /// <summary>Identifies the ImageSource dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(ImageBrush), new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="ImageBrush"/> class.</summary>
    public ImageBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ImageBrush"/> class with content.</summary>
    /// <param name="image">The optional content.</param>
    public ImageBrush(ImageSource? image) => ImageSource = image;

    /// <summary>Gets or sets the brush content.</summary>
    public ImageSource? ImageSource
    {
        get => (ImageSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent brush.</returns>
    public new ImageBrush Clone() => (ImageBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent brush.</returns>
    public new ImageBrush CloneCurrentValue() => (ImageBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ImageBrush();

    /// <inheritdoc/>
    protected override void GetContentBounds(out Rect contentBounds)
    {
        ReadPreamble();
        contentBounds = ImageSource is DrawingImage drawingImage
            ? drawingImage.Drawing?.Bounds ?? Rect.Empty
            : Rect.Empty;
    }
}
