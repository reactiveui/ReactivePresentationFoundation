// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks adjacent block navigation through physical collection changes.</summary>
public sealed class BlockSiblingNavigationTests
{
    /// <summary>Tracks boundaries, insertion, removal, and movement between block owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdjacentBlocksFollowCurrentOwner()
    {
        Paragraph first = new();
        Section middle = new();
        Paragraph last = new();
        await Assert.That(middle.PreviousBlock).IsNull();
        await Assert.That(middle.NextBlock).IsNull();

        FlowDocument document = new();
        document.Blocks.Add(first);
        document.Blocks.Add(middle);
        document.Blocks.Add(last);
        await Assert.That(first.PreviousBlock).IsNull();
        await Assert.That(last.NextBlock).IsNull();
        await Assert.That(first.NextBlock).IsSameReferenceAs(middle);
        await Assert.That(middle.PreviousBlock).IsSameReferenceAs(first);
        await Assert.That(middle.NextBlock).IsSameReferenceAs(last);
        await Assert.That(last.PreviousBlock).IsSameReferenceAs(middle);

        _ = document.Blocks.Remove(middle);
        await Assert.That(middle.PreviousBlock).IsNull();
        await Assert.That(middle.NextBlock).IsNull();
        await Assert.That(first.NextBlock).IsSameReferenceAs(last);
        await Assert.That(last.PreviousBlock).IsSameReferenceAs(first);

        Section owner = new();
        owner.Blocks.Add(middle);
        _ = document.Blocks.Remove(first);
        owner.Blocks.Add(first);
        await Assert.That(middle.PreviousBlock).IsNull();
        await Assert.That(middle.NextBlock).IsSameReferenceAs(first);
        await Assert.That(first.PreviousBlock).IsSameReferenceAs(middle);
        await Assert.That(first.NextBlock).IsNull();
        await Assert.That(last.PreviousBlock).IsNull();
        await Assert.That(last.NextBlock).IsNull();
    }

    /// <summary>Distinguishes siblings at different levels of a nested document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedBlocksUseTheirImmediateOwner()
    {
        Paragraph innerFirst = new();
        Paragraph innerLast = new();
        Section section = new();
        section.Blocks.Add(innerFirst);
        section.Blocks.Add(innerLast);
        Paragraph outer = new();
        FlowDocument document = new();
        document.Blocks.Add(section);
        document.Blocks.Add(outer);

        await Assert.That(section.NextBlock).IsSameReferenceAs(outer);
        await Assert.That(outer.PreviousBlock).IsSameReferenceAs(section);
        await Assert.That(innerFirst.PreviousBlock).IsNull();
        await Assert.That(innerFirst.NextBlock).IsSameReferenceAs(innerLast);
        await Assert.That(innerLast.PreviousBlock).IsSameReferenceAs(innerFirst);
        await Assert.That(innerLast.NextBlock).IsNull();
        document.Blocks.Clear();
        await Assert.That(section.NextBlock).IsNull();
        await Assert.That(innerFirst.NextBlock).IsSameReferenceAs(innerLast);
    }
}
