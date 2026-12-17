// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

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

    /// <summary>Tells the viewer that the main scrolling region changed its extent, viewport, offsets, scale or pages across, so that the properties of the viewer follow.</summary>
    internal void InvalidateDocumentScrollInfo()
    {
        var info = _documentScrollInfo;
        var wasInternal = _internalIDSIChange;
        _internalIDSIChange = true;
        try
        {
            Publish(ExtentWidthKey, ref _publishedExtentWidth, info.ExtentWidth);
            Publish(ExtentHeightKey, ref _publishedExtentHeight, info.ExtentHeight);
            Publish(ViewportWidthKey, ref _publishedViewportWidth, info.ViewportWidth);
            Publish(ViewportHeightKey, ref _publishedViewportHeight, info.ViewportHeight);
            if (!LayoutTransformMath.AreClose(HorizontalOffset, info.HorizontalOffset))
            {
                HorizontalOffset = info.HorizontalOffset;
            }

            if (!LayoutTransformMath.AreClose(VerticalOffset, info.VerticalOffset))
            {
                VerticalOffset = info.VerticalOffset;
            }

            var scrollZoom = info.Scale * DocumentViewerConstants.PercentPerScale;
            if (!LayoutTransformMath.AreClose(Zoom, scrollZoom))
            {
                Zoom = scrollZoom;
            }

            if (MaxPagesAcross != info.MaxPagesAcross)
            {
                MaxPagesAcross = info.MaxPagesAcross;
            }
        }
        finally
        {
            _internalIDSIChange = wasInternal;
        }
    }

    /// <summary>Tells the viewer that the page views of the main scrolling region changed.</summary>
    internal void InvalidatePageViewsInternal()
    {
        _pageViewCollectionChanged = true;
        InvalidatePageViews();
    }

    /// <summary>Handles the FitToWidth command.</summary>
    protected virtual void OnFitToWidthCommand() => _documentScrollInfo.FitToPageWidth();

    /// <summary>Handles the FitToHeight command.</summary>
    protected virtual void OnFitToHeightCommand() => _documentScrollInfo.FitToPageHeight();

    /// <summary>Handles the FitToMaxPagesAcross command.</summary>
    protected virtual void OnFitToMaxPagesAcrossCommand() => _documentScrollInfo.FitColumns(MaxPagesAcross);

    /// <summary>Handles the FitToMaxPagesAcross command with an explicit page count.</summary>
    /// <param name="pagesAcross">The number of pages.</param>
    protected virtual void OnFitToMaxPagesAcrossCommand(int pagesAcross)
    {
        if (pagesAcross is <= 0 or > DocumentViewerConstants.MaximumMaxPagesAcross)
        {
            throw new ArgumentOutOfRangeException(nameof(pagesAcross));
        }

        _documentScrollInfo.FitColumns(pagesAcross);
    }

    /// <summary>Handles the ViewThumbnails command.</summary>
    protected virtual void OnViewThumbnailsCommand() => _documentScrollInfo.ViewThumbnails();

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
    protected virtual void OnMoveUpCommand() => _documentScrollInfo.LineUp();

    /// <summary>Handles the MoveDown command.</summary>
    protected virtual void OnMoveDownCommand() => _documentScrollInfo.LineDown();

    /// <summary>Handles the MoveLeft command.</summary>
    protected virtual void OnMoveLeftCommand() => _documentScrollInfo.LineLeft();

    /// <summary>Handles the MoveRight command.</summary>
    protected virtual void OnMoveRightCommand() => _documentScrollInfo.LineRight();

    /// <summary>Handles the ScrollPageUp command.</summary>
    protected virtual void OnScrollPageUpCommand() => _documentScrollInfo.PageUp();

    /// <summary>Handles the ScrollPageDown command.</summary>
    protected virtual void OnScrollPageDownCommand() => _documentScrollInfo.PageDown();

    /// <summary>Handles the ScrollPageLeft command.</summary>
    protected virtual void OnScrollPageLeftCommand() => _documentScrollInfo.PageLeft();

    /// <summary>Handles the ScrollPageRight command.</summary>
    protected virtual void OnScrollPageRightCommand() => _documentScrollInfo.PageRight();

    /// <inheritdoc/>
    protected override void OnPreviousPageCommand() => _documentScrollInfo.ScrollToPreviousRow();

    /// <inheritdoc/>
    protected override void OnNextPageCommand() => _documentScrollInfo.ScrollToNextRow();

    /// <inheritdoc/>
    protected override void OnFirstPageCommand() => _documentScrollInfo.MakePageVisible(0);

    /// <inheritdoc/>
    protected override void OnLastPageCommand() => _documentScrollInfo.MakePageVisible(PageCount - 1);

    /// <inheritdoc/>
    protected override void OnGoToPageCommand(int pageNumber)
    {
        if (CanGoToPage(pageNumber))
        {
            _documentScrollInfo.MakePageVisible(pageNumber - 1);
        }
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

        // Without Control the wheel scrolls through the scroll viewer of the template.
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0)
        {
            return;
        }

        Zoom = NextZoom(Zoom, e.Delta > 0);
        e.Handled = true;
    }

    /// <summary>Creates a read-only numeric property key.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="changed">The callback that follows a change.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, double defaultValue, PropertyChangedCallback changed) =>
        DependencyProperty.RegisterReadOnly(name, typeof(double), typeof(DocumentViewer), new FrameworkPropertyMetadata(defaultValue, changed));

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
    private static double CoerceZoom(double zoom) => Math.Min(DocumentViewerConstants.MaximumZoom, Math.Max(DocumentViewerConstants.MinimumZoom, zoom));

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

    /// <summary>Sets a read-only property to a value when the value is not the one that was last set, which spares the boxing of the value.</summary>
    /// <param name="key">The key of the property.</param>
    /// <param name="published">The value that was last set.</param>
    /// <param name="value">The value.</param>
    private void Publish(DependencyPropertyKey key, ref double published, double value)
    {
        if (LayoutTransformMath.AreClose(published, value))
        {
            return;
        }

        published = value;
        SetValue(key, value);
    }

    /// <summary>Creates the main scrolling region, which lays the pages out.</summary>
    private void CreateDocumentScrollInfo()
    {
        DocumentGrid grid = new() { DocumentViewerOwner = this, Name = "DocumentGrid", Focusable = false };
        grid.SetCurrentValue(KeyboardNavigation.IsTabStopProperty, false);
        _documentScrollInfo = grid;
        AttachContent();
        _documentScrollInfo.VerticalPageSpacing = VerticalPageSpacing;
        _documentScrollInfo.HorizontalPageSpacing = HorizontalPageSpacing;
    }

    /// <summary>Gives the main scrolling region the paginator of the document.</summary>
    private void AttachContent() => _documentScrollInfo.Content = Document?.DocumentPaginator as DynamicDocumentPaginator;

    /// <summary>Gives the zoom to the main scrolling region and updates the flags of the zoom.</summary>
    /// <param name="zoom">The new zoom.</param>
    private void OnZoomChanged(double zoom)
    {
        if (!_internalIDSIChange)
        {
            _documentScrollInfo.SetScale(zoom / DocumentViewerConstants.PercentPerScale);
        }

        SetValue(CanIncreaseZoomKey, zoom < DocumentViewerConstants.MaximumZoom);
        SetValue(CanDecreaseZoomKey, zoom > DocumentViewerConstants.MinimumZoom);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Gives the horizontal offset to the main scrolling region and updates the flags of the movement.</summary>
    /// <param name="offset">The new offset.</param>
    private void OnHorizontalOffsetChanged(double offset)
    {
        if (!_internalIDSIChange)
        {
            _documentScrollInfo.SetHorizontalOffset(offset);
        }

        SetValue(CanMoveLeftKey, offset > 0.0);
        SetValue(CanMoveRightKey, offset < ExtentWidth - ViewportWidth);
    }

    /// <summary>Gives the vertical offset to the main scrolling region and updates the flags of the movement.</summary>
    /// <param name="offset">The new offset.</param>
    private void OnVerticalOffsetChanged(double offset)
    {
        if (!_internalIDSIChange)
        {
            _documentScrollInfo.SetVerticalOffset(offset);
        }

        SetValue(CanMoveUpKey, offset > 0.0);
        SetValue(CanMoveDownKey, offset < ExtentHeight - ViewportHeight);
    }

    /// <summary>Updates the flag of the movement to the right.</summary>
    /// <param name="extentWidth">The new extent width.</param>
    private void OnExtentWidthChanged(double extentWidth) => SetValue(CanMoveRightKey, HorizontalOffset < extentWidth - ViewportWidth);

    /// <summary>Updates the flag of the movement down.</summary>
    /// <param name="extentHeight">The new extent height.</param>
    private void OnExtentHeightChanged(double extentHeight) => SetValue(CanMoveDownKey, VerticalOffset < extentHeight - ViewportHeight);

    /// <summary>Updates the flag of the movement to the right.</summary>
    /// <param name="viewportWidth">The new viewport width.</param>
    private void OnViewportWidthChanged(double viewportWidth) => SetValue(CanMoveRightKey, HorizontalOffset < ExtentWidth - viewportWidth);

    /// <summary>Updates the flag of the movement down.</summary>
    /// <param name="viewportHeight">The new viewport height.</param>
    private void OnViewportHeightChanged(double viewportHeight) => SetValue(CanMoveDownKey, VerticalOffset < ExtentHeight - viewportHeight);

    /// <summary>Lays the pages out with a number of pages across.</summary>
    /// <param name="pagesAcross">The number of pages.</param>
    private void OnMaxPagesAcrossChanged(int pagesAcross)
    {
        if (!_internalIDSIChange)
        {
            _documentScrollInfo.SetColumns(pagesAcross);
        }
    }

    /// <summary>Gives the vertical spacing to the main scrolling region.</summary>
    /// <param name="spacing">The new spacing.</param>
    private void OnVerticalPageSpacingChanged(double spacing) => _documentScrollInfo.VerticalPageSpacing = spacing;

    /// <summary>Gives the horizontal spacing to the main scrolling region.</summary>
    /// <param name="spacing">The new spacing.</param>
    private void OnHorizontalPageSpacingChanged(double spacing) => _documentScrollInfo.HorizontalPageSpacing = spacing;

    /// <summary>Gives the main scrolling region the new setting of the page borders.</summary>
    /// <param name="showPageBorders">Whether the pages show borders.</param>
    private void OnShowPageBordersChanged(bool showPageBorders) => _documentScrollInfo.ShowPageBorders = showPageBorders;

    /// <summary>
    /// Puts the main scrolling region into the scroll viewer of the template, as WPF's <c>FindContentHost</c> does with its document grid: the region is the content and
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
        contentHost.Content = _documentScrollInfo;
        contentHost.ScrollInfo = _documentScrollInfo;
        if (!ReferenceEquals(_documentScrollInfo.Content, Document?.DocumentPaginator))
        {
            AttachContent();
        }
    }
}
