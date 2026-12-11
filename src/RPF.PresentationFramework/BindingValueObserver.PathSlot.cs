// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Stores what an observer knows about each segment of its path in one array.</content>
internal sealed partial class BindingValueObserver
{
    /// <summary>
    /// What an observer retains for one segment of its path: the observed owner, the member identity and the types that are cached while the owner
    /// stays resolved, and the subscriptions that observe the segment. One array of these replaces seven arrays of one element each.
    /// </summary>
    private struct PathSlot
    {
        /// <summary>Gets or sets the observed owner of the segment.</summary>
        internal object? Owner { get; set; }

        /// <summary>Gets or sets the member identity, retained while the owner remains unchanged.</summary>
        internal object? Property { get; set; }

        /// <summary>Gets or sets the accessor value type, cached while the owner remains resolved.</summary>
        internal Type? PropertyType { get; set; }

        /// <summary>Gets or sets the type of the owner of the cached accessor, retained without retaining retired source items.</summary>
        internal Type? OwnerType { get; set; }

        /// <summary>Gets or sets the subscription to change notifications of the owner.</summary>
        internal IDisposable? Notification { get; set; }

        /// <summary>Gets or sets the subscription to the dependency property of the owner.</summary>
        internal IDisposable? Dependency { get; set; }

        /// <summary>Gets or sets the current-item subscription of the segment.</summary>
        internal CurrencySubscription? Currency { get; set; }
    }
}
