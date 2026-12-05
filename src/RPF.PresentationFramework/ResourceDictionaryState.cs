// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Shares the existing dictionary lock and initialization state without retaining its owner.</summary>
internal sealed class ResourceDictionaryState
{
    /// <summary>The number of accepted mutations.</summary>
    private long _mutations;

    /// <summary>Gets or sets whether the owning dictionary is initializing, under this state's lock.</summary>
    internal bool IsInitializing { get; set; }

    /// <summary>Gets the number of mutations this dictionary and its merged scope accepted.</summary>
    internal long Mutations => Volatile.Read(ref _mutations);

    /// <summary>Records an accepted mutation while the caller holds this state's lock.</summary>
    /// <returns>Whether the accepted mutation permits immediate global publication.</returns>
    internal bool RecordMutation()
    {
        _ = Interlocked.Increment(ref _mutations);
        ResourceDictionary.AdvanceVersion();
        return !IsInitializing;
    }
}
