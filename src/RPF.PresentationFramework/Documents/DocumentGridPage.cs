// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGridPage.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace MS.Internal.Documents;

/// <summary>
/// Shows one page of a document viewer inside a content control. While <see cref="ShowPageBorders"/> is set, the container takes the style
/// of the theme that draws a border and a shadow around the page. The page is scaled to the size the grid gives the grid page.
/// </summary>
internal sealed class DocumentGridPage : FrameworkElement, IDisposable
{
    /// <summary>The name of the resource of the style of a container that shows a border.</summary>
    private const string BorderedContainerResourceId = "DocumentGridPageContainerWithBorder";

    /// <summary>The key of the style of a container that shows a border.</summary>
    private static readonly ComponentResourceKey BorderedContainerKey = new(typeof(FrameworkElement), BorderedContainerResourceId);

    /// <summary>The view that shows the page.</summary>
    private readonly DocumentPageView _documentPageView;

    /// <summary>The control that holds the page view.</summary>
    private readonly ContentControl _documentContainer;

    /// <summary>Whether the container shows a border and a shadow.</summary>
    private bool _showPageBorders;

    /// <summary>Whether the page view loaded its page.</summary>
    private bool _loaded;

    /// <summary>Whether the grid page was disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="DocumentGridPage"/> class.</summary>
    internal DocumentGridPage()
    {
        _documentPageView = new()
        {
            ClipToBounds = true,
            StretchDirection = StretchDirection.Both,
            PageNumber = int.MaxValue,
        };
        _documentPageView.PageConnected += OnPageConnected;
        _documentContainer = new() { Content = _documentPageView };
        AddVisualChild(_documentContainer);
    }

    /// <summary>Raised when the page view loaded its page.</summary>
    internal event EventHandler? PageLoaded;

    /// <summary>Gets the page that the view shows.</summary>
    internal DocumentPage DocumentPage
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _documentPageView.DocumentPage;
        }
    }

    /// <summary>Gets or sets the zero-based number of the page that is shown.</summary>
    internal int PageNumber
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _documentPageView.PageNumber;
        }

        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_documentPageView.PageNumber != value)
            {
                _documentPageView.PageNumber = value;
            }
        }
    }

    /// <summary>Gets the view that shows the page.</summary>
    internal DocumentPageView DocumentPageView
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _documentPageView;
        }
    }

    /// <summary>Gets the control that holds the page view.</summary>
    internal ContentControl DocumentContainer => _documentContainer;

    /// <summary>Gets or sets a value indicating whether the border and the shadow around the page show.</summary>
    internal bool ShowPageBorders
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _showPageBorders;
        }

        set
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_showPageBorders == value)
            {
                return;
            }

            _showPageBorders = value;
            InvalidateMeasure();
        }
    }

    /// <summary>Gets a value indicating whether the page view loaded its page.</summary>
    internal bool IsPageLoaded
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _loaded;
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _disposed ? 0 : 1;

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _documentPageView.PageConnected -= OnPageConnected;
        ((IDisposable)_documentPageView).Dispose();
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNotEqual(index, 0);
        return _documentContainer;
    }

    /// <summary>Measures the page, and scales it to the width that the grid gives it.</summary>
    /// <param name="availableSize">The size of the page, scaled.</param>
    /// <returns>The size that the grid gave.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var style = _showPageBorders ? TryFindResource(BorderedContainerKey) : TryFindResource(typeof(ContentControl));
        _documentContainer.SetCurrentValue(StyleProperty, style);
        _documentContainer.Measure(availableSize);
        var pageSize = _documentPageView.DocumentPage.Size;
        if (!pageSize.IsEmpty && pageSize.Width > 0)
        {
            _documentPageView.SetPageZoom(availableSize.Width / pageSize.Width);
        }

        return availableSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _documentContainer.Arrange(new(default, finalSize));
        return finalSize;
    }

    /// <summary>Remembers that the page view loaded its page and tells the grid.</summary>
    /// <param name="sender">The page view.</param>
    /// <param name="e">The event data.</param>
    private void OnPageConnected(object? sender, EventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _loaded = true;
        PageLoaded?.Invoke(this, EventArgs.Empty);
    }
}
