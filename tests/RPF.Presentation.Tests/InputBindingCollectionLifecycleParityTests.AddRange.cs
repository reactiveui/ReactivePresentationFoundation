// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks incremental range addition and its source enumerator lifecycle.</summary>
public sealed partial class InputBindingCollectionLifecycleParityTests
{
    /// <summary>The count used for two source values or registrations.</summary>
    private const int PairCount = 2;

    /// <summary>The count after self-addition preserves one duplicate.</summary>
    private const int SelfAddCount = 3;

    /// <summary>A zero-count source is never enumerated and leaves storage unallocated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyRangeUsesCountWithoutRequestingEnumerator()
    {
        var source = new RangeSource(0, [new KeyBinding()]);
        var collection = new InputBindingCollection();
        collection.AddRange(source);
        collection.RemoveAt(-1);
        collection.CopyTo(null!, -1);
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(source.EnumeratorRequests).IsEqualTo(0);
        await Assert.That(source.CountReads).IsEqualTo(1);
    }

    /// <summary>Positive source counts allocate before enumeration, even when the source yields no elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PositiveCountEmptyRangeAllocatesAndDoesNotDisposeSourceEnumerator()
    {
        var source = new RangeSource(1, []);
        var collection = new InputBindingCollection();
        var before = collection.GetEnumerator();
        collection.AddRange(source);
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(source.EnumeratorRequests).IsEqualTo(1);
        await Assert.That(source.CountReads).IsEqualTo(PairCount);
        await Assert.That(source.EnumeratorDisposals).IsEqualTo(0);
        await Assert.That(before.MoveNext()).IsFalse();
        await Assert.That(() => collection.RemoveAt(0)).Throws<ArgumentOutOfRangeException>();
        var allocated = collection.GetEnumerator();
        collection.Insert(0, new KeyBinding());
        await Assert.That(() => allocated.MoveNext()).Throws<InvalidOperationException>();
        await Assert.That(collection.Count).IsEqualTo(1);
    }

    /// <summary>Count controls allocation only; enumeration can append more items and is never disposed.</summary>
    /// <param name="alreadyAllocated">Whether storage exists before the range operation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SuccessfulRangeEnumeratesBeyondReportedCountWithoutDisposal(bool alreadyAllocated)
    {
        var first = new KeyBinding();
        var second = new KeyBinding();
        var collection = new InputBindingCollection();
        if (alreadyAllocated)
        {
            _ = collection.Add(first);
            collection.Remove(first);
        }

        var source = new RangeSource(1, [first, second]);
        collection.AddRange(source);
        await Assert.That(collection.Count).IsEqualTo(PairCount);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
        await Assert.That(collection[1]).IsSameReferenceAs(second);
        await Assert.That(source.CountReads).IsEqualTo(alreadyAllocated ? 1 : PairCount);
        await Assert.That(source.EnumeratorDisposals).IsEqualTo(0);
    }

    /// <summary>Invalid values keep the successful prefix and do not dispose the source enumerator.</summary>
    /// <param name="invalidFirst">Whether failure occurs before the first addition.</param>
    /// <param name="nullValue">Whether the invalid item is null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task FailedRangeRetainsSuccessfulPrefixAndAllocatedState(bool invalidFirst, bool nullValue)
    {
        var binding = new KeyBinding();
        object? invalid = nullValue ? null : new object();
        var source = new RangeSource(PairCount, invalidFirst ? [invalid, binding] : [binding, invalid]);
        var collection = new InputBindingCollection();
        await Assert.That(() => collection.AddRange(source)).Throws<NotSupportedException>();
        await Assert.That(collection.Count).IsEqualTo(invalidFirst ? 0 : 1);
        await Assert.That(source.EnumeratorDisposals).IsEqualTo(0);
        await Assert.That(() => collection.CopyTo(null!, -1)).Throws<ArgumentNullException>();
        if (!invalidFirst)
        {
            await Assert.That(collection[0]).IsSameReferenceAs(binding);
        }

        collection.Insert(collection.Count, binding);
        await Assert.That(collection.Count).IsEqualTo(invalidFirst ? 1 : PairCount);
    }

