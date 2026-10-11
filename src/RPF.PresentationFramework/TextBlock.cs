// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides text block behavior.</summary>
public class TextBlock : FrameworkElement
{
    /// <summary>Stores the text property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(TextBlock), new(string.Empty));

    /// <summary>Gets or sets the text.</summary>
    public string Text
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set
        {
            SetValue(TextProperty, value);
            InvalidateVisual();
        }
    }

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize { get; set; } = 12;

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get; set; } = Brushes.Black;

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize) => TextServices.Measure(Text, FontSize);

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawText(Text, Foreground, FontSize, new(0, 0));
}
