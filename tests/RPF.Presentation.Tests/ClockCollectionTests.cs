// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks clock-view identity, read-only contracts and enumeration distinctions.</summary>
public sealed class ClockCollectionTests
{
    /// <summary>Repeated property reads return distinct views that compare equal by owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerEqualityAndReadOnlyViews()
    {
        ParallelTimeline timeline = new();
        timeline.Children.Add(new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1)));
        var root = timeline.CreateClock();
        try
        {
            var first = root.Children;
            var second = root.Children;
            await Assert.That(ReferenceEquals(first, second)).IsFalse();
            await Assert.That(first == second).IsTrue();
            await Assert.That(first.Equals((object)second)).IsTrue();
            await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
            await Assert.That(first.IsReadOnly).IsTrue();
            await Assert.That(first.Contains(first[0])).IsTrue();
            await Assert.That(() => first.Add(first[0])).Throws<NotSupportedException>();
            await Assert.That(() => first.Remove(first[0])).Throws<NotSupportedException>();
            await Assert.That(first.Clear).Throws<NotSupportedException>();
            await Assert.That(() => first.Contains(null!)).Throws<ArgumentNullException>();
            Clock[] copied = new Clock[1];
            first.CopyTo(copied, 0);
            await Assert.That(ReferenceEquals(copied[0], first[0])).IsTrue();
            using var enumerator = ((IEnumerable<Clock>)first).GetEnumerator();
            await Assert.That(enumerator.MoveNext()).IsTrue();
            await Assert.That(ReferenceEquals(enumerator.Current, first[0])).IsTrue();
            await Assert.That(enumerator.MoveNext()).IsFalse();
            var nongeneric = ((IEnumerable)first).GetEnumerator();
            await Assert.That(nongeneric.MoveNext).Throws<InvalidOperationException>();
        }
        finally
        {
            root.Controller!.Remove();
        }
    }

    /// <summary>Empty groups retain WPF's null-list copy and enumerator behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyViewBehavior()
    {
        var root = new ParallelTimeline().CreateClock();
        try
        {
            var view = root.Children;
            view.CopyTo(null!, -1);
            await Assert.That(view.Count).IsEqualTo(0);
            var enumerator = ((IEnumerable)view).GetEnumerator();
            await Assert.That(enumerator.MoveNext()).IsFalse();
            await Assert.That(() => enumerator.Current).Throws<InvalidOperationException>();
            await Assert.That(enumerator.Reset).Throws<NotImplementedException>();
            await Assert.That(() => view[0]).Throws<ArgumentOutOfRangeException>();
            await Assert.That(ClockCollection.Equals(null, null)).IsTrue();
            await Assert.That(view != root.Children).IsFalse();
        }
        finally
        {
            root.Controller!.Remove();
        }
    }
}
