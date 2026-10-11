// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains native pointer collapse when an outer text setter removes a private mnemonic scope.</summary>
public partial class TextPointer
{
    /// <summary>The surviving outer content boundary during a private-scope removal.</summary>
    private Run? _accessTextRemovalAnchor;

    /// <summary>Captures pointers contained by the private scope before its physical removal.</summary>
    /// <param name="snapshot">The unchanged private graph.</param>
    /// <param name="mnemonic">The removed private scope.</param>
    /// <param name="outer">The surviving outer scope.</param>
    /// <returns>Whether this pointer was inside the removed private scope.</returns>
    internal bool PrepareAccessTextRunRemoval(TextSymbolSnapshot snapshot, Run mnemonic, Run outer)
    {
        SynchronizeTo(snapshot);
        if (!ReferenceEquals(snapshot.GetParent(_symbolOffset), mnemonic))
        {
            return false;
        }

        _editedRun = null;
        _accessTextRemovalAnchor = outer;
        return true;
    }

    /// <summary>Releases the temporary collapse anchor after all setter publications complete.</summary>
    internal void CompleteAccessTextRunRemoval()
    {
        Synchronize();
        _accessTextRemovalAnchor = null;
    }

    /// <summary>Maps a removed private scope to the surviving outer content boundary.</summary>
    /// <param name="snapshot">The current physical graph.</param>
    /// <param name="offset">The surviving boundary.</param>
    /// <returns>Whether a temporary removal anchor is active.</returns>
    private bool TryMapAccessTextRemovalAnchor(TextSymbolSnapshot snapshot, out int offset)
    {
        if (_accessTextRemovalAnchor is { } outer && snapshot.TryGetElementOffsets(outer, out var edges))
        {
            offset = edges.ContentStart;
            return true;
        }

        offset = 0;
        return false;
    }
}
