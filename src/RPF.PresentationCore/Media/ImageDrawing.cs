// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Draws an image into a destination rectangle.</summary>
public sealed class ImageDrawing : Drawing
{
    /// <summary>Identifies the ImageSource dependency property.</summary>
    public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(ImageDrawing), new((object?)null));

    /// <summary>Identifies the Rect dependency property.</summary>
    public static readonly DependencyProperty RectProperty = DependencyProperty.Register(nameof(Rect), typeof(Rect), typeof(ImageDrawing), new(Rect.Empty));

    /// <summary>Initializes a new instance of the <see cref="ImageDrawing"/> class.</summary>
    public ImageDrawing()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ImageDrawing"/> class with an image and destination.</summary>
    /// <param name="imageSource">The optional image.</param>
    /// <param name="rect">The destination rectangle.</param>
    public ImageDrawing(ImageSource? imageSource, Rect rect)
    {
        ImageSource = imageSource;
        Rect = rect;
    }

    /// <summary>Gets or sets the image content.</summary>
    public ImageSource? ImageSource
    {
        get => (ImageSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    /// <summary>Gets or sets the destination rectangle.</summary>
    public Rect Rect
    {
        get => (Rect)GetValue(RectProperty)!;
        set => SetValue(RectProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new ImageDrawing Clone() => (ImageDrawing)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new ImageDrawing CloneCurrentValue() => (ImageDrawing)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect GetBoundsCore()
    {
        if (ImageSource is null)
        {
            return Rect.Empty;
        }

        var rectangle = Rect;
        return double.IsNaN(rectangle.X) || double.IsNaN(rectangle.Y) || double.IsNaN(rectangle.Width) || double.IsNaN(rectangle.Height)
            ? new(double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity)
            : rectangle;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new ImageDrawing();
}
