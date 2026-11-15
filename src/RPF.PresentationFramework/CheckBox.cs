// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a checked indicator beside toggleable content.</summary>
public class CheckBox : Primitives.ToggleButton
{
    /// <summary>Reserves horizontal space for the indicator.</summary>
    private const double IndicatorSpace = 20;

    /// <summary>The Windows default selection accent used by the portable theme.</summary>
    private static readonly Brush SelectionAccent = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#0078D4"));

    /// <summary>The checked-state outline sharing the selection accent.</summary>
    private static readonly Pen SelectionOutline = RPF.Presentation.FrozenPens.Create(SelectionAccent, 1);

    /// <summary>Initializes the default check box text and indicator brushes.</summary>
    static CheckBox()
    {
        DefaultControlStyle.Register(typeof(CheckBox), Brushes.Black, Brushes.White);
    }

    /// <summary>Creates the automation peer for this check box.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.CheckBoxAutomationPeer(this);

    /// <summary>Measures content and the indicator.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The required size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Template is not null)
        {
            return base.MeasureOverride(constraint);
        }

        var contentSize = base.MeasureOverride(new(Math.Max(0, constraint.Width - IndicatorSpace), constraint.Height));
        return new(contentSize.Width + IndicatorSpace, Math.Max(IndicatorSpace, contentSize.Height));
    }

    /// <summary>Arranges content beside the indicator.</summary>
    /// <param name="arrangeBounds">The final size.</param>
    /// <returns>The size the element was given.</returns>
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        if (Template is not null)
        {
            return base.ArrangeOverride(arrangeBounds);
        }

        foreach (var visual in VisualChildren)
        {
            if (visual is UIElement child)
            {
                ArrangeDefaultContent(child, new(IndicatorSpace, 0, Math.Max(0, arrangeBounds.Width - IndicatorSpace), arrangeBounds.Height));
            }
        }

        return arrangeBounds;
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

        const double indicatorSize = 14;
        const double indicatorInset = 3;
        var indicatorBrush = ToggleIndicatorPalette.Select(Foreground, Background);
        if (IsChecked == false)
        {
            drawingContext.DrawRectangle(Background, new(indicatorBrush, 1), new(indicatorInset, indicatorInset, indicatorSize, indicatorSize));
            return;
        }

        drawingContext.DrawRectangle(SelectionAccent, SelectionOutline, new(indicatorInset, indicatorInset, indicatorSize, indicatorSize));
        if (IsChecked is null)
        {
            const double indeterminateInset = 6;
            const double indeterminateTop = 9;
            const double indeterminateWidth = 8;
            const double indeterminateHeight = 2;
            drawingContext.DrawRectangle(Brushes.White, null, new(indeterminateInset, indeterminateTop, indeterminateWidth, indeterminateHeight));
            return;
        }

        DrawCheckMark(drawingContext);
    }

    /// <summary>Composes a crisp white check without requiring platform font glyphs.</summary>
    /// <param name="drawingContext">The drawing command collector.</param>
    private static void DrawCheckMark(DrawingContext drawingContext)
    {
        const int segmentCount = 7;
        const int lowerArmEnd = 2;
        const double startX = 6;
        const double startY = 8;
        const double upperArmCoordinateSum = 12;
        const double segmentSize = 2;
        for (var offset = 0; offset < segmentCount; offset++)
        {
            var y = offset <= lowerArmEnd ? startY + offset : upperArmCoordinateSum - offset;
            drawingContext.DrawRectangle(Brushes.White, null, new(startX + offset, y, segmentSize, segmentSize));
        }
    }
}
