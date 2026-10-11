// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGridColumnFloatingHeader.cs.

using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>The control that follows the pointer and shows the column header that is dragged.</summary>
internal sealed class DataGridColumnFloatingHeader : Control
{
    /// <summary>Stores the name of the canvas of the template that shows the header.</summary>
    private const string VisualBrushCanvasTemplateName = "PART_VisualBrushCanvas";

    /// <summary>Stores the canvas of the template that shows the header.</summary>
    private Canvas? _visualBrushCanvas;

    /// <summary>Initializes static members of the <see cref="DataGridColumnFloatingHeader"/> class.</summary>
    static DataGridColumnFloatingHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnFloatingHeader), new FrameworkPropertyMetadata(DataGridColumnHeader.ColumnFloatingHeaderStyleKey));
        WidthProperty.OverrideMetadata(typeof(DataGridColumnFloatingHeader), new FrameworkPropertyMetadata(double.NaN, OnWidthChanged, CoerceWidth));
        HeightProperty.OverrideMetadata(typeof(DataGridColumnFloatingHeader), new FrameworkPropertyMetadata(double.NaN, OnHeightChanged, CoerceHeight));
    }

    /// <summary>Gets or sets the header that the floating header shows.</summary>
    internal DataGridColumnHeader? ReferenceHeader { get; set; }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _visualBrushCanvas = GetTemplateChild(VisualBrushCanvasTemplateName) as Canvas;
        UpdateVisualBrush();
    }

    /// <summary>Forgets the header and stops showing it.</summary>
    internal void ClearHeader()
    {
        ReferenceHeader = null;
        _visualBrushCanvas?.Background = null;
    }

    /// <summary>Shows the new width in the viewbox of the brush.</summary>
    /// <param name="d">The floating header.</param>
    /// <param name="e">The change.</param>
    private static void OnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (DataGridColumnFloatingHeader)d;
        var width = (double)e.NewValue!;
        if (header._visualBrushCanvas?.Background is not VisualBrush brush || double.IsNaN(width))
        {
            return;
        }

        var viewBox = brush.Viewbox;
        brush.Viewbox = new(viewBox.X, viewBox.Y, width - header.GetVisualCanvasMarginX(), viewBox.Height);
    }

    /// <summary>Gives the floating header the width of the reference header when it has none.</summary>
    /// <param name="d">The floating header.</param>
    /// <param name="baseValue">The width that was set.</param>
    /// <returns>The effective width.</returns>
    private static object CoerceWidth(DependencyObject d, object? baseValue)
    {
        var header = (DataGridColumnFloatingHeader)d;
        return baseValue is double width && double.IsNaN(width) && header.ReferenceHeader is { } reference
            ? reference.ActualWidth + header.GetVisualCanvasMarginX()
            : baseValue!;
    }

    /// <summary>Shows the new height in the viewbox of the brush.</summary>
    /// <param name="d">The floating header.</param>
    /// <param name="e">The change.</param>
    private static void OnHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (DataGridColumnFloatingHeader)d;
        var height = (double)e.NewValue!;
        if (header._visualBrushCanvas?.Background is not VisualBrush brush || double.IsNaN(height))
        {
            return;
        }

        var viewBox = brush.Viewbox;
        brush.Viewbox = new(viewBox.X, viewBox.Y, viewBox.Width, height - header.GetVisualCanvasMarginY());
    }

    /// <summary>Gives the floating header the height of the reference header when it has none.</summary>
    /// <param name="d">The floating header.</param>
    /// <param name="baseValue">The height that was set.</param>
    /// <returns>The effective height.</returns>
    private static object CoerceHeight(DependencyObject d, object? baseValue)
    {
        var header = (DataGridColumnFloatingHeader)d;
        return baseValue is double height && double.IsNaN(height) && header.ReferenceHeader is { } reference
            ? reference.ActualHeight + header.GetVisualCanvasMarginY()
            : baseValue!;
    }

    /// <summary>Paints the canvas of the template with the reference header.</summary>
    private void UpdateVisualBrush()
    {
        if (ReferenceHeader is not { } reference || _visualBrushCanvas is null)
        {
            return;
        }

        var width = double.IsNaN(Width) ? reference.ActualWidth : Width - GetVisualCanvasMarginX();
        var height = double.IsNaN(Height) ? reference.ActualHeight : Height - GetVisualCanvasMarginY();
        var offset = VisualTreeHelper.GetOffset(reference);
        _visualBrushCanvas.Background = new VisualBrush(reference)
        {
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new(offset.X, offset.Y, width, height),
        };
    }

    /// <summary>Gets the horizontal space that the margin of the canvas takes.</summary>
    /// <returns>The sum of the left and right margin.</returns>
    private double GetVisualCanvasMarginX() => _visualBrushCanvas is { } canvas ? canvas.Margin.Left + canvas.Margin.Right : 0;

    /// <summary>Gets the vertical space that the margin of the canvas takes.</summary>
    /// <returns>The sum of the top and bottom margin.</returns>
    private double GetVisualCanvasMarginY() => _visualBrushCanvas is { } canvas ? canvas.Margin.Top + canvas.Margin.Bottom : 0;
}
