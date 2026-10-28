// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks native adjacent inline navigation through real collection changes.</summary>
public sealed class InlineSiblingNavigationTests
{
    /// <summary>The first inline's text.</summary>
    private const string FirstText = "first";

    /// <summary>Tracks boundaries, insertion, removal and a move between different inline owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AdjacentInlinesFollowCurrentOwner()
    {
        Run first = new(FirstText);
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

    /// <summary>Follows the anchor after detachment and reparenting while mutations affect its current owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SiblingViewFollowsAnchorAndForwardsMutations()
    {
        const int ThreeItems = 3;
        const int TwoItems = 2;
        Run first = new(FirstText);
        Run anchor = new("anchor");
        Run last = new("last");
        await Assert.That(anchor.SiblingInlines).IsNull();
        Paragraph paragraph = new();
        paragraph.Inlines.Add(first);
        paragraph.Inlines.Add(anchor);
        paragraph.Inlines.Add(last);
        var view = anchor.SiblingInlines;
        await Assert.That(view).IsNotSameReferenceAs(anchor.SiblingInlines);
        await Assert.That(view.Count).IsEqualTo(ThreeItems);
        await Assert.That(view.FirstInline).IsSameReferenceAs(first);
        await Assert.That(view.Remove(first)).IsTrue();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(TwoItems);
        await Assert.That(view.Count).IsEqualTo(TwoItems);
        await Assert.That(paragraph.Inlines.Remove(anchor)).IsTrue();
        await Assert.That(anchor.SiblingInlines).IsNull();
        await Assert.That(view.Count).IsEqualTo(1);
        await Assert.That(view.FirstInline).IsSameReferenceAs(anchor);
        await Assert.That(() => view.Add(new Run("detached"))).Throws<NullReferenceException>();
        await Assert.That(view.Remove(anchor)).IsTrue();
        view.Clear();
        await Assert.That(view.Count).IsEqualTo(1);
        Span span = new();
        span.Inlines.Add(anchor);
        span.Inlines.Add(first);
        await Assert.That(view.Count).IsEqualTo(TwoItems);
        await Assert.That(view.FirstInline).IsSameReferenceAs(anchor);
        await Assert.That(anchor.NextInline).IsSameReferenceAs(first);
        view.Add(new Run("new"));
        await Assert.That(span.Inlines.Count).IsEqualTo(ThreeItems);
    }

    /// <summary>Enumerates and copies a view, then routes insertion and clear to its actual owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SiblingViewEnumeratesAndMutatesCurrentCollection()
    {
        Run anchor = new("anchor");
        Run before = new("before");
        Run after = new("after");
        Paragraph paragraph = new(anchor);
        var view = anchor.SiblingInlines;
        view.InsertBefore(anchor, before);
        view.InsertAfter(anchor, after);
        var copied = new Inline[3];
        view.CopyTo(copied, 0);
        await Assert.That(copied[0]).IsSameReferenceAs(before);
        await Assert.That(copied[1]).IsSameReferenceAs(anchor);
        await Assert.That(copied[2]).IsSameReferenceAs(after);
        using var enumerated = view.GetEnumerator();
        await Assert.That(enumerated.MoveNext()).IsTrue();
        await Assert.That(enumerated.Current).IsSameReferenceAs(before);
        await Assert.That(enumerated.MoveNext()).IsTrue();
        await Assert.That(enumerated.Current).IsSameReferenceAs(anchor);
        await Assert.That(enumerated.MoveNext()).IsTrue();
        await Assert.That(enumerated.Current).IsSameReferenceAs(after);
        await Assert.That(enumerated.MoveNext()).IsFalse();
        view.Clear();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(0);
        await Assert.That(anchor.SiblingInlines).IsNull();
        await Assert.That(view.Count).IsEqualTo(1);
        using var detached = view.GetEnumerator();
        await Assert.That(detached.MoveNext()).IsTrue();
        await Assert.That(detached.Current).IsSameReferenceAs(anchor);
        await Assert.That(detached.MoveNext()).IsFalse();
    }

    /// <summary>Preserves native insertion validation order and exception details.</summary>
    /// <param name="view">Whether insertion uses a sibling view rather than the owner collection.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RelativeInsertionMatchesNativeFailures(bool view)
    {
        const int TwoItems = 2;
        Run first = new(FirstText);
        Run second = new("second");
        Paragraph paragraph = new(first);
        paragraph.Inlines.Add(second);
        var collection = view ? first.SiblingInlines : paragraph.Inlines;
        var beforeNull = await Assert.That(() => collection.InsertBefore(null!, null!)).Throws<ArgumentNullException>();
        var afterNull = await Assert.That(() => collection.InsertAfter(null!, null!)).Throws<ArgumentNullException>();
        var beforeItemNull = await Assert.That(() => collection.InsertBefore(first, null!)).Throws<ArgumentNullException>();
        var afterItemNull = await Assert.That(() => collection.InsertAfter(first, null!)).Throws<ArgumentNullException>();
        await Assert.That(beforeNull!.ParamName).IsEqualTo("nextSibling");
        await Assert.That(afterNull!.ParamName).IsEqualTo("previousSibling");
        await Assert.That(beforeItemNull!.ParamName).IsEqualTo("newItem");
        await Assert.That(afterItemNull!.ParamName).IsEqualTo("newItem");
        await Assert.That(() => collection.InsertBefore(new Run(), new Run())).Throws<InvalidOperationException>();
        await Assert.That(() => collection.InsertAfter(new Run(), new Run())).Throws<InvalidOperationException>();
        var beforeOwned = await Assert.That(() => collection.InsertBefore(first, second)).Throws<ArgumentException>();
        var afterOwned = await Assert.That(() => collection.InsertAfter(first, second)).Throws<ArgumentException>();
        await Assert.That(beforeOwned!.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(afterOwned!.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(beforeOwned.ParamName).IsNull();
        await Assert.That(afterOwned.ParamName).IsNull();
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(TwoItems);
    }
}
