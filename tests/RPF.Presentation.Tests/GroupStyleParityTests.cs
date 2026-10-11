// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Tests the group style parity members.</summary>
public sealed class GroupStyleParityTests
{
    /// <summary>The alternation count used by the test.</summary>
    private const int Count = 3;

    /// <summary>Verifies the panel falls back to the default group panel.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PanelDefaultsToDefaultGroupPanel()
    {
        var style = new GroupStyle();

        await Assert.That(style.Panel).IsSameReferenceAs(GroupStyle.DefaultGroupPanel);
    }

    /// <summary>Verifies the alternation count is stored.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AlternationCountRoundTrips()
    {
        var style = new GroupStyle { AlternationCount = Count };

        await Assert.That(style.AlternationCount).IsEqualTo(Count);
    }
}
