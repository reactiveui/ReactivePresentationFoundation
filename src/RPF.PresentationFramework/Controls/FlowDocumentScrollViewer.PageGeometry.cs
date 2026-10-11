// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/FlowDocumentFormatter.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>The page properties that apply to a document that is shown in one scrolling column: the page padding and the width of the page.</content>
public partial class FlowDocumentScrollViewer
{
    /// <summary>Stores the document whose page properties the host follows.</summary>
    private FlowDocument? _geometrySource;

    /// <summary>Makes the host follow the page padding and the page width of a document.</summary>
    /// <param name="source">The displayed document, or null.</param>
    private void ApplyPageGeometry(FlowDocument? source)
    {
        // The column properties do not apply: the document is one column of the content width.
        _geometrySource?.PresentationChanged -= OnSourcePresentationChanged;
        _geometrySource = source;
        _geometrySource?.PresentationChanged += OnSourcePresentationChanged;
        UpdatePageGeometry();
    }

    /// <summary>Updates the padding and the width of the host after the page properties of the document changed.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The event data.</param>
    private void OnSourcePresentationChanged(object? sender, EventArgs e) => UpdatePageGeometry();

    /// <summary>Applies the page properties of the document to the host.</summary>
    private void UpdatePageGeometry()
    {
        if (_geometrySource is not { } source)
        {
            _host.ClearValue(Control.PaddingProperty);
            _host.ClearValue(FrameworkElement.WidthProperty);
            _host.ClearValue(FrameworkElement.MinWidthProperty);
            _host.ClearValue(FrameworkElement.MaxWidthProperty);
            return;
        }

        _host.Padding = source.ComputePageMargin();
        _host.MinWidth = source.MinPageWidth;
        _host.MaxWidth = source.MaxPageWidth;
        _host.Width = source.PageWidth;
        InvalidateMeasure();
    }
}