    /// <summary>Failure while obtaining the enumerator still leaves the collection allocated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorAcquisitionFailureRetainsAllocation()
    {
        var source = new RangeSource(1, []) { FailGetEnumerator = true };
        var collection = new InputBindingCollection();
        await Assert.That(() => collection.AddRange(source)).Throws<InvalidOperationException>();
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(source.EnumeratorDisposals).IsEqualTo(0);
        await Assert.That(() => collection.RemoveAt(0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>MoveNext failures propagate after preserving already added registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratorFailurePreservesEarlierAdditionsAndDoesNotDispose()
    {
        var binding = new KeyBinding();
        var source = new RangeSource(PairCount, [binding]) { FailAfterItems = true };
        var collection = new InputBindingCollection();
        await Assert.That(() => collection.AddRange(source)).Throws<InvalidOperationException>();
        await Assert.That(collection.Count).IsEqualTo(1);
        await Assert.That(collection[0]).IsSameReferenceAs(binding);
        await Assert.That(source.EnumeratorDisposals).IsEqualTo(0);
    }

    /// <summary>Adding a collection to itself appends its first binding before detecting enumerator invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelfAddRangeAppendsOneBindingThenFailsEnumeration()
    {
        var first = new KeyBinding();
        var second = new KeyBinding();
        var collection = new InputBindingCollection(new[] { first, second });
        await Assert.That(() => collection.AddRange(collection)).Throws<InvalidOperationException>();
        await Assert.That(collection.Count).IsEqualTo(SelfAddCount);
        await Assert.That(collection[0]).IsSameReferenceAs(first);
        await Assert.That(collection[1]).IsSameReferenceAs(second);
        await Assert.That(collection[2]).IsSameReferenceAs(first);
        collection.Clear();
        var empty = collection.GetEnumerator();
        collection.AddRange(collection);
        _ = collection.Add(first);
        await Assert.That(empty.MoveNext()).IsFalse();
    }

    /// <summary>Null ranges fail before allocating storage or invalidating an existing enumerator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullRangeUsesCollectionParameterAndLeavesStorageUntouched()
    {
        var collection = new InputBindingCollection();
        var failure = await Assert.That(() => collection.AddRange(null!)).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("collection");
        collection.RemoveAt(-1);
        var binding = new KeyBinding();
        _ = collection.Add(binding);
        var enumerator = collection.GetEnumerator();
        await Assert.That(() => collection.AddRange(null!)).Throws<ArgumentNullException>();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(binding);
    }

    /// <summary>Current callbacks run before the range chooses the destination list.</summary>
    /// <param name="reallocate">Whether Current adds a new registration after clearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceCurrentMutationUsesTheCurrentBackingList(bool reallocate)
    {
        var collection = new InputBindingCollection();
        var binding = new KeyBinding();
        var replacement = new KeyBinding();
        var source = new RangeSource(1, [binding])
        {
            OnCurrent = () =>
            {
                collection.Clear();
                if (!reallocate)
                {
                    return;
                }

                _ = collection.Add(replacement);
            },
        };

        if (reallocate)
        {
            collection.AddRange(source);
            await Assert.That(collection.Count).IsEqualTo(PairCount);
            await Assert.That(collection[0]).IsSameReferenceAs(replacement);
            await Assert.That(collection[1]).IsSameReferenceAs(binding);
        }
        else
        {
            await Assert.That(() => collection.AddRange(source)).Throws<NullReferenceException>();
            await Assert.That(collection.Count).IsEqualTo(0);
            collection.RemoveAt(-1);
        }
    }

    /// <summary>Exposes source count and iterator interactions without assuming they agree.</summary>
    /// <param name="reportedCount">The source count.</param>
    /// <param name="items">The enumerated source items.</param>
    private sealed class RangeSource(int reportedCount, object?[] items) : ICollection
    {
        /// <summary>Gets the number of count reads.</summary>
        public int CountReads { get; private set; }

        /// <summary>Gets the number of requested enumerators.</summary>
        public int EnumeratorRequests { get; private set; }

        /// <summary>Gets the number of disposed enumerators.</summary>
        public int EnumeratorDisposals { get; private set; }

        /// <summary>Gets a value indicating whether acquiring the iterator fails.</summary>
        public bool FailGetEnumerator { get; init; }

        /// <summary>Gets a value indicating whether advancing beyond the final item fails.</summary>
        public bool FailAfterItems { get; init; }

        /// <summary>Gets the callback run when Current is read.</summary>
        public Action? OnCurrent { get; init; }

        /// <inheritdoc/>
        public int Count
        {
            get
            {
                CountReads++;
                return reportedCount;
            }
        }

        /// <inheritdoc/>
        public bool IsSynchronized => false;

        /// <inheritdoc/>
        public object SyncRoot => this;

        /// <inheritdoc/>
        public void CopyTo(Array array, int index) => items.CopyTo(array, index);

        /// <inheritdoc/>
        public IEnumerator GetEnumerator()
        {
            EnumeratorRequests++;
            return FailGetEnumerator ? throw new InvalidOperationException("Iterator acquisition failed.") : new RangeEnumerator(this, items);
        }

        /// <summary>Records disposal and can fail after a successfully enumerated prefix.</summary>
        /// <param name="owner">The source that records interactions.</param>
        /// <param name="values">The enumerated items.</param>
        private sealed class RangeEnumerator(RangeSource owner, object?[] values) : IEnumerator, IDisposable
        {
            /// <summary>Tracks the current source position.</summary>
            private int _index = -1;

            /// <inheritdoc/>
            public object Current
            {
                get
                {
                    owner.OnCurrent?.Invoke();
                    return values[_index]!;
                }
            }

            /// <inheritdoc/>
            public bool MoveNext()
            {
                _index++;
                if (owner.FailAfterItems && _index == values.Length)
                {
                    throw new InvalidOperationException("Iterator advancement failed.");
                }

                return _index < values.Length;
            }

            /// <inheritdoc/>
            public void Reset() => _index = -1;

            /// <inheritdoc/>
            public void Dispose() => owner.EnumeratorDisposals++;
        }
    }
}
