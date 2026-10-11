// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Data;

/// <summary>Tracks live binding expressions so pending source updates can be enumerated by scope.</summary>
internal static class BindingCommitRegistry
{
    /// <summary>The number of registrations between stale-entry sweeps.</summary>
    private const int SweepInterval = 256;

    /// <summary>Guards the registration list.</summary>
    private static readonly Lock _gate = new();

    /// <summary>Holds weak references to every created expression.</summary>
    private static readonly List<WeakReference<BindingExpressionBase>> _expressions = [];

    /// <summary>Counts registrations since the last sweep.</summary>
    private static int _sinceSweep;

    /// <summary>Records a newly created expression.</summary>
    /// <param name="expression">The expression to track.</param>
    internal static void Register(BindingExpressionBase expression)
    {
        lock (_gate)
        {
            _expressions.Add(new(expression));
            _sinceSweep++;
            if (_sinceSweep < SweepInterval)
            {
                return;
            }

            _sinceSweep = 0;
            _ = _expressions.RemoveAll(static reference => !reference.TryGetTarget(out var live) || live.IsDetached);
        }
    }

    /// <summary>Gets the live expressions with pending edits or errors beneath a root.</summary>
    /// <param name="root">The scope root, or null for every scope.</param>
    /// <returns>The eligible expressions.</returns>
    internal static List<BindingExpressionBase> GetBindingsInScope(DependencyObject? root)
    {
        var result = new List<BindingExpressionBase>();
        foreach (var expression in Snapshot())
        {
            if (!expression.IsDetached && InScope(root, expression.Target) && expression.Target.CheckAccess() && (expression.IsDirty || expression.HasValidationError))
            {
                result.Add(expression);
            }
        }

        return result;
    }

    /// <summary>Gets the dirty or invalid binding groups beneath a root.</summary>
    /// <param name="root">The scope root, or null for every scope.</param>
    /// <returns>The eligible groups.</returns>
    internal static List<BindingGroup> GetBindingGroupsInScope(DependencyObject? root)
    {
        var result = new List<BindingGroup>();
        foreach (var expression in Snapshot())
        {
            var group = expression.IsDetached ? null : expression.BindingGroup;
            if (group is { Owner: { } owner } && InScope(root, owner) && owner.CheckAccess() && !result.Contains(group) && (group.IsDirty || group.HasValidationError))
            {
                result.Add(group);
            }
        }

        return result;
    }

    /// <summary>Copies the live expressions.</summary>
    /// <returns>The current live expressions.</returns>
    private static List<BindingExpressionBase> Snapshot()
    {
        var result = new List<BindingExpressionBase>();
        lock (_gate)
        {
            foreach (var reference in _expressions)
            {
                if (reference.TryGetTarget(out var live))
                {
                    result.Add(live);
                }
            }
        }

        return result;
    }

    /// <summary>Determines whether an element lies at or beneath a root.</summary>
    /// <param name="root">The scope root.</param>
    /// <param name="element">The candidate.</param>
    /// <returns>Whether the element is in scope.</returns>
    private static bool InScope(DependencyObject? root, DependencyObject element) =>
        root is null || ReferenceEquals(root, element) || (element.CheckAccess() && root is Visual visual && visual.IsAncestorOf(element));
}
