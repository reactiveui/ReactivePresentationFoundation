// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Data;

/// <summary>Parity members for binding operations.</summary>
public static partial class BindingOperations
{
    /// <summary>Gets the sentinel indicating that a binding source has been disconnected.</summary>
    public static object DisconnectedSource { get; } = new DisconnectedSourceMarker();

    /// <summary>Gets the binding groups beneath a root that have pending edits or errors.</summary>
    /// <param name="root">The scope root, or null for all scopes.</param>
    /// <returns>The matching binding groups.</returns>
    public static ReadOnlyCollection<BindingGroup> GetSourceUpdatingBindingGroups(DependencyObject root) =>
        new(BindingCommitRegistry.GetBindingGroupsInScope(root));

    /// <summary>Gets the bindings beneath a root that have pending edits or errors.</summary>
    /// <param name="root">The scope root, or null for all scopes.</param>
    /// <returns>The matching binding expressions.</returns>
    public static ReadOnlyCollection<BindingExpressionBase> GetSourceUpdatingBindings(DependencyObject root) =>
        new(BindingCommitRegistry.GetBindingsInScope(root));

    /// <summary>Names the disconnected-source sentinel.</summary>
    private sealed class DisconnectedSourceMarker
    {
        /// <inheritdoc/>
        public override string ToString() => "DisconnectedSource";
    }
}
