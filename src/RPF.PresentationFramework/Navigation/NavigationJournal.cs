// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;

namespace System.Windows.Navigation;

/// <summary>Holds the back and forward history shared by a navigator and the frames it owns.</summary>
internal sealed class NavigationJournal
{
    /// <summary>Initializes a new instance of the <see cref="NavigationJournal"/> class.</summary>
    internal NavigationJournal()
    {
        Back.CollectionChanged += OnStackChanged;
        Forward.CollectionChanged += OnStackChanged;
    }

    /// <summary>Raised when either stack changes.</summary>
    internal event EventHandler? Changed;

    /// <summary>Gets the back history.</summary>
    internal JournalEntryStack Back { get; } = new();

    /// <summary>Gets the forward history.</summary>
    internal JournalEntryStack Forward { get; } = new();

    /// <summary>Raises <see cref="Changed"/> after a stack change.</summary>
    /// <param name="sender">The stack.</param>
    /// <param name="e">The change.</param>
    private void OnStackChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        Changed?.Invoke(this, EventArgs.Empty);
}
