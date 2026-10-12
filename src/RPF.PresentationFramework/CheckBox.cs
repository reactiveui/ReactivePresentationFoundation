// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a checked indicator beside toggleable content.</summary>
public class CheckBox : Primitives.ToggleButton
{
    /// <summary>Reserves horizontal space for the indicator.</summary>
    private const double IndicatorSpace = 20;

    /// <summary>Initializes the default check box text and indicator brushes.</summary>
    static CheckBox()
    {
        DefaultControlStyle.Register(typeof(CheckBox), Brushes.Black, Brushes.White);
    }

    /// <summary>Measures content and the indicator.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureCore(availableSize);
        }

        var contentSize = base.MeasureCore(new(Math.Max(0, availableSize.Width - IndicatorSpace), availableSize.Height));
        return new(contentSize.Width + IndicatorSpace, Math.Max(IndicatorSpace, contentSize.Height));
    }

    /// <summary>Arranges content beside the indicator.</summary>
    /// <param name="finalSize">The final size.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        if (Template is not null)
        {
            base.ArrangeCore(finalSize);
            return;
        }

        base.ArrangeCore(new(Math.Max(0, finalSize.Width - IndicatorSpace), finalSize.Height));
        foreach (var visual in VisualChildren)
        {
            if (visual is UIElement child)
            {
                child.Arrange(new(IndicatorSpace, 0, Math.Max(0, finalSize.Width - IndicatorSpace), finalSize.Height));
            }
        }
    }

    /// <summary>Draws the checked-state indicator.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        const double indeterminateHeight = 2;
        const double indicatorSize = 14;
        const double indicatorInset = 3;
        const double markInset = 6;
        const double markSize = 8;
        var indicatorBrush = ToggleIndicatorPalette.Select(Foreground, Background);
        drawingContext.DrawRectangle(Background, new(indicatorBrush, 1), new(indicatorInset, indicatorInset, indicatorSize, indicatorSize));
        if (IsChecked == false)
        {
            return;
        }

        drawingContext.DrawRectangle(indicatorBrush, null, new(markInset, markInset, markSize, IsChecked == true ? markSize : indeterminateHeight));
    }
}
