// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides an independent pointer target for default tree expansion.</summary>
internal sealed class TreeViewExpander : Primitives.ButtonBase
{
    /// <summary>The glyph's left coordinate.</summary>
    private const double GlyphLeft = 6;

    /// <summary>The glyph's right coordinate.</summary>
    private const double GlyphRight = 12;

    /// <summary>The glyph's center coordinate.</summary>
    private const double GlyphCenter = 9;

    /// <summary>The glyph's half height.</summary>
    private const double GlyphRadius = 3;

    /// <summary>The midpoint divisor.</summary>
    private const double MidpointDivisor = 2;

    /// <summary>Initializes static members of the <see cref="TreeViewExpander"/> class: the type is the default style key, as in WPF.</summary>
    static TreeViewExpander() => DefaultStyleKeyProperty.OverrideMetadata(typeof(TreeViewExpander), new FrameworkPropertyMetadata(typeof(TreeViewExpander)));

    /// <summary>Initializes a new instance of the <see cref="TreeViewExpander"/> class.</summary>
    public TreeViewExpander() => Focusable = false;

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();
        if (VisualParent is not TreeViewItem owner)
        {
            return;
        }

        owner.SetCurrentValue(TreeViewItem.IsExpandedProperty, !owner.IsExpanded);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (VisualParent is not TreeViewItem owner || owner.Template is not null || !owner.HasItems)
        {
            return;
        }

        var middle = RenderSize.Height / MidpointDivisor;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new(GlyphLeft, middle - GlyphRadius), true, true);
            context.LineTo(owner.IsExpanded ? new(GlyphRight, middle - GlyphRadius) : new(GlyphRight, middle), true, false);
            context.LineTo(owner.IsExpanded ? new(GlyphCenter, middle + GlyphRadius) : new(GlyphLeft, middle + GlyphRadius), true, false);
        }

        geometry.Freeze();
        drawingContext.DrawGeometry(owner.Foreground, null, geometry);
    }
}
