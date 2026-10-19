// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies that list view items are list box items that host their content.</summary>
public sealed class ListViewItemTests
{
    /// <summary>List view items derive from list box items and keep the supplied content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsListBoxItemAndHostsContent()
    {
        var content = new Separator();
        var item = new ListViewItem { Content = content };
        await Assert.That(item is ListBoxItem).IsTrue();
        await Assert.That(item.Content).IsSameReferenceAs(content);
    }
}
