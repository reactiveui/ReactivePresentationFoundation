// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies native currency callback reentrancy and exception recovery.</summary>
[NotInParallel]
public sealed class CollectionViewCurrencyReentrancyTests
{
    /// <summary>Names the current item after the outer navigation.</summary>
    private const string SecondName = "second";

    /// <summary>Identifies the nested navigation target.</summary>
    private const int ThirdPosition = 2;

    /// <summary>Supplies immutable membership for the base view cases.</summary>
    private static readonly string[] Items = ["first", SecondName, "third"];

    /// <summary>Current-changed callbacks cannot move currency or publish a nested changing event.</summary>
    /// <param name="useListView">Whether to exercise the composed list view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentChangedCancelsNestedMove(bool useListView)
    {
        var view = CreateView(useListView);
        var changing = 0;
        var changed = 0;
        var nestedResult = false;
        view.CurrentChanging += (_, _) => changing++;
        view.CurrentChanged += (_, _) =>
        {
            changed++;
            if (changed != 1)
            {
                return;
            }

            nestedResult = view.MoveCurrentToPosition(ThirdPosition);
        };

        var result = view.MoveCurrentToPosition(1);

        await Assert.That(result).IsTrue();
        await Assert.That(nestedResult).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(view.CurrentItem).IsEqualTo(SecondName);
        await Assert.That(changing).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(1);
    }

    /// <summary>A throwing changed handler releases the monitor before the next navigation.</summary>
    /// <param name="useListView">Whether to exercise the composed list view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingCurrentChangedReleasesMonitor(bool useListView)
    {
        var view = CreateView(useListView);
        EventHandler throwing = static (_, _) => throw new InvalidOperationException("handler failure");
        view.CurrentChanged += throwing;

        await Assert.That(() => view.MoveCurrentToPosition(1)).Throws<InvalidOperationException>();
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        view.CurrentChanged -= throwing;

        var changing = 0;
        var changed = 0;
        view.CurrentChanging += (_, _) => changing++;
        view.CurrentChanged += (_, _) => changed++;
        await Assert.That(view.MoveCurrentToPosition(ThirdPosition)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(ThirdPosition);
        await Assert.That(changing).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(1);
    }

    /// <summary>Current-changing callbacks may perform a nested move before the outer move completes.</summary>
    /// <param name="useListView">Whether to exercise the composed list view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentChangingAllowsNestedMove(bool useListView)
    {
        var view = CreateView(useListView);
        var entered = false;
        var nestedResult = false;
        var nestedPosition = -1;
        var changedPositions = new List<int>();
        view.CurrentChanging += (_, _) =>
        {
            if (entered)
            {
                return;
            }

            entered = true;
            nestedResult = view.MoveCurrentToPosition(ThirdPosition);
            nestedPosition = view.CurrentPosition;
        };
        view.CurrentChanged += (_, _) => changedPositions.Add(view.CurrentPosition);

        await Assert.That(view.MoveCurrentToPosition(1)).IsTrue();
        await Assert.That(nestedResult).IsTrue();
        await Assert.That(nestedPosition).IsEqualTo(ThirdPosition);
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(string.Join(",", changedPositions)).IsEqualTo("2,1");
    }

    /// <summary>Creates one native-compatible base or list currency view.</summary>
    /// <param name="useListView">Whether to create a list view.</param>
    /// <returns>The initialized view.</returns>
    private static CollectionView CreateView(bool useListView) => useListView
        ? new ListCollectionView(new ArrayList { "first", SecondName, "third" })
        : new CollectionView(Items);
}
