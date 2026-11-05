// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the Windows folder dialog's configuration without displaying UI.</summary>
public sealed partial class WindowsFolderDialogConfigureTests
{
    /// <summary>An empty custom places list is not enumerated during configuration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureDoesNotEnumerateEmptyCustomPlaces()
    {
        var places = new TrackingPlaces();

        InvokeConfigure(new OpenFolderDialog { CustomPlaces = places });

        await Assert.That(places.EnumerationCount).IsEqualTo(0);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options");
    }

    /// <summary>A nonempty custom places list is still enumerated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureEnumeratesNonemptyCustomPlaces()
    {
        var places = new TrackingPlaces { new FileDialogCustomPlace(string.Empty) };

        InvokeConfigure(new OpenFolderDialog { CustomPlaces = places });

        await Assert.That(places.EnumerationCount).IsEqualTo(1);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options");
    }

    /// <summary>Records enumeration through the list's generic interface.</summary>
    private sealed class TrackingPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Gets the number of enumeration attempts.</summary>
        public int EnumerationCount { get; private set; }

        /// <inheritdoc/>
        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            EnumerationCount++;
            return GetEnumerator();
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();
    }
}
