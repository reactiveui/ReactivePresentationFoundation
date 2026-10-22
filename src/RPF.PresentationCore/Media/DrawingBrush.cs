// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Paints an area with retained drawing content.</summary>
public sealed class DrawingBrush : TileBrush
{
    /// <summary>Identifies the Drawing dependency property.</summary>
    public static readonly DependencyProperty DrawingProperty = DependencyProperty.Register(nameof(Drawing), typeof(Drawing), typeof(DrawingBrush), new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="DrawingBrush"/> class.</summary>
    public DrawingBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DrawingBrush"/> class with content.</summary>
    /// <param name="drawing">The optional content.</param>
    public DrawingBrush(Drawing? drawing) => Drawing = drawing;

    /// <summary>Gets or sets the brush content.</summary>
    public Drawing? Drawing
    {
        get => (Drawing?)GetValue(DrawingProperty);
        set => SetValue(DrawingProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent brush.</returns>
    public new DrawingBrush Clone() => (DrawingBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent brush.</returns>
    public new DrawingBrush CloneCurrentValue() => (DrawingBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DrawingBrush();

    /// <inheritdoc/>
    protected override void GetContentBounds(out Rect contentBounds)
    {
        ReadPreamble();
        contentBounds = Drawing?.Bounds ?? Rect.Empty;
    }
}
