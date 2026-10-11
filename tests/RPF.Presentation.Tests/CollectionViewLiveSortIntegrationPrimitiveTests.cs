// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime boundary between the native order component and its mutable owner.</summary>
public sealed class CollectionViewLiveSortIntegrationPrimitiveTests
{
    /// <summary>CommitEdit prefix and suffix searches retain native duplicate boundaries across blocks.</summary>
    /// <param name="count">The occurrence population.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(128)]
    [Arguments(350)]
    public async Task BoundedSearchHonorsPrefixSuffixAndEmptyRanges(int count)
    {
        const int EqualPopulation = 3;
        const int BeforeBlock = 63;
        const int BlockSize = 64;
        const int AfterBlock = 65;
        var tree = new Tree();
        for (var index = 0; index < count; index++)
        {
            _ = tree.Append(new(index / EqualPopulation));
        }

        var topology = tree.BlockSizes();
        int[] boundaries = [0, Math.Min(count, 1), Math.Min(count, BeforeBlock), Math.Min(count, BlockSize), Math.Min(count, AfterBlock), count];
        foreach (var low in boundaries)
        {
            foreach (var high in boundaries)
            {
                if (high < low)
                {
                    continue;
                }

                for (var key = -1; key <= count; key++)
                {
                    // CommitEdit searches a suffix only after the value exceeds its first item.
                    if (low > 0 && low < high && key <= low / EqualPopulation)
                    {
                        continue;
                    }

                    var expected = Math.Clamp(key * EqualPopulation, low, high);
                    await Assert.That(tree.FindInsertionIndexInRange(new(key), low, high)).IsEqualTo(expected);
                }
            }
        }

        await Assert.That(tree.BlockSizes()).IsEqualTo(topology);
        await Assert.That(tree.Count).IsEqualTo(count);
        tree.Validate();
    }

    /// <summary>Preserves the native raw finger index when its actual left subtree is pruned.</summary>
    /// <remarks>
    /// Native RBNode.BoundedSearch returns Index=left here, omitting LeftSize even though the
    /// node retains its left subtree. CommitEdit avoids this case through its neighbor check.
    /// Native net10/net11 receipts: C:/Temp/rpf-bounded403-native/results10 and results11.
    /// </remarks>
    /// <param name="count">The occurrence population.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(65)]
    [Arguments(128)]
    [Arguments(350)]
    public async Task NativeBoundedSearchRetainsPrunedLeftSubtreeFingerIndex(int count)
    {
        const int FirstAllowedRank = 64;
        const int EqualPopulation = 3;
        var tree = new Tree();
        for (var index = 0; index < count; index++)
        {
            _ = tree.Append(new(index / EqualPopulation));
        }

        var boundary = tree.FindInsertionIndexInRange(new(-1), FirstAllowedRank, count);
        await Assert.That(boundary).IsEqualTo(0);
        tree.Validate();
    }

    /// <summary>A CommitEdit search excludes the edited slot and every unrelated out-of-range value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundedSearchNeverComparesOutsideItsRange()
    {
        const int Count = 350;
        const int Low = 65;
        const int High = 129;
        const int SoughtKey = 100;
        var tree = new Tree();
        for (var index = 0; index < Count; index++)
        {
            _ = tree.Append(new(index));
        }

        var comparedKeys = new List<int>();
        var boundary = tree.FindInsertionIndexInRange(new(SoughtKey), Low, High, (left, right) =>
        {
            comparedKeys.Add(right.Key);
            return Compare(left, right);
        });
        await Assert.That(boundary).IsEqualTo(SoughtKey);
        await Assert.That(comparedKeys.Count > 0).IsTrue();
        await Assert.That(comparedKeys.TrueForAll(static key => key is >= Low and < High)).IsTrue();
    }

