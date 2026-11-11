// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the date picker automation peer.</summary>
public sealed class DatePickerAutomationPeerTests
{
    /// <summary>Verifies the metadata, expand collapse and value patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PeerExposesExpandCollapseAndValue()
    {
        var picker = new DatePicker { SelectedDate = new DateTime(2024, 2, 15, 0, 0, 0, DateTimeKind.Local) };
        var peer = (DatePickerAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(picker)!;
        var expand = (IExpandCollapseProvider)peer;

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Custom);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(DatePicker));
        await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.Value), peer)).IsTrue();
        await Assert.That(((IValueProvider)peer).Value).IsEqualTo(picker.ToString());
        await Assert.That(expand.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Collapsed);

        expand.Expand();

        await Assert.That(picker.IsDropDownOpen).IsTrue();
        await Assert.That(expand.ExpandCollapseState).IsEqualTo(ExpandCollapseState.Expanded);

        expand.Collapse();

        await Assert.That(picker.IsDropDownOpen).IsFalse();
    }

    /// <summary>Verifies the calendar is a child only while the drop-down is open.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CalendarIsAChildWhileOpen()
    {
        var picker = new DatePicker();
        var closed = new DatePickerAutomationPeer(picker).GetChildren()?.Count ?? 0;

        picker.IsDropDownOpen = true;

        await Assert.That(new DatePickerAutomationPeer(picker).GetChildren()!.Count).IsEqualTo(closed + 1);
    }
}
