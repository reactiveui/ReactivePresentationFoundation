// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using Microsoft.Win32;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks closure during GTK custom-place collection callbacks.</summary>
public sealed class GtkPlaceCancellationTests
{
    /// <summary>The stage at which the current-value callback closes the chooser.</summary>
    private const int CurrentStage = 2;

    /// <summary>The stage at which the count callback closes the chooser.</summary>
    private const int CountStage = 3;

    /// <summary>An already closed chooser does not touch the caller's collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedChooserDoesNotReadCollectionCount()
    {
        var places = new ClosingPlaces(static () => { }, 0);
        using var probe = new GtkFolderCustomPlacesProbe(places, canContinue: static () => false);

        await Assert.That(places.CountCalls).IsEqualTo(0);
        await Assert.That(places.MoveNextCalls).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Closure during the count callback prevents enumeration and worker delivery.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosureDuringCountStopsEnumeration()
    {
        var open = true;
        var places = new ClosingPlaces(() => open = false, CountStage);
        using var probe = new GtkFolderCustomPlacesProbe(places, canContinue: () => open);

        await Assert.That(places.CountCalls).IsEqualTo(1);
        await Assert.That(places.EnumeratorCalls).IsEqualTo(0);
        await Assert.That(probe.TryTake(out _)).IsFalse();
    }

    /// <summary>Enumeration stops when either callback closes its chooser.</summary>
    /// <param name="stage">The collection callback that closes the chooser.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ClosureStopsFurtherCollectionAndWorkerCalls(int stage)
    {
        var open = true;
        var calls = 0;
        var places = new ClosingPlaces(() => open = false, stage);
        string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            _ = path;
            _ = Interlocked.Increment(ref calls);
            return null;
        }

        using var probe = new GtkFolderCustomPlacesProbe(places, Resolve, canContinue: () => open);
        await Assert.That(open).IsFalse();
        await Assert.That(probe.TryTake(out _)).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(places.MoveNextCalls).IsEqualTo(stage == 0 ? 0 : 1);
        await Assert.That(places.CurrentCalls).IsEqualTo(stage == CurrentStage ? 1 : 0);
    }

    /// <summary>A list whose enumerator closes the owner from a chosen callback.</summary>
    /// <param name="close">Closes the owner.</param>
    /// <param name="stage">The collection callback that closes the owner.</param>
    private sealed class ClosingPlaces(Action close, int stage) : IList<FileDialogCustomPlace>, IEnumerator<FileDialogCustomPlace>
    {
        /// <summary>Gets the number of iteration attempts.</summary>
        public int MoveNextCalls { get; private set; }

        /// <summary>Gets the number of current-value reads.</summary>
        public int CurrentCalls { get; private set; }

        /// <summary>Gets the number of collection count reads.</summary>
        public int CountCalls { get; private set; }

        /// <summary>Gets the number of enumerator requests.</summary>
        public int EnumeratorCalls { get; private set; }

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                CountCalls++;
                if (stage == CountStage)
                {
                    close();
                }

                return 1;
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        FileDialogCustomPlace IEnumerator<FileDialogCustomPlace>.Current
        {
            get
            {
                CurrentCalls++;
                close();
                return new("place");
            }
        }

        object IEnumerator.Current => ((IEnumerator<FileDialogCustomPlace>)this).Current;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            EnumeratorCalls++;
            if (stage == 0)
            {
                close();
            }

            return this;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        bool IEnumerator.MoveNext()
        {
            MoveNextCalls++;
            if (stage != 1)
            {
                return true;
            }

            close();
            return true;
        }

        void IEnumerator.Reset() => throw new NotSupportedException();

        void IDisposable.Dispose()
        {
        }

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();
    }
}
