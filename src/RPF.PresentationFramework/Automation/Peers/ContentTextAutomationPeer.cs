// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the shared text behavior of framework content element peers.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares ContentTextAutomationPeer abstract with no abstract members; the public contract requires it.")]
public abstract class ContentTextAutomationPeer : FrameworkContentElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ContentTextAutomationPeer"/> class.</summary>
    /// <param name="owner">The framework content element.</param>
    protected ContentTextAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
    }

    /// <summary>Raises the active text position changed event for a text range.</summary>
    /// <param name="rangeStart">The start of the range.</param>
    /// <param name="rangeEnd">The end of the range.</param>
    public virtual void RaiseActiveTextPositionChangedEvent(TextPointer rangeStart, TextPointer rangeEnd)
    {
        ArgumentNullException.ThrowIfNull(rangeStart);
        ArgumentNullException.ThrowIfNull(rangeEnd);
        RaiseAutomationEvent(AutomationEvents.ActiveTextPositionChanged);
    }
}
