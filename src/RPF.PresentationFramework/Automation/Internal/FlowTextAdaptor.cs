// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextAdaptor.cs.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>Exposes the text of a text box, a rich text box, a password box, a text block or a flow document through the UI Automation text pattern.</summary>
/// <param name="peer">The peer of the control.</param>
/// <param name="surface">The text of the control.</param>
internal sealed class FlowTextAdaptor(AutomationPeer peer, IFlowTextSurface surface) : ITextProvider
{
    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => new FlowTextRangeAdaptor(this, 0, surface.Text.Length);

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => surface.CanSelect ? SupportedTextSelection.Single : SupportedTextSelection.None;

    /// <summary>Gets the text of the control.</summary>
    internal IFlowTextSurface Surface => surface;

    /// <summary>Gets the peer of the control.</summary>
    internal AutomationPeer Peer => peer;

    /// <summary>Gets a value indicating whether the adaptor reports the changes of the text that no text box reports; the report lives as long as the text it follows.</summary>
    internal bool ReportsTextChanges { get; } = TextChangeRelay.Attach(peer, surface);

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The control has no selection.</exception>
    public ITextRangeProvider[] GetSelection()
    {
        if (!surface.CanSelect)
        {
            throw new InvalidOperationException("The text provider does not support a selection.");
        }

        surface.GetSelection(out var start, out var end);
        return [new FlowTextRangeAdaptor(this, start, end)];
    }

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() =>
        surface.TryGetVisibleRange(out var start, out var end) ? [new FlowTextRangeAdaptor(this, start, end)] : [new FlowTextRangeAdaptor(this, 0, 0)];

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">The element is not a child of the text.</exception>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement)
    {
        ArgumentNullException.ThrowIfNull(childElement);
        if (GetElement(childElement) is not { } element || !surface.TryGetElementRange(element, out var start, out var end))
        {
            throw new InvalidOperationException("The element is not a child of the text provider.");
        }

        return new FlowTextRangeAdaptor(this, start, end);
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The point is not over the text.</exception>
    public ITextRangeProvider RangeFromPoint(Point screenLocation)
    {
        var offset = surface.RenderScope is { } scope ? surface.GetOffsetFromPoint(ScreenToClient(scope, screenLocation)) : -1;
        return offset >= 0 ? new FlowTextRangeAdaptor(this, offset, offset) : throw new ArgumentException("The point is not over the text.", nameof(screenLocation));
    }

    /// <summary>Converts a point of the screen to the coordinates of an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="point">The point on the screen.</param>
    /// <returns>The point in the coordinates of the element; the point itself when the element is not shown.</returns>
    internal static Point ScreenToClient(UIElement element, Point point)
    {
        try
        {
            return element.PointFromScreen(point);
        }
        catch (InvalidOperationException)
        {
            return point;
        }
    }

    /// <summary>Converts a point of an element to the coordinates of the screen.</summary>
    /// <param name="element">The element.</param>
    /// <param name="point">The point in the coordinates of the element.</param>
    /// <returns>The point on the screen; the point itself when the element is not shown.</returns>
    internal static Point ClientToScreen(UIElement element, Point point)
    {
        try
        {
            return element.PointToScreen(point);
        }
        catch (InvalidOperationException)
        {
            return point;
        }
    }

    /// <summary>Gets the range between two positions of the text container, for the event that tells where the active position changed.</summary>
    /// <param name="rangeStart">The start, or null for the start of the text.</param>
    /// <param name="rangeEnd">The end, or null for the end of the text.</param>
    /// <returns>The range; null when both positions are null or one is not a position of this text, which stands for the whole text.</returns>
    internal ITextRangeProvider? RangeFromTextPointers(TextPointer? rangeStart, TextPointer? rangeEnd)
    {
        if (rangeStart is null && rangeEnd is null)
        {
            return null;
        }

        var start = rangeStart is null ? 0 : surface.GetOffset(rangeStart);
        var end = rangeEnd is null ? surface.Text.Length : surface.GetOffset(rangeEnd);
        return start < 0 || end < 0 ? null : new FlowTextRangeAdaptor(this, Math.Min(start, end), Math.Max(start, end));
    }

    /// <summary>Gets the provider of the element that holds the text: the viewer when a viewer shows the document.</summary>
    /// <returns>The provider.</returns>
    internal IRawElementProviderSimple GetEnclosingProvider() => (peer.EventsSource ?? peer).GetProvider();

    /// <summary>Gets the element that a provider stands for.</summary>
    /// <param name="provider">The provider.</param>
    /// <returns>The element, or null when the provider is not one of an element.</returns>
    private static DependencyObject? GetElement(IRawElementProviderSimple provider)
    {
        var childPeer = (provider as AutomationPeerProvider)?.Peer;
        return childPeer is UIElementAutomationPeer ui ? ui.Owner : (childPeer as ContentElementAutomationPeer)?.Owner;
    }
}
