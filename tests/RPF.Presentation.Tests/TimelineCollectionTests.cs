// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks timeline collection interfaces, enumerators and Freezable ownership.</summary>
public sealed class TimelineCollectionTests
{
    /// <summary>Typed and untyped mutation preserve distinct null contracts and fail-fast enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationAndEnumeration()
    {
        DoubleAnimation child = new();
        TimelineCollection collection = new([child]);
        await Assert.That(() => collection.Add(null!)).Throws<ArgumentException>();
        IList untyped = collection;
        await Assert.That(() => untyped.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => untyped.Add("invalid")).Throws<ArgumentException>();
        var enumerator = collection.GetEnumerator();
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(enumerator.Current, child)).IsTrue();
        collection[0] = child;
        await Assert.That(enumerator.MoveNext).Throws<InvalidOperationException>();
        enumerator = collection.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
        enumerator.Reset();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(collection.Remove(new DoubleAnimation())).IsFalse();
        Timeline[] copied = new Timeline[1];
        collection.CopyTo(copied, 0);
        await Assert.That(ReferenceEquals(copied[0], child)).IsTrue();
    }

    /// <summary>Copies own independent mutable children and frozen copies can share frozen resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GraphCopiesAndFreezing()
    {
        DoubleAnimation child = new() { To = 1 };
        TimelineCollection collection = new([child]);
        var clone = collection.Clone();
        var current = collection.CloneCurrentValue();
        child.To = 0;
        await Assert.That(((DoubleAnimation)clone[0]).To).IsEqualTo(1D);
        await Assert.That(((DoubleAnimation)current[0]).To).IsEqualTo(1D);
        child.Freeze();
        var frozen = (TimelineCollection)collection.GetCurrentValueAsFrozen();
        await Assert.That(ReferenceEquals(frozen[0], child)).IsTrue();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(() => frozen.Add(new DoubleAnimation())).Throws<InvalidOperationException>();
        await Assert.That(((IList)frozen).IsReadOnly).IsTrue();
        await Assert.That(((ICollection)frozen).IsSynchronized).IsTrue();
    }

    /// <summary>Duplicate references retain child notifications until the last owning entry is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateChildOwnership()
    {
        DoubleAnimation child = new();
        TimelineCollection collection = new([child, child]);
        var notifications = 0;
        collection.Changed += (_, _) => notifications++;
        _ = collection.Remove(child);
        notifications = 0;
        child.To = 1;
        await Assert.That(notifications > 0).IsTrue();
        _ = collection.Remove(child);
        notifications = 0;
        child.To = 0;
        await Assert.That(notifications).IsEqualTo(0);
    }
}
