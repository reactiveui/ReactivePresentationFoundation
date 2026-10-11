// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies collection adapters preserve document ownership and contents.</summary>
public sealed class TextElementCollectionAdapterTests
{
    /// <summary>Generic and nongeneric operations act on the same ordered collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListAdaptersShareContentsAndPublishOwnership()
    {
        Paragraph paragraph = new();
        IList list = paragraph.Inlines;
        Run first = new("first");
        Run second = new("second");
        Run replacement = new("replacement");
        object unrelated = new();
        const int twoItems = 2;

        await Assert.That(list.Add(first)).IsEqualTo(0);
        list.Insert(0, second);
        await Assert.That(((ICollection<Inline>)paragraph.Inlines).Count).IsEqualTo(twoItems);
        await Assert.That(((ICollection<Inline>)paragraph.Inlines).Contains(first)).IsTrue();
        await Assert.That(list.Contains(first)).IsTrue();
        await Assert.That(list.Contains(unrelated)).IsFalse();
        await Assert.That(list.IndexOf(first)).IsEqualTo(1);
        await Assert.That(list.IndexOf(unrelated)).IsEqualTo(-1);
        await Assert.That(ReferenceEquals(list[0], second)).IsTrue();
        await Assert.That(ReferenceEquals(list[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(first.Parent, paragraph)).IsTrue();
        await Assert.That(ReferenceEquals(second.Parent, paragraph)).IsTrue();

        list[0] = replacement;
        await Assert.That(ReferenceEquals(list[0], replacement)).IsTrue();
        await Assert.That(second.Parent).IsNull();
        await Assert.That(ReferenceEquals(replacement.Parent, paragraph)).IsTrue();

        list.Remove(first);
        await Assert.That(first.Parent).IsNull();
        await Assert.That(list.Count).IsEqualTo(1);
        list.RemoveAt(0);
        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(list.Count).IsEqualTo(0);
    }

    /// <summary>Both copying contracts preserve order and honor the destination offset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyAdaptersPreserveOrderAndOffset()
    {
        Paragraph paragraph = new();
        Run first = new("first");
        Run second = new("second");
        paragraph.Inlines.Add(first);
        paragraph.Inlines.Add(second);
        Inline[] typed = new Inline[4];
        object[] untyped = new object[4];

        paragraph.Inlines.CopyTo(typed, 1);
        ((ICollection)paragraph.Inlines).CopyTo(untyped, 1);

        await Assert.That(typed[0]).IsNull();
        await Assert.That(ReferenceEquals(typed[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(typed[2], second)).IsTrue();
        await Assert.That(typed[3]).IsNull();
        await Assert.That(untyped[0]).IsNull();
        await Assert.That(ReferenceEquals(untyped[1], first)).IsTrue();
        await Assert.That(ReferenceEquals(untyped[2], second)).IsTrue();
        await Assert.That(untyped[3]).IsNull();
    }

    /// <summary>Collection metadata and mutations remain independent between owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionsHaveIndependentContentsAndStableSynchronizationRoots()
    {
        Paragraph left = new();
        Paragraph right = new();
        IList leftList = left.Inlines;
        IList rightList = right.Inlines;
        ICollection leftCollection = leftList;
        Run leftItem = new("left");
        Run rightItem = new("right");

        _ = leftList.Add(leftItem);
        _ = rightList.Add(rightItem);
        await Assert.That(leftList.IsReadOnly).IsFalse();
        await Assert.That(leftList.IsFixedSize).IsFalse();
        await Assert.That(left.Inlines.IsReadOnly).IsFalse();
        await Assert.That(leftCollection.IsSynchronized).IsTrue();
        await Assert.That(ReferenceEquals(leftCollection.SyncRoot, leftCollection.SyncRoot)).IsTrue();
        await Assert.That(ReferenceEquals(leftCollection.SyncRoot, ((ICollection)rightList).SyncRoot)).IsFalse();
        await Assert.That(leftList.Contains(rightItem)).IsFalse();
        await Assert.That(rightList.Contains(leftItem)).IsFalse();

        leftList.RemoveAt(0);
        await Assert.That(leftItem.Parent).IsNull();
        await Assert.That(rightList.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(rightItem.Parent, right)).IsTrue();
    }
}
