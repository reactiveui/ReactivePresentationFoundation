// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides the default hierarchical header presentation.</summary>
public partial class TreeViewItem
{
    /// <summary>The reserved expansion glyph and child indentation width.</summary>
    private const double IndentWidth = 19;

    /// <summary>The minimum usable header height.</summary>
    private const double MinimumHeaderHeight = 20;

    /// <summary>The default selection fill.</summary>
    private static readonly Brush SelectionBackground = RPF.Presentation.FrozenBrushes.Create(Color.FromRgb(207, 226, 250));

    /// <summary>The independent nonfocusable expansion target.</summary>
    private readonly TreeViewExpander _expander = new();

    /// <inheritdoc/>
    internal override void OnItemsHostReplaced(Panel previous, Panel current) =>
        current.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureControlContent(availableSize);
        }

        var width = Math.Max(0, availableSize.Width - IndentWidth);
        HeaderPresentation.Measure(new(width, availableSize.Height));
        var headerHeight = Math.Max(MinimumHeaderHeight, HeaderPresentation.DesiredSize.Height);
        _expander.Visibility = HasItems ? Visibility.Visible : Visibility.Hidden;
        _expander.Measure(new(IndentWidth, headerHeight));
        var items = MeasureItemPresentation(new(width, Math.Max(0, availableSize.Height - headerHeight)));
        return new(IndentWidth + Math.Max(HeaderPresentation.DesiredSize.Width, items.Width), headerHeight + items.Height);
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            _expander.Visibility = Visibility.Collapsed;
            return base.ArrangeControlContent(finalSize);
        }

        var headerHeight = Math.Min(finalSize.Height, Math.Max(MinimumHeaderHeight, HeaderPresentation.DesiredSize.Height));
        var width = Math.Max(0, finalSize.Width - IndentWidth);
        HeaderPresentation.Arrange(new(IndentWidth, 0, width, headerHeight));
        _expander.Arrange(new(0, 0, Math.Min(IndentWidth, finalSize.Width), headerHeight));
        ItemsHostPanel.Arrange(new(IndentWidth, headerHeight, width, Math.Max(0, finalSize.Height - headerHeight)));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        var headerHeight = HeaderPresentation.RenderSize.Height;
        drawingContext.DrawRectangle(IsSelected ? SelectionBackground : Background, null, new(IndentWidth, 0, Math.Max(0, RenderSize.Width - IndentWidth), headerHeight));
    }

    /// <summary>Invalidates default chrome and its separate pointer target.</summary>
    /// <param name="property">The property whose value changed.</param>
    private void RefreshDefaultPresentation(DependencyProperty property)
    {
        if (property != IsSelectedProperty && property != IsExpandedProperty && property != HasItemsProperty && property != TemplateProperty && property != ForegroundProperty)
        {
            return;
        }

        InvalidateVisual();
        if (_expander is not null)
        {
            var visibility = HasItems ? Visibility.Visible : Visibility.Hidden;
            _expander.Visibility = Template is not null ? Visibility.Collapsed : visibility;
            _expander.InvalidateVisual();
        }

        InvalidateMeasure();
    }
}
