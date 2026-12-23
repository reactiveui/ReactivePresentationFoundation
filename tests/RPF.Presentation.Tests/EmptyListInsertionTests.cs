// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks insertion stops inside empty list structures against Windows Desktop 11.</summary>
public sealed class EmptyListInsertionTests
{
    /// <summary>An empty list has no text scope, while an empty item permits insertion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyListHasNoCaretStop()
    {
        var list = new List();
        var document = new FlowDocument();
        document.Blocks.Add(new Paragraph(new Run("a")));
        document.Blocks.Add(list);
        document.Blocks.Add(new Paragraph(new Run("b")));
        await Assert.That(list.ContentStart.IsAtInsertionPosition).IsFalse();
        var item = new ListItem();
        list.ListItems.Add(item);
        await Assert.That(item.ContentStart.IsAtInsertionPosition).IsTrue();
        await Assert.That(item.ContentEnd.IsAtInsertionPosition).IsTrue();
        await Assert.That(list.ContentStart.IsAtInsertionPosition).IsFalse();
        await Assert.That(list.ContentEnd.IsAtInsertionPosition).IsFalse();
    }
}
