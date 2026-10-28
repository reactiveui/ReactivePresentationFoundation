// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native adjacent inline navigation through real collection changes.</summary>
public sealed class InlineSiblingNavigationTests
{
    /// <summary>Tracks boundaries, insertion, removal and a move between different inline owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdjacentInlinesFollowCurrentOwner()
    {
        Run first = new("first");
        Run middle = new("middle");
        Run last = new("last");
        await Assert.That(middle.NextInline).IsNull();
        await Assert.That(middle.PreviousInline).IsNull();
        Paragraph paragraph = new();
        paragraph.Inlines.Add(first);
        paragraph.Inlines.Add(middle);
        paragraph.Inlines.Add(last);
        await Assert.That(first.PreviousInline).IsNull();
        await Assert.That(last.NextInline).IsNull();
        await Assert.That(middle.PreviousInline).IsSameReferenceAs(first);
        await Assert.That(middle.NextInline).IsSameReferenceAs(last);
        _ = paragraph.Inlines.Remove(middle);
        await Assert.That(middle.NextInline).IsNull();
        await Assert.That(middle.PreviousInline).IsNull();
        await Assert.That(first.NextInline).IsSameReferenceAs(last);
        Span span = new();
        span.Inlines.Add(middle);
        _ = paragraph.Inlines.Remove(first);
        span.Inlines.Add(first);
        await Assert.That(middle.NextInline).IsSameReferenceAs(first);
        await Assert.That(first.PreviousInline).IsSameReferenceAs(middle);
        _ = span.Inlines.Remove(middle);
        TextBlock block = new();
        block.Inlines.Add(middle);
        _ = span.Inlines.Remove(first);
        block.Inlines.Add(first);
        await Assert.That(middle.NextInline).IsSameReferenceAs(first);
        await Assert.That(first.PreviousInline).IsSameReferenceAs(middle);
    }
}
