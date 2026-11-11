// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Command handling, input and layout helpers of the document viewer.</summary>
public partial class DocumentViewer
{
    /// <summary>Stores the zoom levels, from the largest to the smallest.</summary>
    private static readonly double[] ZoomLevels =
    [
        5000.0, 4000.0, 3200.0, 2400.0, 2000.0, 1600.0, 1200.0, 800.0, 400.0, 300.0, 200.0,
        175.0, 150.0, 125.0, 100.0, 75.0, 66.0, 50.0, 33.0, 25.0, 10.0, 5.0,
    ];

    /// <summary>Handles the FitToWidth command.</summary>
    protected virtual void OnFitToWidthCommand() => FitAcross(1, true);

    /// <summary>Handles the FitToHeight command.</summary>
    protected virtual void OnFitToHeightCommand() => FitAcross(1, false);

    /// <summary>Handles the FitToMaxPagesAcross command.</summary>
    protected virtual void OnFitToMaxPagesAcrossCommand() => FitAcross(MaxPagesAcross, true);

    /// <summary>Handles the FitToMaxPagesAcross command with an explicit page count.</summary>
    /// <param name="pagesAcross">The number of pages.</param>
    protected virtual void OnFitToMaxPagesAcrossCommand(int pagesAcross)
    {
        if (pagesAcross is <= 0 or > MaximumPagesAcross)
        {
            throw new ArgumentOutOfRangeException(nameof(pagesAcross));
        }

        MaxPagesAcross = pagesAcross;
        FitAcross(pagesAcross, true);
    }

    /// <summary>Handles the ViewThumbnails command.</summary>
    protected virtual void OnViewThumbnailsCommand() => OnFitToMaxPagesAcrossCommand(Math.Max(1, Math.Min(PageCount, ThumbnailColumns)));

    /// <summary>Handles the Find command; the find toolbar is not available on this platform.</summary>
    protected virtual void OnFindCommand()
    {
    }

    /// <summary>Handles the IncreaseZoom command.</summary>
    protected virtual void OnIncreaseZoomCommand()
    {
        if (!CanIncreaseZoom)
        {
            return;
        }

        Zoom = NextZoom(Zoom, true);
    }

    /// <summary>Handles the DecreaseZoom command.</summary>
    protected virtual void OnDecreaseZoomCommand()
    {
        if (!CanDecreaseZoom)
        {
            return;
        }

        Zoom = NextZoom(Zoom, false);
    }

    /// <summary>Handles the MoveUp command.</summary>
    protected virtual void OnMoveUpCommand() => VerticalOffset -= LineStep;

    /// <summary>Handles the MoveDown command.</summary>
    protected virtual void OnMoveDownCommand() => VerticalOffset += LineStep;

    /// <summary>Handles the MoveLeft command.</summary>
    protected virtual void OnMoveLeftCommand() => HorizontalOffset -= LineStep;

    /// <summary>Handles the MoveRight command.</summary>
    protected virtual void OnMoveRightCommand() => HorizontalOffset += LineStep;

    /// <summary>Handles the ScrollPageUp command.</summary>
    protected virtual void OnScrollPageUpCommand() => VerticalOffset -= ViewportHeight;

    /// <summary>Handles the ScrollPageDown command.</summary>
    protected virtual void OnScrollPageDownCommand() => VerticalOffset += ViewportHeight;

    /// <summary>Handles the ScrollPageLeft command.</summary>
    protected virtual void OnScrollPageLeftCommand() => HorizontalOffset -= ViewportWidth;

    /// <summary>Handles the ScrollPageRight command.</summary>
    protected virtual void OnScrollPageRightCommand() => HorizontalOffset += ViewportWidth;

    /// <inheritdoc/>
    protected override void OnPreviousPageCommand()
    {
        base.OnPreviousPageCommand();
        ResetOffsets();
    }

    /// <inheritdoc/>
    protected override void OnNextPageCommand()
    {
        base.OnNextPageCommand();
        ResetOffsets();
    }

    /// <inheritdoc/>
    protected override void OnFirstPageCommand()
    {
        base.OnFirstPageCommand();
        ResetOffsets();
    }

    /// <inheritdoc/>
    protected override void OnLastPageCommand()
    {
        base.OnLastPageCommand();
        ResetOffsets();
    }

    /// <inheritdoc/>
    protected override void OnGoToPageCommand(int pageNumber)
    {
        base.OnGoToPageCommand(pageNumber);
        ResetOffsets();
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        e.Handled = HandleKey(e.Key, (Keyboard.Modifiers & ModifierKeys.Control) != 0);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonDown(e);
        _ = Focus();
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPreviewMouseWheel(e);
        if (e.Handled)
        {
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            Zoom = NextZoom(Zoom, e.Delta > 0);
        }
        else
        {
            VerticalOffset -= e.Delta;
        }

        e.Handled = true;
    }

