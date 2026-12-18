// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Peers;
using System.Windows.Documents;

namespace System.Windows.Controls.Primitives;

/// <summary>Displays one page produced by a <see cref="DocumentPaginator"/>.</summary>
public class DocumentPageView : FrameworkElement, IServiceProvider, IDisposable
{
    /// <summary>Identifies the zero-based number of the displayed page.</summary>
    public static readonly DependencyProperty PageNumberProperty = DependencyProperty.Register(
        nameof(PageNumber),
        typeof(int),
        typeof(DocumentPageView),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure, static (owner, _) => ((DocumentPageView)owner).OnPageNumberChanged()),
        static value => (int)value >= 0);

    /// <summary>Identifies how the page is stretched to fill the view.</summary>
    public static readonly DependencyProperty StretchProperty = Viewbox.StretchProperty.AddOwner(
        typeof(DocumentPageView),
        new FrameworkPropertyMetadata(Stretch.Uniform, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the directions in which the page may be stretched.</summary>
    public static readonly DependencyProperty StretchDirectionProperty = Viewbox.StretchDirectionProperty.AddOwner(
        typeof(DocumentPageView),
        new FrameworkPropertyMetadata(StretchDirection.Both, FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>The difference below which two page sizes or zooms are the same.</summary>
    private const double PageZoomTolerance = 0.0000001;

    /// <summary>Hosts the page visual and applies the scale of the page.</summary>
    private readonly ContainerVisual _host = new();

    /// <summary>Stores the paginator that produces the pages.</summary>
    private DocumentPaginator? _paginator;

    /// <summary>Stores the displayed page.</summary>
    private DocumentPage? _page;

    /// <summary>Stores whether the view has been disposed.</summary>
    private bool _isDisposed;

    /// <summary>Stores whether the first page of the view was requested from the paginator and has not arrived.</summary>
    private bool _requestPending;

    /// <summary>Stores the zoom of the page, which scales the page and divides the room that reflowing content gets.</summary>
    private double _pageZoom = 1;

    /// <summary>The text view of the page view, made when it is first asked for.</summary>
    private MS.Internal.Documents.DocumentPageTextView? _textView;

    /// <summary>Initializes a new instance of the <see cref="DocumentPageView"/> class.</summary>
    public DocumentPageView() => AddVisualChild(_host);

    /// <summary>Occurs when a page is connected to the view.</summary>
    public event EventHandler? PageConnected;

    /// <summary>Occurs when the page is disconnected from the view.</summary>
    public event EventHandler? PageDisconnected;

    /// <summary>Gets the displayed page, or <see cref="DocumentPage.Missing"/> when none is displayed.</summary>
    public DocumentPage DocumentPage => _page ?? DocumentPage.Missing;

    /// <summary>Gets or sets the paginator that produces the pages.</summary>
    public DocumentPaginator? DocumentPaginator
    {
        get => _paginator;
        set
        {
            if (ReferenceEquals(_paginator, value))
            {
                return;
            }

            CancelPendingRequest();
            if (_paginator is not null)
            {
                _paginator.PagesChanged -= OnPagesChanged;
                _paginator.GetPageCompleted -= OnGetPageCompleted;
            }

            _textView = null;
            _paginator = value;
            if (_paginator is not null)
            {
                _paginator.PagesChanged += OnPagesChanged;
                _paginator.GetPageCompleted += OnGetPageCompleted;
            }

            DisconnectPage();
            InvalidateMeasure();
        }
    }

    /// <summary>Gets or sets the zero-based number of the displayed page.</summary>
    public int PageNumber { get => (int)GetValue(PageNumberProperty)!; set => SetValue(PageNumberProperty, value); }

    /// <summary>Gets or sets how the page is stretched to fill the view.</summary>
    public Stretch Stretch { get => (Stretch)GetValue(StretchProperty)!; set => SetValue(StretchProperty, value); }

    /// <summary>Gets or sets the directions in which the page may be stretched.</summary>
    public StretchDirection StretchDirection { get => (StretchDirection)GetValue(StretchDirectionProperty)!; set => SetValue(StretchDirectionProperty, value); }

    /// <summary>
    /// Gets or sets a value indicating whether the first page of a flow document is requested from the paginator and delivered by the dispatcher, as WPF does, while a dispatcher frame runs.
    /// Without a running frame nothing would deliver the page, so the page is made by the measure.
    /// </summary>
    internal bool UseAsynchronousGetPage { get; set; } = true;

    /// <summary>Gets the page that the view shows, or null while it shows none.</summary>
    internal DocumentPage? DocumentPageInternal => _page;

    /// <summary>Gets a value indicating whether the view has been disposed.</summary>
    protected bool IsDisposed => _isDisposed;

    /// <inheritdoc/>
    protected sealed override int VisualChildrenCount => 1;

    /// <summary>Gets a value indicating whether the paginator lays a flow document out for the room the view has.</summary>
    private bool IsReflowingContent => _paginator?.Source is FlowDocument;

    /// <summary>Gets a value indicating whether the first page is requested asynchronously: the paginator is that of a flow document and a dispatcher frame runs to deliver the page.</summary>
    private bool RequestsPageAsynchronously => UseAsynchronousGetPage && _paginator is FlowDocumentPaginator && Dispatcher.FrameDepth > 0;

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType) => GetService(serviceType);

    /// <summary>Sets the zoom of the page: the page is shown at that scale and reflowing content gets the room divided by it.</summary>
    /// <param name="pageZoom">The zoom, where one is the natural size.</param>
    internal void SetPageZoom(double pageZoom)
    {
        if (Math.Abs(_pageZoom - pageZoom) < PageZoomTolerance)
        {
            return;
        }

        _pageZoom = pageZoom;
        InvalidateMeasure();
    }

    /// <summary>Gets a service: the text view of the page view, which wraps the text view of the page, as in WPF, or else a service of the paginator.</summary>
    /// <param name="serviceType">The service type.</param>
    /// <returns>The service, or null when it is not available.</returns>
    protected object? GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        if (serviceType == typeof(DocumentPageView))
        {
            return this;
        }

        if (_paginator is not IServiceProvider provider)
        {
            return null;
        }

        if (serviceType != typeof(ITextView))
        {
            return provider.GetService(serviceType);
        }

        if (_textView is null && provider.GetService(typeof(ITextContainer)) is ITextContainer container)
        {
            _textView = new(this, container);
        }

        return _textView;
    }

    /// <inheritdoc/>
    protected sealed override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(index, 0);
        return _host;
    }

    /// <inheritdoc/>
    /// <param name="availableSize">The space available to the view.</param>
    protected override Size MeasureOverride(Size availableSize)
    {
        ReflowContent(availableSize);
        (_paginator as FlowDocumentPaginator)?.RefreshTextOptions();
        ConnectPage();
        if (_page is null)
        {
            return default;
        }

        var zoomed = GetZoomedSize(_page.Size);
        var scale = ComputeScale(availableSize, zoomed);
        return new(zoomed.Width * scale.Width, zoomed.Height * scale.Height);
    }

    /// <inheritdoc/>
    /// <param name="finalSize">The space assigned to the view.</param>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_page is null)
        {
            return finalSize;
        }

        var zoomed = GetZoomedSize(_page.Size);
        var scale = ComputeScale(finalSize, zoomed);
        _host.Transform = new ScaleTransform(scale.Width * _pageZoom, scale.Height * _pageZoom);
        _textView?.OnTransformChanged();
        return new(zoomed.Width * scale.Width, zoomed.Height * scale.Height);
    }

    /// <summary>Releases the page and the paginator subscription.</summary>
    protected void Dispose() => Dispose(true);

    /// <summary>Releases the page and, when disposing, the paginator subscription.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        if (!disposing)
        {
            return;
        }

        DisconnectPage();
        DocumentPaginator = null;
    }

    /// <summary>Invoked when the display resolution changes.</summary>
    /// <param name="oldDpi">The previous scale.</param>
    /// <param name="newDpi">The new scale.</param>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        DisconnectPage();
        InvalidateMeasure();
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentPageViewAutomationPeer(this);

    /// <summary>Checks whether a page that a paginator produced can be shown.</summary>
    /// <param name="page">The page.</param>
    /// <returns>Whether the page is neither null nor <see cref="DocumentPage.Missing"/>.</returns>
    private static bool IsShowable(DocumentPage? page) => page is not null && page != DocumentPage.Missing;

    /// <summary>Raises <see cref="PageConnected"/>.</summary>
    /// <param name="e">The event data.</param>
    private void OnPageConnected(EventArgs e) => PageConnected?.Invoke(this, e);

    /// <summary>Raises <see cref="PageDisconnected"/>.</summary>
    /// <param name="e">The event data.</param>
    private void OnPageDisconnected(EventArgs e) => PageDisconnected?.Invoke(this, e);

    /// <summary>Replaces the displayed page after the page number changed.</summary>
    private void OnPageNumberChanged()
    {
        CancelPendingRequest();
        DisconnectPage();
        InvalidateMeasure();
    }

    /// <summary>Replaces the displayed page when it is among the changed pages.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The changed page range.</param>
    private void OnPagesChanged(object sender, PagesChangedEventArgs e)
    {
        var number = PageNumber;
        if (number < e.Start || (e.Count != int.MaxValue && number >= e.Start + e.Count))
        {
            return;
        }

        if (_page is not null && IsReflowingContent)
        {
            // While the viewer prints, the paginator has the page size of the printer: the page that is shown stays until the print job restored the size.
            if (GetHostViewer() is not { IsPrintInProgress: true })
            {
                RequestRefresh();
            }

            InvalidateMeasure();
            return;
        }

        DisconnectPage();
        InvalidateMeasure();
    }

    /// <summary>Gets the size of a page after the zoom.</summary>
    /// <param name="page">The size of the page.</param>
    /// <returns>The zoomed size.</returns>
    private Size GetZoomedSize(Size page) => new(page.Width * _pageZoom, page.Height * _pageZoom);

    /// <summary>Gets the viewer that hosts the view, found through the template or the visual tree.</summary>
    /// <returns>The viewer, or null when the view is not hosted by one.</returns>
    private DocumentViewerBase? GetHostViewer()
    {
        if (TemplatedParent is DocumentViewerBase templated)
        {
            return templated;
        }

        var parent = VisualTreeHelper.GetParent(this);
        while (parent is not null)
        {
            if (parent is DocumentViewerBase viewer)
            {
                return viewer;
            }

            parent = VisualTreeHelper.GetParent(parent);
        }

        return null;
    }

    /// <summary>Gives the paginator the room of a master view that shows reflowing content: the available size divided by the page zoom.</summary>
    /// <param name="availableSize">The space available to the view.</param>
    private void ReflowContent(Size availableSize)
    {
        if (_paginator is not { } paginator || (double.IsInfinity(availableSize.Width) && double.IsInfinity(availableSize.Height)) || !IsReflowMaster())
        {
            return;
        }

        var current = paginator.PageSize;
        var next = GetReflowSize(availableSize, current);
        if (Math.Abs(current.Width - next.Width) <= PageZoomTolerance && Math.Abs(current.Height - next.Height) <= PageZoomTolerance)
        {
            return;
        }

        paginator.PageSize = next;
    }

    /// <summary>Checks whether this view is the master page view of a viewer that is not printing, which is the view that gives the paginator its room.</summary>
    /// <returns>Whether the view reflows the content.</returns>
    private bool IsReflowMaster() =>
        IsReflowingContent && DocumentViewerBase.GetIsMasterPage(this) && GetHostViewer() is { IsPrintInProgress: false } viewer && viewer.IsMasterPageView(this);

    /// <summary>Computes the page size that reflowing content gets.</summary>
    /// <param name="availableSize">The space available to the view.</param>
    /// <param name="current">The page size the paginator has.</param>
    /// <returns>The new page size.</returns>
    private Size GetReflowSize(Size availableSize, Size current)
    {
        if (double.IsInfinity(availableSize.Width))
        {
            var height = availableSize.Height / _pageZoom;
            return new(height * (current.Width / current.Height), height);
        }

        if (double.IsInfinity(availableSize.Height))
        {
            var width = availableSize.Width / _pageZoom;
            return new(width, width * (current.Height / current.Width));
        }

        return new(availableSize.Width / _pageZoom, availableSize.Height / _pageZoom);
    }

    /// <summary>Requests a new page in the background and keeps the shown page until it arrives.</summary>
    private void RequestRefresh()
    {
        if (_paginator is null || _isDisposed)
        {
            return;
        }

        _paginator.CancelAsync(this);
        _paginator.GetPageAsync(PageNumber, this);
    }

    /// <summary>Replaces the shown page with the page a background request produced.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The completion data.</param>
    private void OnGetPageCompleted(object sender, GetPageCompletedEventArgs e)
    {
        if (!ReferenceEquals(e.UserState, this))
        {
            return;
        }

        _requestPending = false;
        if (e.Cancelled || e.Error is not null)
        {
            return;
        }

        var page = e.DocumentPage;
        var hasPage = IsShowable(page);
        if (IsOutdated(e))
        {
            page?.Dispose();
            return;
        }

        if (!hasPage && _page is null)
        {
            return;
        }

        DisconnectPage();
        if (hasPage)
        {
            AttachPage(page!);
        }

        InvalidateMeasure();
    }

    /// <summary>Checks whether a completed request no longer applies: the view is gone or the request asked for another page number.</summary>
    /// <param name="e">The completion data.</param>
    /// <returns>Whether the page is not wanted.</returns>
    private bool IsOutdated(GetPageCompletedEventArgs e) => _isDisposed || e.PageNumber != PageNumber;

    /// <summary>Cancels the request for the first page, which is no longer wanted.</summary>
    private void CancelPendingRequest()
    {
        if (!_requestPending)
        {
            return;
        }

        _requestPending = false;
        _paginator?.CancelAsync(this);
    }

    /// <summary>Requests the page for the current page number from the paginator.</summary>
    private void ConnectPage()
    {
        if (_page is not null || _isDisposed || _paginator is null || _requestPending)
        {
            return;
        }

        var number = PageNumber;
        if (number >= _paginator.PageCount)
        {
            return;
        }

        if (RequestsPageAsynchronously)
        {
            _requestPending = true;
            _paginator.GetPageAsync(number, this);
            return;
        }

        var page = _paginator.GetPage(number);
        if (page is null || page == DocumentPage.Missing)
        {
            return;
        }

        AttachPage(page);
    }

    /// <summary>Shows a page and raises <see cref="PageConnected"/>.</summary>
    /// <param name="page">The page.</param>
    private void AttachPage(DocumentPage page)
    {
        _page = page;
        if (page.Visual is { } visual)
        {
            _ = _host.Children.Add(visual);
        }

        _textView?.OnPageConnected();
        OnPageConnected(EventArgs.Empty);
    }

    /// <summary>Removes the displayed page and disposes it.</summary>
    private void DisconnectPage()
    {
        if (_page is not { } page)
        {
            return;
        }

        _page = null;
        _host.Children.Clear();
        _textView?.OnPageDisconnected();
        OnPageDisconnected(EventArgs.Empty);
        page.Dispose();
    }

    /// <summary>Computes the scale that fits a page into a space according to <see cref="Stretch"/> and <see cref="StretchDirection"/>.</summary>
    /// <param name="available">The available space.</param>
    /// <param name="page">The page size.</param>
    /// <returns>The horizontal and vertical scale.</returns>
    private Size ComputeScale(Size available, Size page)
    {
        var stretch = Stretch;
        if (stretch == Stretch.None || page.Width <= 0 || page.Height <= 0)
        {
            return new(1, 1);
        }

        var x = double.IsInfinity(available.Width) ? 1 : available.Width / page.Width;
        var y = double.IsInfinity(available.Height) ? 1 : available.Height / page.Height;
        if (stretch == Stretch.Uniform)
        {
            x = Math.Min(x, y);
            y = x;
        }
        else if (stretch == Stretch.UniformToFill)
        {
            x = Math.Max(x, y);
            y = x;
        }

        var direction = StretchDirection;
        if (direction == StretchDirection.UpOnly)
        {
            x = Math.Max(1, x);
            y = Math.Max(1, y);
        }
        else if (direction == StretchDirection.DownOnly)
        {
            x = Math.Min(1, x);
            y = Math.Min(1, y);
        }

        return new(x, y);
    }
}
