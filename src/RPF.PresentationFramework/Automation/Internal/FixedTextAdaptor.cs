// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextAdaptor.cs.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>Exposes the text of a fixed document through the UI Automation text pattern.</summary>
/// <param name="peer">The peer of the document.</param>
/// <param name="container">The text of the document.</param>
internal sealed class FixedTextAdaptor(DocumentAutomationPeer peer, FixedTextContainer container) : ITextProvider
{
    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => new FixedTextRangeAdaptor(this, container.GetAllRange() ?? container.GetEmptyRange());

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => SupportedTextSelection.Single;

    /// <summary>Gets the text of the document.</summary>
    internal FixedTextContainer Container => container;

    /// <summary>Gets the peer of the document.</summary>
    internal DocumentAutomationPeer Peer => peer;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection()
    {
        var anchor = container.TextSelection.AnchorPosition ?? container.GetStart() ?? container.GetEmptyRange().Start;
        var active = container.TextSelection.MovingPosition ?? anchor;
        return [new FixedTextRangeAdaptor(this, new(anchor, active))];
    }

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges()
    {
        List<ITextRangeProvider> ranges = [];
        if (GetViewer() is { } viewer)
        {
            foreach (var page in viewer.GetVisiblePages())
            {
                if (container.GetPageRange(page) is { } range)
                {
                    ranges.Add(new FixedTextRangeAdaptor(this, range));
                }
            }
        }

        if (ranges.Count == 0)
        {
            var start = container.GetStart() ?? container.GetEmptyRange().Start;
            ranges.Add(new FixedTextRangeAdaptor(this, new(start, start)));
        }

        return [.. ranges];
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">A fixed document has no child elements that stand for a part of its text.</exception>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement)
    {
        ArgumentNullException.ThrowIfNull(childElement);
        throw new InvalidOperationException("The element is not a child of the text provider.");
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The point is not over a page of the document.</exception>
    public ITextRangeProvider RangeFromPoint(Point screenLocation)
    {
        if (GetViewer() is { } viewer && FindPosition(viewer, screenLocation) is { } position)
        {
            return new FixedTextRangeAdaptor(this, new(position, position));
        }

        throw new ArgumentException("The point is not over the text of the document.", nameof(screenLocation));
    }

    /// <summary>Gets the viewer that shows the document.</summary>
    /// <returns>The viewer, or null when the document is not shown by a document viewer.</returns>
    internal DocumentViewer? GetViewer() => (peer.EventsSource as DocumentViewerBaseAutomationPeer)?.Owner as DocumentViewer;

    /// <summary>
    /// Finds the position of the text at a point of the screen as WPF's <c>TextAdaptor.RangeFromPoint</c> does: the text view of the viewer gives the position
    /// of the page under the point, snapped to its text.
    /// </summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="screenLocation">The point.</param>
    /// <returns>The position, or null when the point is over no page in view.</returns>
    private static ITextPointer? FindPosition(DocumentViewer viewer, Point screenLocation) => viewer.GetFixedTextPosition(viewer.PointFromScreen(screenLocation), false);
}
