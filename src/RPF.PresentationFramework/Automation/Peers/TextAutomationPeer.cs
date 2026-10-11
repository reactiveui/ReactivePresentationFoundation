// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the shared name and text-position behavior of text-hosting element peers.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares TextAutomationPeer abstract with no public abstract members; the public contract requires it.")]
public abstract class TextAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="TextAutomationPeer"/> class.</summary>
    /// <param name="owner">The element the peer represents.</param>
    protected TextAutomationPeer(FrameworkElement owner)
        : base(owner)
    {
    }

    /// <summary>Raises the active text position changed event for a text range.</summary>
    /// <param name="rangeStart">The start of the range.</param>
    /// <param name="rangeEnd">The end of the range.</param>
    public virtual void RaiseActiveTextPositionChangedEvent(TextPointer rangeStart, TextPointer rangeEnd) =>
        MS.Internal.Automation.ActiveTextPositionEvent.Raise(this, rangeStart, rangeEnd);

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = AutomationProperties.GetName(Owner);
        if (string.IsNullOrEmpty(name) && GetLabeledByCore() is { } label)
        {
            name = label.GetName();
        }

        return name ?? string.Empty;
    }
}