    /// <summary>Creates a read-only property key.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="type">The property type.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, Type type, object defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, type, typeof(DocumentViewer), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Registers the class command bindings of the viewer.</summary>
    private static void RegisterCommands()
    {
        Bind(NavigationCommands.IncreaseZoom, static v => v.OnIncreaseZoomCommand(), static v => v.CanIncreaseZoom);
        Bind(NavigationCommands.DecreaseZoom, static v => v.OnDecreaseZoomCommand(), static v => v.CanDecreaseZoom);
        Bind(FitToWidthCommand, static v => v.OnFitToWidthCommand(), static _ => true);
        Bind(FitToHeightCommand, static v => v.OnFitToHeightCommand(), static _ => true);
        Bind(FitToMaxPagesAcrossCommand, static v => v.OnFitToMaxPagesAcrossCommand(), static _ => true);
        Bind(ViewThumbnailsCommand, static v => v.OnViewThumbnailsCommand(), static v => v.PageCount > 0);
        Bind(ApplicationCommands.Find, static v => v.OnFindCommand(), static _ => false);
        Bind(ScrollBar.LineUpCommand, static v => v.OnMoveUpCommand(), static v => v.CanMoveUp);
        Bind(ScrollBar.LineDownCommand, static v => v.OnMoveDownCommand(), static v => v.CanMoveDown);
        Bind(ScrollBar.LineLeftCommand, static v => v.OnMoveLeftCommand(), static v => v.CanMoveLeft);
        Bind(ScrollBar.LineRightCommand, static v => v.OnMoveRightCommand(), static v => v.CanMoveRight);
        Bind(ScrollBar.PageUpCommand, static v => v.OnScrollPageUpCommand(), static v => v.CanMoveUp);
        Bind(ScrollBar.PageDownCommand, static v => v.OnScrollPageDownCommand(), static v => v.CanMoveDown);
        Bind(ScrollBar.PageLeftCommand, static v => v.OnScrollPageLeftCommand(), static v => v.CanMoveLeft);
        Bind(ScrollBar.PageRightCommand, static v => v.OnScrollPageRightCommand(), static v => v.CanMoveRight);
    }

    /// <summary>Registers one class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="execute">The action.</param>
    /// <param name="canExecute">The enabled test.</param>
    private static void Bind(RoutedCommand command, Action<DocumentViewer> execute, Func<DocumentViewer, bool> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(DocumentViewer),
            new(command, (s, _) => execute((DocumentViewer)s), (s, e) => e.CanExecute = canExecute((DocumentViewer)s)));

    /// <summary>Gets whether a value is a finite double.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when finite.</returns>
    private static bool IsFinite(object? value) => value is double number && double.IsFinite(number);

    /// <summary>Gets whether a value is a finite non-negative double.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when valid.</returns>
    private static bool IsNonNegative(object? value) => value is double number && double.IsFinite(number) && number >= 0;

    /// <summary>Clamps a zoom percentage.</summary>
    /// <param name="zoom">The requested zoom.</param>
    /// <returns>The permitted zoom.</returns>
    private static double CoerceZoom(double zoom) => Math.Min(MaximumZoom, Math.Max(MinimumZoom, zoom));

    /// <summary>Finds the next zoom level above or below a zoom.</summary>
    /// <param name="current">The current zoom.</param>
    /// <param name="up">True to find a larger level.</param>
    /// <returns>The next level, or the current end of the range.</returns>
    private static double NextZoom(double current, bool up)
    {
        if (up)
        {
            for (var i = ZoomLevels.Length - 1; i >= 0; i--)
            {
                if (ZoomLevels[i] > current)
                {
                    return ZoomLevels[i];
                }
            }

            return ZoomLevels[0];
        }

        for (var i = 0; i < ZoomLevels.Length; i++)
        {
            if (ZoomLevels[i] < current)
            {
                return ZoomLevels[i];
            }
        }

        return ZoomLevels[^1];
    }

    /// <summary>Handles a navigation key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="control">True when Control is held.</param>
    /// <returns>True when the key was used.</returns>
    private bool HandleKey(Key key, bool control)
    {
        Action? action = key switch
        {
            Key.Up => OnMoveUpCommand,
            Key.Down => OnMoveDownCommand,
            Key.Left => OnMoveLeftCommand,
            Key.Right => OnMoveRightCommand,
            Key.PageUp => OnScrollPageUpCommand,
            Key.PageDown => OnScrollPageDownCommand,
            Key.Home when control => OnFirstPageCommand,
            Key.End when control => OnLastPageCommand,
            _ => null,
        };

        action?.Invoke();
        return action is not null;
    }

    /// <summary>Applies the zoom to a set of page views.</summary>
    /// <param name="views">The page views.</param>
    private void ApplyZoom(ReadOnlyCollection<DocumentPageView> views)
    {
        var scale = Zoom / DefaultZoom;
        for (var i = 0; i < views.Count; i++)
        {
            views[i].LayoutTransform = new ScaleTransform(scale, scale);
        }
    }

