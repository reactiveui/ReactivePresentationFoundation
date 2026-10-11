// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks asynchronous custom-place discovery without GTK objects.</summary>
public sealed partial class GtkFolderCustomPlacesProbeTests
{
    /// <summary>Empty collections are checked without acquiring their enumerator.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZeroCountSkipsEnumeration()
    {
        var places = new CountObservedPlaces(0);
        using var probe = new GtkFolderCustomPlacesProbe(places);

        await Assert.That(await TakeAsync(probe)).IsEmpty();
        await Assert.That(places.Calls).IsEquivalentTo([nameof(ICollection<>.Count)]);
    }

    /// <summary>Nonempty collections are counted before their descriptors are enumerated.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NonzeroCountPrecedesEnumeration()
    {
        var places = new CountObservedPlaces(1);
        using var probe = new GtkFolderCustomPlacesProbe(places, directoryExists: static _ => true);

        await Assert.That(await TakeAsync(probe)).IsEquivalentTo([FirstPath]);
        await Assert.That(places.Calls).IsEquivalentTo([nameof(ICollection<>.Count), nameof(IEnumerable<>.GetEnumerator)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A count failure is propagated without attempting enumeration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CountFailureIsPropagated()
    {
        var expected = new InvalidOperationException("count failed");
        var places = new CountObservedPlaces(0, expected);
        var observed = await Assert.That(() => new GtkFolderCustomPlacesProbe(places)).Throws<InvalidOperationException>();

        await Assert.That(observed).IsSameReferenceAs(expected);
        await Assert.That(places.Calls).IsEquivalentTo([nameof(ICollection<>.Count)]);
    }

    /// <summary>Observes count and enumeration calls on a caller-owned list.</summary>
    /// <param name="count">The reported count.</param>
    /// <param name="countFailure">The optional count failure.</param>
    private sealed class CountObservedPlaces(int count, Exception? countFailure = null) : IList<FileDialogCustomPlace>
    {
        /// <summary>Gets the sequence of collection operations.</summary>
        public List<string> Calls { get; } = [];

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Calls.Add(nameof(ICollection<>.Count));
                if (countFailure is not null)
                {
                    throw countFailure;
                }

                return count;
            }
        }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Calls.Add(nameof(IEnumerable<>.GetEnumerator));
            if (count == 0)
            {
                throw new InvalidOperationException("Empty collection must not be enumerated.");
            }

            return ((IEnumerable<FileDialogCustomPlace>)(FileDialogCustomPlace[])[new(FirstPath)]).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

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
