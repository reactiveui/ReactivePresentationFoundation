// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks native-sized block mutation and occurrence ownership independently of public view integration.</summary>
public sealed partial class CollectionViewLiveSortTreeTests
{
    /// <summary>The large rank/search cohort.</summary>
    private const int SearchCount = 350;

    /// <summary>The multi-level mutation cohort.</summary>
    private const int MutationCount = 700;

    /// <summary>The deterministic mixed-operation count.</summary>
    private const int OperationCount = 5000;

    /// <summary>The repeated-reference cohort.</summary>
    private const int RepeatedCount = 140;

    /// <summary>The completely dirty prefix population.</summary>
    private const int DirtyPrefixCount = 640;

    /// <summary>The beyond-end updated key.</summary>
    private const int UpperKey = 1000;

    /// <summary>The before-start updated key.</summary>
    private const int LowerKey = -100;

    /// <summary>The changed key that crosses several blocks.</summary>
    private const int CrossingKey = 210;

    /// <summary>The second dirty key, deliberately out of order.</summary>
    private const int OtherDirtyKey = -50;

    /// <summary>The rank used to exercise repeated-reference moves.</summary>
    private const int MoveRank = 100;

    /// <summary>The random sequence seed.</summary>
    private const int RandomSeed = 375;

    /// <summary>The number of mutation kinds.</summary>
    private const int MutationKinds = 3;

    /// <summary>The native two-block population.</summary>
    private const int TwoFullBlocks = 128;

    /// <summary>A full block followed by ten occupied slots.</summary>
    private const int PartialSuccessorCount = 74;

    /// <summary>Appending retains native full preceding blocks and assigns every occurrence its current rank.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AppendingRetainsNativeBlockPopulations()
    {
        var tree = new Tree();
        var handles = AppendRows(tree, SearchCount);
        tree.Validate();
        await Assert.That(string.Join(",", tree.BlockSizes())).IsEqualTo("64,64,64,64,64,30");
        await Assert.That(tree.Count).IsEqualTo(handles.Count);
        await Assert.That(Ranks(tree, handles)).IsEqualTo(ExpectedRanks(handles.Count));
    }

    /// <summary>Inserting before either native split boundary divides two full blocks into three.</summary>
    /// <param name="offset">The insertion offset in the first full block.</param>
    /// <param name="populations">The native in-order block populations after insertion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(20, "44,42,43")]
    [Arguments(43, "44,42,43")]
    [Arguments(44, "43,43,43")]
    [Arguments(60, "43,43,43")]
    public async Task InsertingBetweenTwoFullBlocksUsesNativeThirds(int offset, string populations)
    {
        var tree = new Tree();
        var expected = AppendRows(tree, TwoFullBlocks);
        expected.Insert(offset, tree.Insert(offset, new(-1)));
        tree.Validate();
        await Assert.That(string.Join(",", tree.BlockSizes())).IsEqualTo(populations);
        await CheckRanks(tree, expected);
    }

    /// <summary>A partial successor receives the native balancing share for either insertion branch.</summary>
    /// <param name="offset">The insertion offset in a full block.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(20)]
    [Arguments(36)]
    [Arguments(37)]
    [Arguments(60)]
    public async Task FullBlockRedistributesIntoPartialSuccessor(int offset)
    {
        var tree = new Tree();
        var expected = AppendRows(tree, PartialSuccessorCount);
        expected.Insert(offset, tree.Insert(offset, new(-1)));
        tree.Validate();
        await Assert.That(string.Join(",", tree.BlockSizes())).IsEqualTo("37,38");
        await CheckRanks(tree, expected);
    }