    /// <summary>Handles a zoom change.</summary>
    private void OnZoomChanged()
    {
        var zoom = Zoom;
        SetValue(CanIncreaseZoomKey, zoom < MaximumZoom);
        SetValue(CanDecreaseZoomKey, zoom > MinimumZoom);
        ApplyZoom(PageViews);
        InvalidateMeasure();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Handles an offset change.</summary>
    private void OnOffsetChanged()
    {
        UpdateCanMove();
        InvalidateArrange();
    }

    /// <summary>Clamps an offset to the scrollable range.</summary>
    /// <param name="offset">The requested offset.</param>
    /// <param name="horizontal">True for the horizontal offset.</param>
    /// <returns>The permitted offset.</returns>
    private double CoerceOffset(double offset, bool horizontal)
    {
        var range = horizontal ? ExtentWidth - ViewportWidth : ExtentHeight - ViewportHeight;
        return Math.Max(0, Math.Min(offset, Math.Max(0, range)));
    }

    /// <summary>Scrolls back to the origin.</summary>
    private void ResetOffsets()
    {
        HorizontalOffset = 0;
        VerticalOffset = 0;
    }

    /// <summary>Updates the movement flags from the offsets.</summary>
    private void UpdateCanMove()
    {
        SetValue(CanMoveUpKey, VerticalOffset > 0);
        SetValue(CanMoveDownKey, VerticalOffset < ExtentHeight - ViewportHeight);
        SetValue(CanMoveLeftKey, HorizontalOffset > 0);
        SetValue(CanMoveRightKey, HorizontalOffset < ExtentWidth - ViewportWidth);
    }

    /// <summary>Computes the size of all laid out pages including spacing.</summary>
    /// <param name="views">The page views.</param>
    /// <returns>The extent.</returns>
    private Size ComputeExtent(ReadOnlyCollection<DocumentPageView> views)
    {
        if (views.Count == 0)
        {
            return default;
        }

        var across = Math.Min(MaxPagesAcross, views.Count);
        var rows = (views.Count + across - 1) / across;
        var width = 0.0;
        var height = 0.0;
        for (var i = 0; i < views.Count; i++)
        {
            width = Math.Max(width, views[i].DesiredSize.Width);
            height = Math.Max(height, views[i].DesiredSize.Height);
        }

        return new((across * width) + ((across + 1) * HorizontalPageSpacing), (rows * height) + ((rows + 1) * VerticalPageSpacing));
    }

    /// <summary>Publishes the extent and viewport and re-clamps the offsets.</summary>
    /// <param name="views">The page views.</param>
    /// <param name="viewport">The visible size.</param>
    private void UpdateScrollInfo(ReadOnlyCollection<DocumentPageView> views, Size viewport)
    {
        var extent = ComputeExtent(views);
        SetValue(ExtentWidthKey, extent.Width);
        SetValue(ExtentHeightKey, extent.Height);
        SetValue(ViewportWidthKey, viewport.Width);
        SetValue(ViewportHeightKey, viewport.Height);
        CoerceValue(HorizontalOffsetProperty);
        CoerceValue(VerticalOffsetProperty);
        UpdateCanMove();
    }

    /// <summary>Arranges the page views in a grid, shifted by the offsets.</summary>
    /// <param name="views">The page views.</param>
    private void ArrangePages(ReadOnlyCollection<DocumentPageView> views)
    {
        if (views.Count == 0)
        {
            return;
        }

        var across = Math.Min(MaxPagesAcross, views.Count);
        var cellWidth = 0.0;
        var cellHeight = 0.0;
        for (var i = 0; i < views.Count; i++)
        {
            cellWidth = Math.Max(cellWidth, views[i].DesiredSize.Width);
            cellHeight = Math.Max(cellHeight, views[i].DesiredSize.Height);
        }

        for (var i = 0; i < views.Count; i++)
        {
            var row = Math.DivRem(i, across, out var column);
            var x = HorizontalPageSpacing + (column * (cellWidth + HorizontalPageSpacing)) - HorizontalOffset;
            var y = VerticalPageSpacing + (row * (cellHeight + VerticalPageSpacing)) - VerticalOffset;
            views[i].Arrange(new(x, y, views[i].DesiredSize.Width, views[i].DesiredSize.Height));
        }
    }

    /// <summary>Zooms so that a number of pages fill the viewport in one direction.</summary>
    /// <param name="pagesAcross">The number of pages across.</param>
    /// <param name="width">True to fit the width, false to fit the height.</param>
    private void FitAcross(int pagesAcross, bool width)
    {
        var views = PageViews;
        if (views.Count == 0 || Zoom <= 0)
        {
            return;
        }

        var pageSize = width ? views[0].DesiredSize.Width : views[0].DesiredSize.Height;
        var viewport = width ? ViewportWidth : ViewportHeight;
        var spacing = width ? HorizontalPageSpacing : VerticalPageSpacing;
        var unscaled = pageSize * DefaultZoom / Zoom;
        if (unscaled <= 0 || viewport <= 0)
        {
            return;
        }

        var available = viewport - ((pagesAcross + 1) * spacing);
        Zoom = available > 0 ? CoerceZoom(available / (pagesAcross * unscaled) * DefaultZoom) : MinimumZoom;
    }
}
