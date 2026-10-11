// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds a block that is placed at a fixed position relative to the page, the column or the content.</summary>
public class Figure : AnchoredBlock
{
    /// <summary>Identifies the CanDelayPlacement dependency property.</summary>
    public static readonly DependencyProperty CanDelayPlacementProperty = DependencyProperty.Register(
        nameof(CanDelayPlacement),
        typeof(bool),
        typeof(Figure),
        new(true));

    /// <summary>Identifies the Height dependency property.</summary>
    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(
        nameof(Height),
        typeof(FigureLength),
        typeof(Figure),
        new(new FigureLength(0D, FigureUnitType.Auto)));

    /// <summary>Identifies the HorizontalAnchor dependency property.</summary>
    public static readonly DependencyProperty HorizontalAnchorProperty = DependencyProperty.Register(
        nameof(HorizontalAnchor),
        typeof(FigureHorizontalAnchor),
        typeof(Figure),
        new(FigureHorizontalAnchor.ContentLeft));

    /// <summary>Identifies the HorizontalOffset dependency property.</summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.Register(
        nameof(HorizontalOffset),
        typeof(double),
        typeof(Figure),
        new(0D));

    /// <summary>Identifies the VerticalAnchor dependency property.</summary>
    public static readonly DependencyProperty VerticalAnchorProperty = DependencyProperty.Register(
        nameof(VerticalAnchor),
        typeof(FigureVerticalAnchor),
        typeof(Figure),
        new(FigureVerticalAnchor.ContentTop));

    /// <summary>Identifies the VerticalOffset dependency property.</summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.Register(
        nameof(VerticalOffset),
        typeof(double),
        typeof(Figure),
        new(0D));

    /// <summary>Identifies the Width dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(FigureLength),
        typeof(Figure),
        new(new FigureLength(0D, FigureUnitType.Auto)));

    /// <summary>Identifies the WrapDirection dependency property.</summary>
    public static readonly DependencyProperty WrapDirectionProperty = DependencyProperty.Register(
        nameof(WrapDirection),
        typeof(WrapDirection),
        typeof(Figure),
        new(WrapDirection.Both));

    /// <summary>Initializes a new instance of the <see cref="Figure"/> class with no block.</summary>
    public Figure()
        : base(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Figure"/> class that holds a block.</summary>
    /// <param name="childBlock">The block of the figure.</param>
    public Figure(Block childBlock)
        : base(childBlock, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Figure"/> class that holds a block at a position.</summary>
    /// <param name="childBlock">The block of the figure.</param>
    /// <param name="insertionPosition">The position in the flow where the figure is anchored.</param>
    public Figure(Block childBlock, TextPointer insertionPosition)
        : base(childBlock, insertionPosition)
    {
    }

    /// <summary>Gets or sets whether the placement of the figure may be delayed.</summary>
    public bool CanDelayPlacement
    {
        get => (bool)GetValue(CanDelayPlacementProperty);
        set => SetValue(CanDelayPlacementProperty, value);
    }

    /// <summary>Gets or sets the height of the figure.</summary>
    public FigureLength Height
    {
        get => (FigureLength)GetValue(HeightProperty);
        set => SetValue(HeightProperty, value);
    }

    /// <summary>Gets or sets what the horizontal position of the figure is anchored to.</summary>
    public FigureHorizontalAnchor HorizontalAnchor
    {
        get => (FigureHorizontalAnchor)GetValue(HorizontalAnchorProperty);
        set => SetValue(HorizontalAnchorProperty, value);
    }

    /// <summary>Gets or sets the horizontal offset of the figure from its anchor.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double HorizontalOffset
    {
        get => (double)GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    /// <summary>Gets or sets what the vertical position of the figure is anchored to.</summary>
    public FigureVerticalAnchor VerticalAnchor
    {
        get => (FigureVerticalAnchor)GetValue(VerticalAnchorProperty);
        set => SetValue(VerticalAnchorProperty, value);
    }

    /// <summary>Gets or sets the vertical offset of the figure from its anchor.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double VerticalOffset
    {
        get => (double)GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    /// <summary>Gets or sets the width of the figure.</summary>
    public FigureLength Width
    {
        get => (FigureLength)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }

    /// <summary>Gets or sets which sides of the figure the text wraps around.</summary>
    public WrapDirection WrapDirection
    {
        get => (WrapDirection)GetValue(WrapDirectionProperty);
        set => SetValue(WrapDirectionProperty, value);
    }
}

#nullable restore annotations
