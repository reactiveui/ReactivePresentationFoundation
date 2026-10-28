// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks fresh inline collection views share their owner document.</summary>
public sealed class TextBlockFreshInlineViewTests
{
    /// <summary>The number of runs after two additions.</summary>
    private const int PairCount = 2;

    /// <summary>Each getter returns a distinct view with a shared owner synchronization root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterReturnsDistinctViewsWithSharedStorageAndSyncRoot()
    {
        var result = await OnSta(static () =>
        {
            var owner = new TextBlock { Text = "original" };
            var first = owner.Inlines;
            var second = owner.Inlines;
            var otherOwner = new TextBlock();
            var firstCollection = (ICollection)first;
            var secondCollection = (ICollection)second;
            return (Distinct: !ReferenceEquals(first, second), Equal: first.Equals(second),
                SameRoot: ReferenceEquals(firstCollection.SyncRoot, secondCollection.SyncRoot),
                DifferentOwnerRoot: !ReferenceEquals(firstCollection.SyncRoot, ((ICollection)otherOwner.Inlines).SyncRoot),
                Synchronized: firstCollection.IsSynchronized && secondCollection.IsSynchronized,
                SameItem: ReferenceEquals(first.FirstInline, second.FirstInline),
                FirstCount: first.Count, SecondCount: second.Count);
        });
        await Assert.That(result.Distinct).IsTrue();
        await Assert.That(result.Equal).IsFalse();
        await Assert.That(result.SameRoot).IsTrue();
        await Assert.That(result.DifferentOwnerRoot).IsTrue();
        await Assert.That(result.Synchronized).IsTrue();
        await Assert.That(result.SameItem).IsTrue();
        await Assert.That(result.FirstCount).IsEqualTo(1);
        await Assert.That(result.SecondCount).IsEqualTo(1);
    }

    /// <summary>Each view immediately observes additions, removals and clearing through the other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationsThroughEitherViewAreVisibleThroughTheOther()
    {
        var result = await OnSta(static () =>
        {
            var owner = new TextBlock();
            var first = owner.Inlines;
            var second = owner.Inlines;
            var a = new Run("A");
            var b = new Run("B");
            first.Add(a);
            bool firstAddVisible = second.Count == 1 && ReferenceEquals(second.FirstInline, a);
            second.Add(b);
            bool secondAddVisible = first.Count == PairCount && ReferenceEquals(first.LastInline, b);
            bool removed = first.Remove(a);
            bool removalVisible = second.Count == 1 && ReferenceEquals(second.FirstInline, b) && a.Parent is null;
            second.Clear();
            bool clearVisible = first.Count == 0 && first.FirstInline is null && b.Parent is null;
            return (firstAddVisible, secondAddVisible, removed, removalVisible, clearVisible);
        });
        await Assert.That(result.firstAddVisible).IsTrue();
        await Assert.That(result.secondAddVisible).IsTrue();
        await Assert.That(result.removed).IsTrue();
        await Assert.That(result.removalVisible).IsTrue();
        await Assert.That(result.clearVisible).IsTrue();
    }

    /// <summary>Existing views follow replacement of the owner text and later edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExistingViewsTrackTextReplacementAndSubsequentChanges()
    {
        var result = await OnSta(static () =>
        {
            var owner = new TextBlock { Text = "before" };
            var first = owner.Inlines;
            var second = owner.Inlines;
            var old = first.FirstInline;
            owner.Text = "after";
            var replacement = first.FirstInline as Run;
            bool replaced = first.Count == 1 && second.Count == 1 && replacement?.Text == "after"
                && ReferenceEquals(replacement, second.FirstInline) && !ReferenceEquals(old, replacement)
                && old?.Parent is null;
            var extra = new Run("extra");
            second.Add(extra);
            bool sharedAfterReplacement = first.Count == PairCount && ReferenceEquals(first.LastInline, extra);
            owner.Text = string.Empty;
            bool emptyReplacement = first.Count == 0 && second.Count == 0 && extra.Parent is null;
            return (replaced, sharedAfterReplacement, emptyReplacement);
        });
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.sharedAfterReplacement).IsTrue();
        await Assert.That(result.emptyReplacement).IsTrue();
    }

    /// <summary>Adding through another view invalidates an active enumerator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationThroughAnotherViewInvalidatesEnumerator()
    {
        var result = await OnSta(static () =>
        {
            var owner = new TextBlock { Text = "start" };
            var first = owner.Inlines;
            var second = owner.Inlines;
            var enumerator = first.GetEnumerator();
            bool started = enumerator.MoveNext();
            second.Add(new Run("next"));
            Type? error = null;
            try
            {
                _ = enumerator.MoveNext();
            }
            catch (InvalidOperationException exception)
            {
                error = exception.GetType();
            }

            return (started, error);
        });
        await Assert.That(result.started).IsTrue();
        await Assert.That(result.error).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>Removal and text replacement invalidate active enumerators.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalAndTextReplacementInvalidateExistingEnumerators()
    {
        var result = await OnSta(static () =>
        {
            var owner = new TextBlock { Text = "start" };
            var first = owner.Inlines;
            var second = owner.Inlines;
            var removeEnumerator = first.GetEnumerator();
            _ = removeEnumerator.MoveNext();
            _ = second.Remove(second.FirstInline!);
            Type? removeError = null;
            try
            {
                _ = removeEnumerator.MoveNext();
            }
            catch (InvalidOperationException exception)
            {
                removeError = exception.GetType();
            }

            first.Add(new Run("again"));
            var textEnumerator = first.GetEnumerator();
            _ = textEnumerator.MoveNext();
            owner.Text = "replacement";
            Type? textError = null;
            try
            {
                _ = textEnumerator.MoveNext();
            }
            catch (InvalidOperationException exception)
            {
                textError = exception.GetType();
            }

            return (removeError, textError);
        });
        await Assert.That(result.removeError).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result.textError).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>Executes the scenario on an STA thread when available.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The scenario to execute.</param>
    /// <returns>A task representing the scenario.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }
}
