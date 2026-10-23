// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using RPF.Presentation.Automation;

namespace RPF.Accessibility.Mirror;

/// <summary>The control patterns a peer supports, looked up once per read.</summary>
/// <param name="Toggle">The toggle provider, or null.</param>
/// <param name="Invoke">The invoke provider, or null.</param>
/// <param name="Expand">The expand and collapse provider, or null.</param>
/// <param name="SelectionItem">The selection item provider, or null.</param>
/// <param name="Selection">The selection provider, or null.</param>
/// <param name="Range">The range value provider, or null.</param>
/// <param name="Value">The value provider, or null.</param>
/// <param name="Caret">The text caret provider, or null.</param>
[DebuggerDisplay("PatternSet")]
internal readonly record struct PatternSet(
    IToggleProvider? Toggle,
    IInvokeProvider? Invoke,
    IExpandCollapseProvider? Expand,
    ISelectionItemProvider? SelectionItem,
    ISelectionProvider? Selection,
    IRangeValueProvider? Range,
    IValueProvider? Value,
    IAutomationTextCaretProvider? Caret)
{
    /// <summary>Looks up the patterns of a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The patterns.</returns>
    internal static PatternSet Of(AutomationPeer peer) => new(
        peer.GetPattern(PatternInterface.Toggle) as IToggleProvider,
        peer.GetPattern(PatternInterface.Invoke) as IInvokeProvider,
        peer.GetPattern(PatternInterface.ExpandCollapse) as IExpandCollapseProvider,
        peer.GetPattern(PatternInterface.SelectionItem) as ISelectionItemProvider,
        peer.GetPattern(PatternInterface.Selection) as ISelectionProvider,
        peer.GetPattern(PatternInterface.RangeValue) as IRangeValueProvider,
        peer.GetPattern(PatternInterface.Value) as IValueProvider,
        peer as IAutomationTextCaretProvider);
}
