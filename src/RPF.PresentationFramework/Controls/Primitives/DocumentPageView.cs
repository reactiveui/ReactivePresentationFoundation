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

    /// <summary>Hosts the page visual and applies the scale of the page.</summary>
    private readonly ContainerVisual _host = new();

    /// <summary>Stores the paginator that produces the pages.</summary>
    private DocumentPaginator? _paginator;

    /// <summary>Stores the displayed page.</summary>
    private DocumentPage? _page;

    /// <summary>Stores whether the view has been disposed.</summary>
    private bool _isDisposed;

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

            if (_paginator is not null)
            {
                _paginator.PagesChanged -= OnPagesChanged;
            }

            _paginator = value;
            if (_paginator is not null)
            {
                _paginator.PagesChanged += OnPagesChanged;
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

    /// <summary>Gets a value indicating whether the view has been disposed.</summary>
    protected bool IsDisposed => _isDisposed;

    /// <inheritdoc/>
    protected sealed override int VisualChildrenCount => 1;

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType) => GetService(serviceType);

    /// <summary>Gets the service of a type from the paginator.</summary>
    /// <param name="serviceType">The service type.</param>
    /// <returns>The service, or null when it is not available.</returns>
    protected object? GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return serviceType == typeof(DocumentPageView) ? this : (_paginator as IServiceProvider)?.GetService(serviceType);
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
        ConnectPage();
        if (_page is null)
        {
            return default;
        }

        var scale = ComputeScale(availableSize, _page.Size);
        return new(_page.Size.Width * scale.Width, _page.Size.Height * scale.Height);
    }

    /// <inheritdoc/>
    /// <param name="finalSize">The space assigned to the view.</param>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_page is null)
        {
            return finalSize;
        }

        var scale = ComputeScale(finalSize, _page.Size);
        _host.Transform = new ScaleTransform(scale.Width, scale.Height);
        return new(_page.Size.Width * scale.Width, _page.Size.Height * scale.Height);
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

        _page?.Dispose();
        _page = null;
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

    /// <summary>Raises <see cref="PageConnected"/>.</summary>
    /// <param name="e">The event data.</param>
    private void OnPageConnected(EventArgs e) => PageConnected?.Invoke(this, e);

    /// <summary>Raises <see cref="PageDisconnected"/>.</summary>
    /// <param name="e">The event data.</param>
    private void OnPageDisconnected(EventArgs e) => PageDisconnected?.Invoke(this, e);

    /// <summary>Replaces the displayed page after the page number changed.</summary>
    private void OnPageNumberChanged()
    {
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

        DisconnectPage();
        InvalidateMeasure();
    }

    /// <summary>Requests the page for the current page number from the paginator.</summary>
    private void ConnectPage()
    {
        if (_page is not null || _isDisposed || _paginator is null)
        {
            return;
        }

        var number = PageNumber;
        if (number >= _paginator.PageCount)
        {
            return;
        }

        var page = _paginator.GetPage(number);
        if (page is null || page == DocumentPage.Missing)
        {
            return;
        }

        _page = page;
        if (page.Visual is { } visual)
        {
            _ = _host.Children.Add(visual);
        }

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
