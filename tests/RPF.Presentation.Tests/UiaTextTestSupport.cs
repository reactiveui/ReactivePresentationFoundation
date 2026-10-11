// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Documents;
using RPF.Presentation.Automation;

namespace RPF.Presentation.Tests;

/// <summary>Helpers of the tests of the text pattern of text controls.</summary>
internal static class UiaTextTestSupport
{
    /// <summary>Gets the text pattern of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The pattern.</returns>
    internal static ITextProvider TextOf(UIElement element) => (ITextProvider)UIElementAutomationPeer.CreatePeerForElement(element)!.GetPattern(PatternInterface.Text)!;

    /// <summary>Creates a paragraph.</summary>
    /// <param name="inlines">The inline elements of the paragraph.</param>
    /// <returns>The paragraph.</returns>
    internal static Paragraph Para(params Inline[] inlines)
    {
        Paragraph paragraph = new();
        foreach (var inline in inlines)
        {
            paragraph.Inlines.Add(inline);
        }

        return paragraph;
    }

    /// <summary>Creates a flow document.</summary>
    /// <param name="blocks">The blocks of the document.</param>
    /// <returns>The document.</returns>
    internal static FlowDocument Doc(params Block[] blocks)
    {
        FlowDocument document = new();
        foreach (var block in blocks)
        {
            document.Blocks.Add(block);
        }

        return document;
    }

    /// <summary>Measures and arranges an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal static void Layout(UIElement element, double width, double height)
    {
        element.Measure(new(width, height));
        element.Arrange(new(0, 0, width, height));
    }

    /// <summary>Gets the text of the first range of a selection.</summary>
    /// <param name="text">The text pattern.</param>
    /// <returns>The selected text.</returns>
    internal static string SelectedText(ITextProvider text) => text.GetSelection()[0].GetText(-1);

    /// <summary>Records the events that peers raise.</summary>
    internal sealed class EventRecorder : IAutomationPeerObserver
    {
        /// <summary>Gets the events that were raised.</summary>
        internal List<AutomationEvents> Events { get; } = [];

        /// <inheritdoc/>
        public void PeerInvalidated(AutomationPeer peer, AutomationPeerInvalidation invalidation)
        {
        }

        /// <inheritdoc/>
        public void RootsChanged()
        {
        }

        /// <inheritdoc/>
        public void PropertyChanged(AutomationPeer peer, AutomationProperty automationProperty, object? oldValue, object? newValue)
        {
        }

        /// <inheritdoc/>
        public void EventRaised(AutomationPeer peer, AutomationEvents eventId) => Events.Add(eventId);

        /// <inheritdoc/>
        public void NotificationRaised(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId)
        {
        }
    }
}
#endif
