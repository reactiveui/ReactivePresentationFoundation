// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentGridPage.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace MS.Internal.Documents;

/// <summary>
/// Shows one page of a document viewer inside a content control. While <see cref="ShowPageBorders"/> is set, the container takes the style
/// of the theme that draws a border and a shadow around the page.
/// </summary>
internal sealed class DocumentGridPage : FrameworkElement
{
    /// <summary>The name of the resource of the style of a container that shows a border.</summary>
    private const string BorderedContainerResourceId = "DocumentGridPageContainerWithBorder";

    /// <summary>The key of the style of a container that shows a border.</summary>
    private static readonly ComponentResourceKey BorderedContainerKey = new(typeof(FrameworkElement), BorderedContainerResourceId);

    /// <summary>The control that holds the page view.</summary>
    private readonly ContentControl _documentContainer;

    /// <summary>Whether the container shows a border and a shadow.</summary>
    private bool _showPageBorders;

    /// <summary>Initializes a new instance of the <see cref="DocumentGridPage"/> class.</summary>
    internal DocumentGridPage()
    {
        DocumentPageView = new()
        {
            ClipToBounds = true,
            StretchDirection = StretchDirection.Both,
        };
        _documentContainer = new() { Content = DocumentPageView };
        AddVisualChild(_documentContainer);
    }

    /// <summary>Gets the view that shows the page.</summary>
    internal DocumentPageView DocumentPageView { get; }

    /// <summary>Gets the control that holds the page view.</summary>
    internal ContentControl DocumentContainer => _documentContainer;

    /// <summary>Gets or sets a value indicating whether the border and the shadow around the page show.</summary>
    internal bool ShowPageBorders
    {
        get => _showPageBorders;
        set
        {
            if (_showPageBorders == value)
            {
                return;
            }

            _showPageBorders = value;
            InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => 1;

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(index, 0);
        return _documentContainer;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var style = _showPageBorders ? TryFindResource(BorderedContainerKey) : TryFindResource(typeof(ContentControl));
        _documentContainer.SetCurrentValue(StyleProperty, style);
        _documentContainer.Measure(availableSize);
        return _documentContainer.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _documentContainer.Arrange(new(default, finalSize));
        return finalSize;
    }
}
