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
    public override UIElement? RenderScope => Host ?? PageScope;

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

    /// <summary>Gets the viewer whose pages show the document, or null when a rich text box shows it or no viewer does.</summary>
    private UIElement? PageScope => Host is null ? (peer.EventsSource as FrameworkElementAutomationPeer)?.Owner : null;

    /// <summary>Gets the text of the rich text box that shows the document.</summary>
    private RichTextBoxTextSurface? HostSurface => Host is { } host ? new(host) : null;

    /// <inheritdoc/>
    public override IDisposable? ObserveTextChanges(Action changed)
    {
        EventHandler handler = (_, _) => ReportUnhostedChange(changed);
        document.Changed += handler;
        return new TextChangeSubscription(() => document.Changed -= handler);
    }

    /// <inheritdoc/>
    public override Rect GetSpanRect(int start, int end) => PageScope is { } scope ? FlowPageGeometry.GetSpanRect(scope, Container, start, end) : base.GetSpanRect(start, end);

    /// <inheritdoc/>
    public override bool TryGetLine(int offset, out int start, out int end) =>
        PageScope is { } scope ? FlowPageGeometry.TryGetLine(scope, Container, Text.Length, offset, out start, out end) : base.TryGetLine(offset, out start, out end);

    /// <inheritdoc/>
    public override int GetOffsetFromPoint(Point point) =>
        PageScope is { } scope ? FlowPageGeometry.GetOffsetFromPoint(scope, Container, point) : HostSurface?.GetOffsetFromPoint(point) ?? -1;

    /// <inheritdoc/>
    public override bool TryGetVisibleRange(out int start, out int end) =>
        PageScope is { } scope ? FlowPageGeometry.TryGetVisibleRange(scope, Container, out start, out end) : base.TryGetVisibleRange(out start, out end);

    /// <inheritdoc/>
    public override Rect GetVisibleArea() => PageScope is { } scope ? FlowPageGeometry.GetVisibleArea(scope, Container) : HostSurface?.GetVisibleArea() ?? Rect.Empty;

    /// <inheritdoc/>
    public override void ScrollIntoView(int start, int end, bool alignToTop)
    {
        if (PageScope is not { } scope)
        {
            HostSurface?.ScrollIntoView(start, end, alignToTop);
            return;
        }

        ShowPage(scope, start);
    }

    /// <summary>Reports a change of the document unless a rich text box shows it and reports the change itself.</summary>
    /// <param name="changed">Reports the change.</param>
    private void ReportUnhostedChange(Action changed)
    {
        if (Host is not null)
        {
            return;
        }

        changed();
    }

    /// <summary>Goes to the page that holds an offset, unless a page that is shown holds it.</summary>
    /// <param name="scope">The viewer that shows the pages.</param>
    /// <param name="offset">The offset.</param>
    private void ShowPage(UIElement scope, int offset)
    {
        if (FlowPageGeometry.IsShown(scope, Container, offset) || ((IDocumentPaginatorSource)document).DocumentPaginator is not DynamicDocumentPaginator paginator)
        {
            return;
        }

        var page = paginator.GetPageNumber(At(offset, LogicalDirection.Forward)) + 1;
        if (scope is FlowDocumentPageViewer viewer)
        {
            viewer.GoToPage(page);
        }
        else if (scope is FlowDocumentReader reader)
        {
            reader.GoToPageForAutomation(page);
        }

        scope.UpdateLayout();
    }

    /// <summary>Gets the selection of the paginated viewer that shows the document.</summary>
    /// <returns>The selection, or null when the viewer has none.</returns>
    private TextSelection? GetViewerSelection() => (peer.EventsSource as FrameworkElementAutomationPeer)?.Owner switch
    {
        FlowDocumentPageViewer viewer => viewer.Selection,
        FlowDocumentReader reader => reader.Selection,
        DocumentViewer documentViewer => documentViewer.FlowSelection?.Selection,
        _ => null,
    };
}
