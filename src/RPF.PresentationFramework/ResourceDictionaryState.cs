// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Shares the existing dictionary lock and initialization state without retaining its owner.</summary>
internal sealed class ResourceDictionaryState
{
    /// <summary>Gets or sets whether the owning dictionary is initializing, under this state's lock.</summary>
    internal bool IsInitializing { get; set; }

    /// <summary>Records an accepted mutation while the caller holds this state's lock.</summary>
    /// <returns>Whether the accepted mutation permits immediate global publication.</returns>
    internal bool RecordMutation()
    {
        ResourceDictionary.AdvanceVersion();
        return !IsInitializing;
    }
}
