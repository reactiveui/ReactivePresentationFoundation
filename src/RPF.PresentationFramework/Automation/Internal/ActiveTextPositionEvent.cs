// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/TextAutomationPeer.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using RPF.Presentation.Automation;

namespace MS.Internal.Automation;

#nullable disable annotations

/// <summary>Raises the active text position changed event with the range where the position changed.</summary>
internal static class ActiveTextPositionEvent
{
    /// <summary>Raises the event for a peer.</summary>
    /// <param name="peer">The peer of the text control.</param>
    /// <param name="rangeStart">The start of the range, or null for the start of the text.</param>
    /// <param name="rangeEnd">The end of the range, or null for the end of the text.</param>
    internal static void Raise(AutomationPeer peer, TextPointer rangeStart, TextPointer rangeEnd)
    {
        if (!AutomationPeerObservers.HasObservers)
        {
            return;
        }

        // No range stands for the whole text, as in WPF: the positions are not of this text, or both are missing.
        var range = (peer.GetPattern(PatternInterface.Text) as FlowTextAdaptor)?.RangeFromTextPointers(rangeStart, rangeEnd);
        peer.RaiseAutomationEvent(AutomationEvents.ActiveTextPositionChanged, new ActiveTextPositionChangedEventArgs(range));
    }
}

#nullable restore annotations
