// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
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

    /// <summary>Takes the offsets that the scroll viewer moved the pages to.</summary>
    /// <param name="offset">The offsets of the pages.</param>
    internal void OnGridScrolled(Vector offset)
    {
        SetCurrentValue(HorizontalOffsetProperty, offset.X);
        SetCurrentValue(VerticalOffsetProperty, offset.Y);
    }

    /// <summary>Takes the extent and viewport that the page grid measured and arranged, and the offsets it clamped to them.</summary>
    /// <param name="extent">The size of the pages with their spacing.</param>
    /// <param name="viewport">The size of the visible region.</param>
    /// <param name="offset">The clamped offsets.</param>
    internal void OnGridMetricsChanged(Size extent, Size viewport, Vector offset)
    {
        SetValue(ExtentWidthKey, extent.Width);
        SetValue(ExtentHeightKey, extent.Height);
        SetValue(ViewportWidthKey, viewport.Width);
        SetValue(ViewportHeightKey, viewport.Height);
        CoerceValue(HorizontalOffsetProperty);
        CoerceValue(VerticalOffsetProperty);
        OnGridScrolled(offset);
        UpdateCanMove();
    }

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

    /// <summary>Handles the Find command: shows the find tool bar, or hides it.</summary>
    protected virtual void OnFindCommand() => FindController.OnFindCommand();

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

        if (FindController.OnKeyDown(e))
        {
            e.Handled = true;
            return;
        }

        e.Handled = (Keyboard.Modifiers & ModifierKeys.Shift) == 0 && HandleKey(e.Key, (Keyboard.Modifiers & ModifierKeys.Control) != 0);
    }

    /// <inheritdoc/>
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPreviewMouseLeftButtonDown(e);
        UpdateRubberbandMode((Keyboard.Modifiers & ModifierKeys.Alt) != 0);
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonDown(e);
        if (_rubberband is not null)
        {
            return;
        }

        if (BeginFlowSelection(e))
        {
            return;
        }

        _ = Focus();
        BeginFixedSelection(e.GetPosition(this), e.ClickCount);
        if (_selectionAnchor is null)
        {
            return;
        }

        _ = CaptureMouse();
    }

    /// <inheritdoc/>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseMove(e);
        FlowSelection?.ExtendSelection(e.GetPosition(this));
        ExtendFixedSelection(e.GetPosition(this));
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnMouseLeftButtonUp(e);
        FlowSelection?.EndSelection();
        _selectionAnchor = null;
        if (!IsMouseCaptured)
        {
            return;
        }

        ReleaseMouseCapture();
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnLostMouseCapture(e);
        FlowSelection?.EndSelection();
        _selectionAnchor = null;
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

    /// <summary>Creates a read-only numeric property key.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, double defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(double), typeof(DocumentViewer), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Creates a read-only Boolean property key.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, bool defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(bool), typeof(DocumentViewer), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Registers the class command bindings of the viewer.</summary>
    private static void RegisterCommands()
    {
        Bind(NavigationCommands.IncreaseZoom, static v => v.OnIncreaseZoomCommand(), static v => v.CanIncreaseZoom);
        Bind(NavigationCommands.DecreaseZoom, static v => v.OnDecreaseZoomCommand(), static v => v.CanDecreaseZoom);
        Bind(FitToWidthCommand, static v => v.OnFitToWidthCommand(), static _ => true);
        Bind(FitToHeightCommand, static v => v.OnFitToHeightCommand(), static _ => true);
        Bind(FitToMaxPagesAcrossCommand, static v => v.OnFitToMaxPagesAcrossCommand(), static _ => true);
        Bind(ViewThumbnailsCommand, static v => v.OnViewThumbnailsCommand(), static v => v.PageCount > 0);
        Bind(ApplicationCommands.Find, static v => v.OnFindCommand(), static v => v.FindController.CanShow);
        Bind(ApplicationCommands.Copy, static v => v.CopyFixedSelection(), static v => v.HasFixedSelection);
        Bind(ApplicationCommands.SelectAll, static v => v.SelectAllFixedText(), static v => v.FixedText?.GetAllRange() is not null);
        RegisterSelectionCommands();
        TextEditorCommands.RegisterSelectionCommands(typeof(DocumentViewer));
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

    /// <summary>Lays the pages out again after a change of the zoom, the spacing or the number of pages across.</summary>
    private void InvalidatePageLayout()
    {
        InvalidateMeasure();
        Grid.InvalidateMeasure();
    }

    /// <summary>Gives the page grid the new setting of the page borders.</summary>
    private void OnShowPageBordersChanged() => Grid.ShowPageBorders = ShowPageBorders;

    /// <summary>
    /// Puts the page grid into the scroll viewer of the template, as WPF's <c>FindContentHost</c> does with its document grid: the grid is the content and
    /// the scrolling component. A template without a scroll viewer named PART_ContentHost cannot show pages.
    /// </summary>
    /// <exception cref="NotSupportedException">The template has no scroll viewer named PART_ContentHost.</exception>
    private void FindContentHost()
    {
        if (Template?.FindName(ContentHostName, this) is not ScrollViewer contentHost)
        {
            throw new NotSupportedException("The style of a DocumentViewer must include a ScrollViewer named PART_ContentHost.");
        }

        ScrollViewer = contentHost;
        contentHost.Focusable = false;
        contentHost.Content = Grid;
        contentHost.ScrollInfo = Grid;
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
        InvalidatePageLayout();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Handles an offset change.</summary>
    private void OnOffsetChanged()
    {
        Grid.SetOffsets(HorizontalOffset, VerticalOffset);
        UpdateCanMove();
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