    /// <summary>Random edits exercise both rotation directions, substitutions and empty-block deletion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedEditsPreserveRanksAndRedBlackInvariants()
    {
        var tree = new Tree();
        var expected = AppendRows(tree, MutationCount);
        var random = new SequenceGenerator(RandomSeed);
        for (var operation = 0; operation < OperationCount; operation++)
        {
            var choice = random.Next(MutationKinds);
            if (choice == 0 || expected.Count == 0)
            {
                var index = random.Next(expected.Count + 1);
                expected.Insert(index, tree.Insert(index, new(operation)));
            }
            else if (choice == 1)
            {
                var index = random.Next(expected.Count);
                var removed = tree.RemoveAt(index);
                await Assert.That(ReferenceEquals(removed, expected[index])).IsTrue();
                expected.RemoveAt(index);
                await Assert.That(tree.IndexOf(removed)).IsEqualTo(-1);
            }
            else
            {
                var oldIndex = random.Next(expected.Count);
                var newIndex = random.Next(expected.Count);
                var occurrence = expected[oldIndex];
                expected.RemoveAt(oldIndex);
                expected.Insert(newIndex, occurrence);
                tree.Move(oldIndex, newIndex);
            }

            tree.Validate();
            if (operation % MoveRank == 0)
            {
                await CheckRanks(tree, expected);
            }
        }

        while (expected.Count > 0)
        {
            var index = random.Next(expected.Count);
            _ = tree.RemoveAt(index);
            expected.RemoveAt(index);
            tree.Validate();
        }

        await Assert.That(tree.Count).IsEqualTo(0);
        await Assert.That(tree.BlockSizes().Length).IsEqualTo(0);
    }

    /// <summary>Repeated references own independent handles through splits, moves, clearing and foreign lookups.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedReferencesRemainDistinctOccurrences()
    {
        var tree = new Tree();
        var other = new Tree();
        Row row = new(1);
        var handles = AppendRows(tree, RepeatedCount, row);
        var identities = new HashSet<long>();
        foreach (var handle in handles)
        {
            _ = identities.Add(tree.Identity(handle));
        }

        tree.Move(0, MoveRank);
        tree.Validate();
        await Assert.That(tree.IndexOf(handles[0])).IsEqualTo(MoveRank);
        await Assert.That(tree.IndexOf(handles[MoveRank])).IsEqualTo(MoveRank - 1);
        await Assert.That(identities.Count).IsEqualTo(handles.Count);
        await Assert.That(other.IndexOf(handles[0])).IsEqualTo(-1);
        tree.Clear();
        tree.Validate();
        foreach (var handle in handles)
        {
            await Assert.That(tree.IndexOf(handle)).IsEqualTo(-1);
        }

        await Assert.That(tree.Identity(tree.Append(row)) > RepeatedCount).IsTrue();
    }

    /// <summary>Dirty entries do not participate in searches over the native block topology.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirtyPositionSearchIgnoresOtherChangedKeys()
    {
        var tree = new Tree();
        var rows = CreateRows(SearchCount);
        var handles = AppendRows(tree, rows);
        rows[0].Key = CrossingKey;
        rows[1].Key = OtherDirtyKey;
        tree.SetDirty(handles[0], true);
        tree.SetDirty(handles[1], true);
        var position = tree.FindPosition(handles[0]);
        await Assert.That(position.OldIndex).IsEqualTo(0);
        await Assert.That(position.Boundary >= CrossingKey && position.Boundary <= CrossingKey + 1).IsTrue();
        tree.Move(position.OldIndex, position.Boundary - 1);
        tree.SetDirty(handles[0], false);
        tree.Validate();
        var second = tree.FindPosition(handles[1]);
        await Assert.That(second).IsEqualTo((0, 0));
    }

    /// <summary>Completely dirty blocks and subtrees remain searchable without consulting changed keys.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirtyBlocksAreTraversedUntilCleanBoundaryIsFound()
    {
        var tree = new Tree();
        var rows = CreateRows(MutationCount);
        var handles = AppendRows(tree, rows);
        for (var index = 0; index < DirtyPrefixCount; index++)
        {
            tree.SetDirty(handles[index], true);
            rows[index].Key = -1;
        }

        rows[0].Key = UpperKey;
        var position = tree.FindPosition(handles[0]);
        await Assert.That(position).IsEqualTo((0, MutationCount));
        rows[MutationCount - 1].Key = LowerKey;
        tree.SetDirty(handles[MutationCount - 1], true);
        var left = tree.FindPosition(handles[MutationCount - 1]);
        await Assert.That(left.Boundary <= DirtyPrefixCount).IsTrue();
        tree.Validate();
    }

