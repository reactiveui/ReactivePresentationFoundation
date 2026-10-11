// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Composes forced enabled constraints without changing their raw sources.</summary>
internal static class EnabledConstraint
{
    /// <summary>Obtains framework state without virtual application dispatch.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <returns>The framework-owned enabled state.</returns>
    internal static EnabledConstraintState State(DependencyObject node) => node switch
    {
        UIElement visual => visual.EnabledConstraintState,
        ContentElement content => content.EnabledConstraintState,
        _ => throw new ArgumentException("An enabled input element is required.", nameof(node)),
    };

    /// <summary>Captures only framework-owned revisions and actual ancestry pointers.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <returns>A callback-free ownership predicate.</returns>
    internal static Func<bool> CaptureOwnership(DependencyObject node) => node switch
    {
        UIElement visual => visual.CaptureEnabledOwnership(),
        ContentElement content => content.CaptureEnabledOwnership(),
        _ => throw new ArgumentException("An enabled input element is required.", nameof(node)),
    };

    /// <summary>Delivers the native event before descendants, preserving input cleanup on failure.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <param name="raiseEvent">Raises the effective enabled event.</param>
    /// <param name="maintainInput">Completes committed input maintenance.</param>
    internal static void Notify(DependencyObject node, Action raiseEvent, Action maintainInput)
    {
        var state = State(node);
        if (state.Pending is { } pending && pending.TryClaimNotification())
        {
            // This read-only query is bound to the exact accepting private phase. It conveys no write privilege.
            // The delivery certificate identifies even expired historical acceptance; continuation alone authorizes expansion.
            RunPreservingInput(
                () =>
                {
                    raiseEvent();
                    pending.ExpansionSucceeded = pending.CanContinue() && Expand(node, pending.CanContinue);
                },
                maintainInput);
            return;
        }

        var request = state.RequestVersion;
        var accepted = state.AcceptanceVersion;
        var transition = ++state.TransitionVersion;
        var ownership = CaptureOwnership(node);
        bool Current() => state.RequestVersion == request && state.AcceptanceVersion == accepted &&
            state.TransitionVersion == transition && ownership();
        RunPreservingInput(
            () =>
            {
                raiseEvent();
                if (!Current())
                {
                    return;
                }

                _ = Expand(node, Current);
            },
            maintainInput);
    }

    /// <summary>Starts a separate transition for a committed topology publication.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <param name="routeCurrent">Checks whether the captured route remains current.</param>
    /// <returns>Whether the committed refresh remains current.</returns>
    internal static bool Refresh(DependencyObject node, Func<bool> routeCurrent)
    {
        if (!routeCurrent())
        {
            return false;
        }

        var state = State(node);
        var transition = ++state.TransitionVersion;
        return CoerceNode(node, () => state.TransitionVersion == transition && routeCurrent());
    }

    /// <summary>Refreshes an input root or the nearest inputs below a raw visual root.</summary>
    /// <param name="node">The committed visual root.</param>
    /// <param name="routeCurrent">Checks the committed physical route.</param>
    internal static void RefreshVisual(Media.Visual node, Func<bool> routeCurrent)
    {
        if (node is UIElement element)
        {
            _ = Refresh(element, routeCurrent);
            return;
        }

        List<EnabledConstraintRoute> children = [];
        node.CaptureEnabledVisualChildren(children, routeCurrent);
        foreach (var child in children)
        {
            if (!routeCurrent() || !child.IsCurrent() || !Refresh(child.Node, () => routeCurrent() && child.IsCurrent()))
            {
                return;
            }
        }
    }

    /// <summary>Captures actual children before the first child admission.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <param name="current">Checks whether the captured source remains current.</param>
    /// <returns>The complete captured child routes.</returns>
    private static List<EnabledConstraintRoute> CaptureChildren(DependencyObject node, Func<bool> current)
    {
        List<EnabledConstraintRoute> children = [];
        if (node is UIElement visual)
        {
            visual.CaptureEnabledChildren(children, current);
        }
        else if (node is ContentElement content)
        {
            content.CaptureEnabledChildren(children, current);
        }

        return children;
    }

    /// <summary>Rejects the complete captured expansion on its first false admission or exception.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <param name="sourceCurrent">Checks whether the source transition remains current.</param>
    /// <returns>Whether the complete captured expansion remains current.</returns>
    private static bool Expand(DependencyObject node, Func<bool> sourceCurrent)
    {
        if (!sourceCurrent())
        {
            return false;
        }

        var children = CaptureChildren(node, sourceCurrent);
        if (!sourceCurrent())
        {
            return false;
        }

        HashSet<DependencyObject> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        foreach (var child in children)
        {
            if (!sourceCurrent() || !child.IsCurrent())
            {
                return false;
            }

            if (visited.Add(child.Node) && !CoerceNode(child.Node, () => sourceCurrent() && child.IsCurrent()))
            {
                return false;
            }
        }

        return sourceCurrent();
    }

    /// <summary>Owns only one synchronous operation; no public callback can borrow mutation authority.</summary>
    /// <param name="node">The input element whose state or route is captured.</param>
    /// <param name="routeCurrent">Checks whether the captured route remains current.</param>
    /// <returns>Whether acceptance and any required descendant expansion succeeded.</returns>
    private static bool CoerceNode(DependencyObject node, Func<bool> routeCurrent)
    {
        var state = State(node);
        var ownership = CaptureOwnership(node);
        var frame = new EnabledConstraintFrame(state, () => routeCurrent() && ownership());
        var previous = state.Pending;
        state.Pending = frame;
        try
        {
            var accepted = node.TryCoerceFrameworkValue(
                UIElement.IsEnabledProperty,
                () => frame.IsCurrent(state),
                (continuation, notification) =>
                {
                    frame.Continuation = continuation;
                    frame.IsDeliveringNotification = notification;
                });
            if (!accepted || !frame.IsCurrent(state))
            {
                return false;
            }

            // Native parent synchronization coerces the input root. Only an effective change
            // invokes the metadata callback that propagates the constraint to descendants.
            return !frame.NotificationClaimed || frame.ExpansionSucceeded;
        }
        finally
        {
            state.Pending = previous;
        }
    }

    /// <summary>Preserves the original event/coercion failure while completing committed input cleanup.</summary>
    /// <param name="action">Delivers the event and descendant coercions.</param>
    /// <param name="input">Completes committed input cleanup.</param>
    private static void RunPreservingInput(Action action, Action input)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            input();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }
}
