// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Numerics;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using RPF.Accessibility.Mirror;

namespace RPF.Accessibility;

/// <summary>
/// The actions the bridge knows, in one table. A node stores the actions it offers as a bit set, and the table turns bits into names and
/// into calls on the peer's patterns, so no part of the bridge lists the actions again.
/// </summary>
internal static class AccessibleActionTable
{
    /// <summary>The actions, indexed by the bit position of their flag.</summary>
    private static readonly ImmutableArray<AccessibleActionDescriptor> Actions =
    [
        Describe<IInvokeProvider>(AccessibleActions.Click, "click", PatternInterface.Invoke, static (in PatternSet p) => p.Invoke, static _ => true, static p => p.Invoke()),
        Describe<IToggleProvider>(AccessibleActions.Toggle, "toggle", PatternInterface.Toggle, static (in PatternSet p) => p.Toggle, static _ => true, static p => p.Toggle()),
        Describe<IExpandCollapseProvider>(
            AccessibleActions.ExpandCollapse,
            "expand or contract",
            PatternInterface.ExpandCollapse,
            static (in PatternSet p) => p.Expand,
            static p => p.ExpandCollapseState != ExpandCollapseState.LeafNode,
            Flip),
        Describe<ISelectionItemProvider>(AccessibleActions.Select, "select", PatternInterface.SelectionItem, static (in PatternSet p) => p.SelectionItem, static _ => true, static p => p.Select()),
    ];

    /// <summary>Works out which actions a peer offers.</summary>
    /// <param name="patterns">The patterns the peer supports.</param>
    /// <returns>The actions.</returns>
    internal static AccessibleActions OfferedBy(in PatternSet patterns)
    {
        var offered = AccessibleActions.None;
        foreach (var action in Actions)
        {
            var provider = action.Select(in patterns);
            offered |= provider is not null && action.IsOffered(provider) ? action.Flag : AccessibleActions.None;
        }

        return offered;
    }

    /// <summary>Runs an action on a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="action">One action.</param>
    internal static void Perform(AutomationPeer peer, AccessibleActions action)
    {
        if (action == AccessibleActions.None)
        {
            return;
        }

        var descriptor = Actions[BitOperations.TrailingZeroCount((uint)action)];
        if (peer.GetPattern(descriptor.Pattern) is not { } provider)
        {
            return;
        }

        descriptor.Run(provider);
    }

    /// <summary>Counts the actions of a node.</summary>
    /// <param name="actions">The actions.</param>
    /// <returns>The number of actions.</returns>
    internal static int Count(AccessibleActions actions) => BitOperations.PopCount((uint)actions);

    /// <summary>Finds the action with a given number.</summary>
    /// <param name="actions">The actions the node offers.</param>
    /// <param name="index">The number, counted from the first action the node offers.</param>
    /// <returns>The action, or <see cref="AccessibleActions.None"/> when the number is out of range.</returns>
    internal static AccessibleActions At(AccessibleActions actions, int index)
    {
        var remaining = (uint)actions;
        for (var skipped = 0; remaining != 0; skipped++)
        {
            var lowest = 1U << BitOperations.TrailingZeroCount(remaining);
            if (skipped == index)
            {
                return (AccessibleActions)lowest;
            }

            remaining &= ~lowest;
        }

        return AccessibleActions.None;
    }

    /// <summary>Gets the name of an action.</summary>
    /// <param name="action">One action.</param>
    /// <returns>The name, or an empty string for none.</returns>
    internal static string NameOf(AccessibleActions action) => action == AccessibleActions.None ? string.Empty : Actions[BitOperations.TrailingZeroCount((uint)action)].Name;

    /// <summary>Builds a row of the table from typed functions, so the table itself holds no casts.</summary>
    /// <typeparam name="TProvider">The provider type of the pattern.</typeparam>
    /// <param name="flag">The action's flag.</param>
    /// <param name="name">The action's name.</param>
    /// <param name="pattern">The pattern that provides the action.</param>
    /// <param name="select">Picks the provider out of a peer's patterns.</param>
    /// <param name="isOffered">Tells whether the provider offers the action right now.</param>
    /// <param name="run">Runs the action.</param>
    /// <returns>The descriptor.</returns>
    private static AccessibleActionDescriptor Describe<TProvider>(
        AccessibleActions flag,
        string name,
        PatternInterface pattern,
        PatternSelector select,
        Func<TProvider, bool> isOffered,
        Action<TProvider> run)
        where TProvider : class =>
        new(flag, name, pattern, select, provider => isOffered((TProvider)provider), provider => run((TProvider)provider));

    /// <summary>Opens a closed element and closes an open one.</summary>
    /// <param name="provider">The provider.</param>
    private static void Flip(IExpandCollapseProvider provider)
    {
        if (provider.ExpandCollapseState == ExpandCollapseState.Expanded)
        {
            provider.Collapse();
            return;
        }

        provider.Expand();
    }
}