    /// <summary>Invalid ranges are rejected before the native search examines a slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundedSearchRejectsInvalidRanges()
    {
        const int InvalidLow = 2;
        const int InvalidHigh = 4;
        var tree = CreateDescendingTree();
        await Assert.That(() => tree.FindInsertionIndexInRange(new(1), -1, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => tree.FindInsertionIndexInRange(new(1), InvalidLow, 1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => tree.FindInsertionIndexInRange(new(1), 0, InvalidHigh)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Insertion uses native endpoint/equality searches without attaching its probe.</summary>
    /// <param name="count">The occurrence population, crossing native block boundaries.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(64)]
    [Arguments(128)]
    [Arguments(350)]
    public async Task NewOccurrenceBoundariesPreserveTopologyAndIdentity(int count)
    {
        const int EqualPopulation = 3;
        var tree = new Tree();
        for (var index = 0; index < count; index++)
        {
            _ = tree.Append(new(index / EqualPopulation));
        }

        var before = tree.BlockSizes();
        for (var key = -1; key <= count; key++)
        {
            var expected = Math.Clamp(key * EqualPopulation, 0, count);
            await Assert.That(tree.FindInsertionIndex(new(key))).IsEqualTo(expected);
        }

        await Assert.That(tree.Count).IsEqualTo(count);
        await Assert.That(tree.BlockSizes()).IsEqualTo(before);
        var appended = tree.Append(new(count));
        await Assert.That(tree.Identity(appended)).IsEqualTo(count + 1L);
        tree.Validate();
    }

    /// <summary>A comparer can rebuild the source without leaving a finger pointing into detached blocks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DensePassStopsImmediatelyAfterComparerInvalidatesSource()
    {
        var tree = CreateDescendingTree();
        var current = true;
        var comparisons = 0;
        var moves = 0;
        var completed = tree.Restore(
            (left, right) =>
            {
                comparisons++;
                tree.Clear();
                current = false;
                return left.Key.CompareTo(right.Key);
            },
            () => current,
            (_, _, _) => moves++);

        await Assert.That(completed).IsFalse();
        await Assert.That(comparisons).IsEqualTo(1);
        await Assert.That(moves).IsEqualTo(0);
        await Assert.That(tree.Count).IsEqualTo(0);
        tree.Validate();
    }

    /// <summary>A move callback can rebuild the source before the pass advances its native finger.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DensePassStopsImmediatelyAfterMoveInvalidatesSource()
    {
        var tree = CreateDescendingTree();
        var current = true;
        var moves = new List<string>();
        var completed = tree.Restore(Compare, () => current, (_, oldIndex, newIndex) =>
        {
            moves.Add($"{oldIndex}>{newIndex}");
            tree.Clear();
            current = false;
        });

        await Assert.That(completed).IsFalse();
        await Assert.That(string.Join(",", moves)).IsEqualTo("1>0");
        await Assert.That(tree.Count).IsEqualTo(0);
        tree.Validate();
    }

    /// <summary>Configuration invalidation stops the pass with the first completed native move retained.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DensePassRetainsCompletedMoveWhenConfigurationChanges()
    {
        var tree = CreateDescendingTree();
        var current = true;
        var moves = 0;
        var completed = tree.Restore(Compare, () => current, (_, _, _) =>
        {
            moves++;
            current = false;
        });

        await Assert.That(completed).IsFalse();
        await Assert.That(moves).IsEqualTo(1);
        await Assert.That(tree.Order()).IsEqualTo("2,3,1");
        tree.Validate();
    }

    /// <summary>A stale owner is rejected even before an empty pass can report completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitiallyStalePassDoesNotCompareOrPublish()
    {
        var tree = new Tree();
        var calls = 0;
        var completed = tree.Restore((_, _) => ++calls, static () => false, (_, _, _) => calls++);
        await Assert.That(completed).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Application failures preserve their original exception object, including after invalidation.</summary>
    /// <param name="stage">The callback that throws.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("comparison")]
    [Arguments("generation")]
    [Arguments("move")]
    public async Task DensePassPreservesApplicationExceptionIdentity(string stage)
    {
        var tree = CreateDescendingTree();
        var expected = new InvalidOperationException(stage);
        var current = true;
        Exception? actual = null;
        try
        {
            _ = tree.Restore(
                (left, right) =>
                {
                    if (stage == "comparison")
                    {
                        current = false;
                        throw expected;
                    }

                    return Compare(left, right);
                },
                () => stage == "generation" ? throw expected : current,
                (_, _, _) =>
                {
                    current = false;
                    throw expected;
                });
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }

        await Assert.That(ReferenceEquals(actual, expected)).IsTrue();
        tree.Validate();
    }

    /// <summary>An uninterrupted native dense pass restores all positions and reports ordered moves.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrentDensePassPreservesNativeMoveSequence()
    {
        var tree = CreateDescendingTree();
        var moves = new List<string>();
        var completed = tree.Restore(Compare, static () => true, (_, oldIndex, newIndex) => moves.Add($"{oldIndex}>{newIndex}"));
        await Assert.That(completed).IsTrue();
        await Assert.That(string.Join(",", moves)).IsEqualTo("1>0,2>0");
        await Assert.That(tree.Order()).IsEqualTo("1,2,3");
        tree.Validate();
    }

    /// <summary>Creates a small dirty sequence that requires two native dense moves.</summary>
    /// <returns>The component.</returns>
    private static Tree CreateDescendingTree()
    {
        const int highestKey = 3;
        const int middleKey = 2;
        var tree = new Tree();
        _ = tree.Append(new(highestKey));
        _ = tree.Append(new(middleKey));
        _ = tree.Append(new(1));
        return tree;
    }

    /// <summary>Compares mutable-owner values.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <returns>The key comparison.</returns>
    private static int Compare(Row left, Row right) => left.Key.CompareTo(right.Key);

    /// <summary>Accesses the component without widening the signed assembly's friend surface.</summary>
    private sealed class Tree
    {
        /// <summary>The closed implementation type.</summary>
        private static readonly Type TreeType = typeof(ListCollectionView).Assembly.GetType("System.Windows.Data.CollectionViewLiveSortTree`1")!.MakeGenericType(typeof(Row));

        /// <summary>The component under test.</summary>
        private readonly object _instance = Activator.CreateInstance(TreeType, true)!;

        /// <summary>Gets the current population.</summary>
        internal int Count => (int)TreeType.GetProperty(nameof(Count), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance)!;

        /// <summary>Appends an occurrence.</summary>
        /// <param name="row">The payload.</param>
        /// <returns>The occurrence handle.</returns>
        internal object Append(Row row) => Call(nameof(Append), row)!;

        /// <summary>Gets the native new-occurrence boundary.</summary>
        /// <param name="row">The prospective payload.</param>
        /// <returns>The insertion rank.</returns>
        internal int FindInsertionIndex(Row row) => (int)Call(nameof(FindInsertionIndex), row, (Comparison<Row>)Compare)!;

        /// <summary>Gets a native boundary confined to a half-open rank range.</summary>
        /// <param name="row">The prospective payload.</param>
        /// <param name="low">The first rank.</param>
        /// <param name="high">The exclusive last rank.</param>
        /// <param name="comparison">The optional comparison spy.</param>
        /// <returns>The native boundary.</returns>
        internal int FindInsertionIndexInRange(Row row, int low, int high, Comparison<Row>? comparison = null) =>
            (int)Call(nameof(FindInsertionIndexInRange), row, low, high, comparison ?? Compare)!;

        /// <summary>Gets an occurrence identity.</summary>
        /// <param name="occurrence">The handle.</param>
        /// <returns>The identity.</returns>
        internal long Identity(object occurrence) => (long)occurrence.GetType().GetProperty(nameof(Identity), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(occurrence)!;

        /// <summary>Clears attached handles and blocks.</summary>
        internal void Clear() => _ = Call(nameof(Clear));

        /// <summary>Checks block and occurrence ownership.</summary>
        internal void Validate() => _ = Call("ValidateStructure");

        /// <summary>Formats the block populations.</summary>
        /// <returns>The population receipt.</returns>
        internal string BlockSizes() => string.Join(",", (int[])Call("GetBlockSizes")!);

        /// <summary>Formats the current keys.</summary>
        /// <returns>The occurrence order.</returns>
        internal string Order()
        {
            var keys = new List<int>();
            for (var index = 0; index < Count; index++)
            {
                var handle = TreeType.GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance, [index])!;
                keys.Add(((Row)handle.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(handle)!).Key);
            }

            return string.Join(",", keys);
        }

        /// <summary>Runs the generation-aware dense restoration entry point.</summary>
        /// <param name="comparison">The key comparison.</param>
        /// <param name="isCurrent">The generation predicate.</param>
        /// <param name="capture">The move receiver.</param>
        /// <returns>Whether the pass completed.</returns>
        internal bool Restore(Comparison<Row> comparison, Func<bool> isCurrent, Action<object, int, int> capture)
        {
            var occurrenceType = TreeType.GetNestedType("Occurrence", BindingFlags.NonPublic)!.MakeGenericType(typeof(Row));
            var callback = (Delegate)typeof(Tree).GetMethod(nameof(CreateMoveDelegate), BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(occurrenceType).Invoke(null, [capture])!;
            return (bool)Call("TryRestoreByInsertionSort", comparison, isCurrent, callback)!;
        }

        /// <summary>Creates the internal occurrence callback type.</summary>
        /// <typeparam name="THandle">The occurrence type.</typeparam>
        /// <param name="capture">The public capture.</param>
        /// <returns>The correctly typed callback.</returns>
        private static Delegate CreateMoveDelegate<THandle>(Action<object, int, int> capture) =>
            new Action<THandle, int, int>((handle, oldRank, newRank) => capture(handle!, oldRank, newRank));

        /// <summary>Calls an internal entry point while preserving application exception identity.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="arguments">The call arguments.</param>
        /// <returns>The method result.</returns>
        private object? Call(string name, params object?[] arguments)
        {
            try
            {
                return TreeType.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_instance, arguments);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
        }
    }

    /// <summary>An occurrence payload.</summary>
    /// <param name="Key">The sorting key.</param>
    private sealed record Row(int Key);
}
