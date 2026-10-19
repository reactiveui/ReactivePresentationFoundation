// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies status bar item defaults and content hosting.</summary>
public sealed class StatusBarItemTests
{
    /// <summary>Status bar items are content controls that do not take keyboard focus by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAreContentControlAndNonFocusable()
    {
        var item = new StatusBarItem();
        await Assert.That(item is ContentControl).IsTrue();
        await Assert.That(item.Focusable).IsFalse();
    }

    /// <summary>The item hosts the supplied content object without copying it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HostsContentWithoutCopying()
    {
        var content = new Separator();
        var item = new StatusBarItem { Content = content };
        await Assert.That(item.Content).IsSameReferenceAs(content);
    }
}
