// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds a block that floats beside the flow of text, aligned to one side of the column.</summary>
public class Floater : AnchoredBlock
{
    /// <summary>Identifies the HorizontalAlignment dependency property.</summary>
    public static readonly DependencyProperty HorizontalAlignmentProperty = DependencyProperty.Register(
        nameof(HorizontalAlignment),
        typeof(HorizontalAlignment),
        typeof(Floater),
        new(HorizontalAlignment.Left));

    /// <summary>Identifies the Width dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(double),
        typeof(Floater),
        new(double.NaN));

    /// <summary>Initializes static members of the <see cref="Floater"/> class: its default style key.</summary>
    static Floater() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Floater), new FrameworkPropertyMetadata(typeof(Floater)));

    /// <summary>Initializes a new instance of the <see cref="Floater"/> class with no block.</summary>
    public Floater()
        : base(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Floater"/> class that holds a block.</summary>
    /// <param name="childBlock">The block to float.</param>
    public Floater(Block childBlock)
        : base(childBlock, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Floater"/> class that holds a block at a position.</summary>
    /// <param name="childBlock">The block to float.</param>
    /// <param name="insertionPosition">The position in the flow where the block is anchored.</param>
    public Floater(Block childBlock, TextPointer insertionPosition)
        : base(childBlock, insertionPosition)
    {
    }

    /// <summary>Gets or sets the side of the column that the floater is aligned to.</summary>
    public HorizontalAlignment HorizontalAlignment
    {
        get => (HorizontalAlignment)GetValue(HorizontalAlignmentProperty);
        set => SetValue(HorizontalAlignmentProperty, value);
    }

    /// <summary>Gets or sets the width of the floater.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double Width
    {
        get => (double)GetValue(WidthProperty);
        set => SetValue(WidthProperty, value);
    }
}

#nullable restore annotations
