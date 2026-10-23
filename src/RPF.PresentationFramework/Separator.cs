// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a horizontal dividing line.</summary>
public class Separator : Control
{
    /// <summary>The thickness of the default dividing line.</summary>
    private const double LineThickness = 1;

    /// <summary>The divisor used to center the line in its arranged height.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Initializes separator defaults.</summary>
    static Separator()
    {
        FocusableProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(false));
        IsEnabledProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Creates the automation peer for this separator.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.SeparatorAutomationPeer(this);

    /// <summary>Measures template content or intrinsic thickness; stretch supplies horizontal length during arrange.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureCore(Size availableSize) => Template is not null ? base.MeasureCore(availableSize) : new(0, LineThickness);

    /// <summary>Draws the default horizontal line when no explicit template is supplied.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null || RenderSize.Width <= 0 || RenderSize.Height <= 0)
        {
            return;
        }

        var y = Math.Max(0, (RenderSize.Height - LineThickness) / CenterDivisor);
        drawingContext.DrawRectangle(Foreground, null, new(0, y, RenderSize.Width, LineThickness));
    }
}
