// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>The text of a <see cref="FlowDocument"/> that a viewer shows, for the UI Automation text pattern.</summary>
/// <param name="document">The document.</param>
/// <param name="peer">The peer of the document, whose events source is the peer of the viewer.</param>
internal sealed class DocumentTextSurface(FlowDocument document, DocumentAutomationPeer peer) : ContainerTextSurface
{
    /// <inheritdoc/>
    public override UIElement? RenderScope => Host;

    /// <inheritdoc/>
    public override DependencyObject Owner => document;

    /// <inheritdoc/>
    public override bool IsReadOnly => Host?.IsReadOnly ?? true;

    /// <inheritdoc/>
    protected override TextContainer Container => document.TextContainer;

    /// <inheritdoc/>
    protected override TextRange? Selection => Host?.Selection ?? GetViewerSelection();

    /// <summary>Gets the rich text box that shows the document, or null when a paginated viewer shows it.</summary>
    private RichTextBox? Host => document.FormattingOwner as RichTextBox;

    /// <summary>Gets the text of the rich text box that shows the document.</summary>
    private RichTextBoxTextSurface? HostSurface => Host is { } host ? new(host) : null;

    /// <inheritdoc/>
    public override int GetOffsetFromPoint(Point point) => HostSurface?.GetOffsetFromPoint(point) ?? -1;

    /// <inheritdoc/>
    public override Rect GetVisibleArea() => HostSurface?.GetVisibleArea() ?? Rect.Empty;

    /// <inheritdoc/>
    public override void ScrollIntoView(int start, int end, bool alignToTop) => HostSurface?.ScrollIntoView(start, end, alignToTop);

    /// <summary>Gets the selection of the paginated viewer that shows the document.</summary>
    /// <returns>The selection, or null when the viewer has none.</returns>
    private TextSelection? GetViewerSelection() => (peer.EventsSource as FrameworkElementAutomationPeer)?.Owner switch
    {
        FlowDocumentPageViewer viewer => viewer.Selection,
        FlowDocumentReader reader => reader.Selection,
        _ => null,
    };
}
