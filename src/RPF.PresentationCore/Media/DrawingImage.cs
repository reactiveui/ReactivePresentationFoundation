// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes an image whose content is a retained drawing.</summary>
public sealed class DrawingImage : ImageSource
{
    /// <summary>Identifies the Drawing dependency property.</summary>
    public static readonly DependencyProperty DrawingProperty = DependencyProperty.Register(nameof(Drawing), typeof(Drawing), typeof(DrawingImage), new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="DrawingImage"/> class.</summary>
    public DrawingImage()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrawingImage"/> class with drawing content.</summary>
    /// <param name="drawing">The optional content.</param>
    public DrawingImage(Drawing? drawing) => Drawing = drawing;

    /// <summary>Gets or sets the drawing content.</summary>
    public Drawing? Drawing
    {
        get => (Drawing?)GetValue(DrawingProperty);
        set => SetValue(DrawingProperty, value);
    }

    /// <inheritdoc/>
    public override double Width => GetDrawingSize().Width;

    /// <inheritdoc/>
    public override double Height => GetDrawingSize().Height;

    /// <inheritdoc/>
    public override ImageMetadata? Metadata
    {
        get
        {
            ReadPreamble();
            return null;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new DrawingImage Clone() => (DrawingImage)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new DrawingImage CloneCurrentValue() => (DrawingImage)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DrawingImage();

    /// <summary>Reads the live content size, treating empty bounds as zero dimensions.</summary>
    /// <returns>The drawing size.</returns>
    private Size GetDrawingSize()
    {
        ReadPreamble();
        var bounds = Drawing?.Bounds ?? Rect.Empty;
        return bounds.IsEmpty ? default : bounds.Size;
    }
}