    /// <summary>Rank boundary rejection and detached lookup do not mutate the tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidRanksLeaveTheStructureUnchanged()
    {
        var tree = new Tree();
        await Assert.That(() => tree.Insert(-1, new(1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => tree.RemoveAt(0)).Throws<ArgumentOutOfRangeException>();
        var occurrence = tree.Append(new(1));
        await Assert.That(() => tree.Move(0, 1)).Throws<ArgumentOutOfRangeException>();
        _ = tree.RemoveAt(0);
        await Assert.That(() => tree.FindPosition(occurrence)).Throws<ArgumentException>();
        tree.Validate();
    }

    /// <summary>Compares the entire occurrence sequence and all handle ranks with a simple list oracle.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="expected">The expected.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckRanks(Tree tree, List<object> expected)
    {
        await Assert.That(tree.Count).IsEqualTo(expected.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            await Assert.That(ReferenceEquals(tree.At(index), expected[index])).IsTrue();
            await Assert.That(tree.IndexOf(expected[index])).IsEqualTo(index);
        }
    }

    /// <summary>Creates a deterministic row cohort.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The requested test value.</returns>
    private static Row[] CreateRows(int count)
    {
        var rows = new Row[count];
        for (var index = 0; index < count; index++)
        {
            rows[index] = new(index);
        }

        return rows;
    }

    /// <summary>Appends a fresh row cohort or repeated references.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="count">The count.</param>
    /// <param name="repeated">The repeated.</param>
    /// <returns>The requested test value.</returns>
    private static List<object> AppendRows(Tree tree, int count, Row? repeated = null)
    {
        var handles = new List<object>(count);
        for (var index = 0; index < count; index++)
        {
            handles.Add(tree.Append(repeated ?? new(index)));
        }

        return handles;
    }

    /// <summary>Appends a supplied row cohort.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="rows">The rows.</param>
    /// <returns>The requested test value.</returns>
    private static List<object> AppendRows(Tree tree, Row[] rows)
    {
        var handles = new List<object>(rows.Length);
        foreach (var row in rows)
        {
            handles.Add(tree.Append(row));
        }

        return handles;
    }

    /// <summary>Formats the handle ranks.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="handles">The handles.</param>
    /// <returns>The requested test value.</returns>
    private static string Ranks(Tree tree, List<object> handles)
    {
        var ranks = new List<int>(handles.Count);
        foreach (var handle in handles)
        {
            ranks.Add(tree.IndexOf(handle));
        }

        return string.Join(",", ranks);
    }

    /// <summary>Formats the expected sequential ranks.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The requested test value.</returns>
    private static string ExpectedRanks(int count)
    {
        var ranks = new List<int>(count);
        for (var index = 0; index < count; index++)
        {
            ranks.Add(index);
        }

        return string.Join(",", ranks);
    }

    /// <summary>A deterministic mutation selector with a fixed reproducible sequence.</summary>
    /// <param name="seed">The seed.</param>
    private sealed class SequenceGenerator(int seed)
    {
        /// <summary>The linear congruential multiplier.</summary>
        private const uint Multiplier = 1_664_525;

        /// <summary>The linear congruential increment.</summary>
        private const uint Increment = 1_013_904_223;

        /// <summary>The current deterministic state.</summary>
        private uint _state = (uint)seed;

        /// <summary>Gets the next bounded mutation index.</summary>
        /// <param name="maximum">The maximum.</param>
        /// <returns>The requested test value.</returns>
        internal int Next(int maximum)
        {
            _state = unchecked((_state * Multiplier) + Increment);
            return (int)(_state % (uint)maximum);
        }
    }

    /// <summary>A mutable key used by native dirty-position searches.</summary>
    /// <param name="key">The key.</param>
    private sealed class Row(int key)
    {
        /// <summary>Gets or sets the sort key.</summary>
        internal int Key { get; set; } = key;
    }

    /// <summary>Invokes the internal component without expanding the signed assembly's friend surface.</summary>
    private sealed class Tree
    {
        /// <summary>The implementation type, found in the runtime assembly or a linked-source test harness.</summary>
        private static readonly Type TreeType = typeof(ListCollectionView).Assembly.GetType("System.Windows.Data.CollectionViewLiveSortTree`1")!.MakeGenericType(typeof(Row));

        /// <summary>The instance under test.</summary>
        private readonly object _instance = Activator.CreateInstance(TreeType, true)!;

        /// <summary>Gets the current population.</summary>
        internal int Count => (int)TreeType.GetProperty(nameof(Count), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance)!;

        /// <summary>Appends a value.</summary>
        /// <param name="row">The row.</param>
        /// <returns>The requested test value.</returns>
        internal object Append(Row row) => Call(nameof(Append), row)!;

        /// <summary>Inserts a value.</summary>
        /// <param name="index">The index.</param>
        /// <param name="row">The row.</param>
        /// <returns>The requested test value.</returns>
        internal object Insert(int index, Row row) => Call(nameof(Insert), index, row)!;

        /// <summary>Removes a slot.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The requested test value.</returns>
        internal object RemoveAt(int index) => Call(nameof(RemoveAt), index)!;

        /// <summary>Moves a slot.</summary>
        /// <param name="oldIndex">The oldIndex.</param>
        /// <param name="newIndex">The newIndex.</param>
        internal void Move(int oldIndex, int newIndex) => _ = Call(nameof(Move), oldIndex, newIndex);

        /// <summary>Finds the current occurrence rank.</summary>
        /// <param name="occurrence">The occurrence.</param>
        /// <returns>The requested test value.</returns>
        internal int IndexOf(object occurrence) => (int)Call(nameof(IndexOf), occurrence)!;

        /// <summary>Clears the structure.</summary>
        internal void Clear() => _ = Call(nameof(Clear));

        /// <summary>Validates the complete structure.</summary>
        internal void Validate() => _ = Call("ValidateStructure");

        /// <summary>Gets the in-order block populations.</summary>
        /// <returns>The requested test value.</returns>
        internal int[] BlockSizes() => (int[])Call("GetBlockSizes")!;

        /// <summary>Gets a current occurrence.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The requested test value.</returns>
        internal object At(int index) => TreeType.GetProperty("Item", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_instance, [index])!;

        /// <summary>Gets the value carried by an occurrence at a current rank.</summary>
        /// <param name="index">The current rank.</param>
        /// <returns>The row value.</returns>
        internal Row RowAt(int index)
        {
            var occurrence = At(index);
            return (Row)occurrence.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(occurrence)!;
        }

        /// <summary>Gets an occurrence identity.</summary>
        /// <param name="occurrence">The occurrence.</param>
        /// <returns>The requested test value.</returns>
        internal long Identity(object occurrence) => (long)occurrence.GetType().GetProperty(nameof(Identity), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(occurrence)!;

        /// <summary>Sets an occurrence's dirty status.</summary>
        /// <param name="occurrence">The occurrence.</param>
        /// <param name="value">The value.</param>
        internal void SetDirty(object occurrence, bool value) => occurrence.GetType().GetProperty("IsSortDirty", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(occurrence, value);

        /// <summary>Sorts with the native initial sorting algorithm.</summary>
        internal void Sort() => _ = Call(nameof(Sort), (Comparison<Row>)(static (left, right) => left.Key.CompareTo(right.Key)));

        /// <summary>Restores dense changes and records each native insertion-sort move.</summary>
        /// <returns>The ordered move event descriptions.</returns>
        internal List<string> RestoreDense()
        {
            var moves = new List<string>();
            Action<object, int, int> capture = (handle, oldRank, newRank) => moves.Add($"Move:{oldRank}>{newRank}:r{Identity(handle) - 1:D3}");
            var occurrenceType = TreeType.GetNestedType("Occurrence", BindingFlags.NonPublic)!.MakeGenericType(typeof(Row));
            var callback = (Delegate)typeof(Tree).GetMethod(nameof(CreateMoveDelegate), BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(occurrenceType).Invoke(null, [capture])!;
            _ = Call("RestoreByInsertionSort", (Comparison<Row>)(static (left, right) => left.Key.CompareTo(right.Key)), callback);
            return moves;
        }

        /// <summary>Finds a native insertion boundary.</summary>
        /// <param name="occurrence">The occurrence.</param>
        /// <returns>The current rank and native insertion boundary.</returns>
        internal (int OldIndex, int Boundary) FindPosition(object occurrence)
        {
            object?[] arguments = [occurrence, (Comparison<Row>)(static (left, right) => left.Key.CompareTo(right.Key)), 0, 0];
            _ = Call(nameof(FindPosition), arguments);
            return ((int)arguments[2]!, (int)arguments[3]!);
        }

        /// <summary>Creates an occurrence-typed callback without widening internal assembly visibility.</summary>
        /// <typeparam name="THandle">The internal occurrence type.</typeparam>
        /// <param name="capture">The captured move receiver.</param>
        /// <returns>The exact callback type required by the internal component.</returns>
        private static Delegate CreateMoveDelegate<THandle>(Action<object, int, int> capture) =>
            new Action<THandle, int, int>((handle, oldRank, newRank) => capture(handle!, oldRank, newRank));

        /// <summary>Invokes a method and preserves its actual exception for TUnit assertions.</summary>
        /// <param name="name">The name.</param>
        /// <param name="arguments">The arguments.</param>
        /// <returns>The requested test value.</returns>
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
}
