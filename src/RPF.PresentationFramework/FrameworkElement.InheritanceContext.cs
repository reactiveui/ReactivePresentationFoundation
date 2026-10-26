// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Media.Media3D;

namespace System.Windows;

/// <summary>Composes sparse VisualBrush and BitmapCacheBrush inheritance context with framework ancestry.</summary>
public partial class FrameworkElement
{
    /// <summary>Retains accepted visual inheritance context and sticky sharing state only after an actual offer.</summary>
    private VisualInheritanceState? _visualInheritance;

    /// <summary>Occurs after a value which can be inherited by a detached mentee commits.</summary>
    internal event EventHandler<DependencyPropertyChangedEventArgs>? InheritedMentorValueChanged
    {
        add => (_logicalOwnership ??= new()).MentorValueChanged += value;
        remove
        {
            if (_logicalOwnership is not { } state)
            {
                return;
            }

            state.MentorValueChanged -= value;
        }
    }

    /// <summary>Occurs when the resource ancestry of a framework mentor is refreshed.</summary>
    internal event EventHandler? InheritedMentorResourcesChanged
    {
        add => (_logicalOwnership ??= new()).MentorResourcesChanged += value;
        remove
        {
            if (_logicalOwnership is not { } state)
            {
                return;
            }

            state.MentorResourcesChanged -= value;
        }
    }

    /// <inheritdoc/>
    internal override DependencyObject? InheritanceContext => _visualInheritance?.Context;

    /// <inheritdoc/>
    internal override bool HasMultipleInheritanceContexts => _visualInheritance?.Multiple == true;

    /// <summary>Resolves logical ownership before visual containment, UI overrides and inheritance mentors.</summary>
    /// <param name="value">The current object.</param>
    /// <returns>The nearest framework parent, or null.</returns>
    internal static DependencyObject? GetFrameworkParent(DependencyObject value)
    {
        DependencyObject? parent;
        switch (value)
        {
            case FrameworkElement element:
            {
                if (element.Parent is { } logical)
                {
                    return logical;
                }

                parent = GetVisualOrUiParent(element);
                break;
            }

            case FrameworkContentElement content:
            {
                if (content.Parent is { } logicalContent)
                {
                    return logicalContent;
                }

                parent = FindContainingFrameworkElement(ContentOperations.GetParent(content));
                break;
            }

            default:
                return FindContainingFrameworkElement(value);
        }

        if (parent is not null)
        {
            return parent;
        }

        for (var mentor = value.InheritanceContext; mentor is not null; mentor = mentor.InheritanceContext)
        {
            if (mentor is FrameworkElement or FrameworkContentElement)
            {
                return mentor;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);
        if (_visualInheritance is not { } state)
        {
            return;
        }

        var mentor = state.Context is null ? null : GetFrameworkParent(this);
        if (ReferenceEquals(state.Mentor, mentor))
        {
            return;
        }

        var previous = state.Mentor;
        SetMentorSubscription(previous, state, false);
        state.Mentor = mentor;
        if (mentor is not null)
        {
            EnsureMentorCallbacks(state);
            SetMentorSubscription(mentor, state, true);
        }

        _ = AdvanceContextVersion();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RefreshContextInheritance();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (ReferenceEquals(state.Mentor, mentor))
        {
            try
            {
                RefreshMentorLifetime(previous, mentor);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <inheritdoc/>
    internal override bool ShouldProvideInheritanceContext(DependencyObject target, DependencyProperty? property) => target is not FrameworkElement and not FrameworkContentElement;

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        base.AddInheritanceContext(context, property);
        CompleteInitialization();
        if (!IsVisualInheritanceProperty(property) || GetFrameworkParent(this) is not null || HasEffectiveContextAncestor(context))
        {
            return;
        }

        var state = _visualInheritance ??= new();
        if (!state.Multiple && state.Context is null)
        {
            state.Context = context;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
        else if (state.Context is not null)
        {
            state.Context = null;
            state.Multiple = true;
            OnInheritanceContextChanged(EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        if (ReferenceEquals(InheritanceContext, context))
        {
            ClearVisualInheritanceContext();
        }

        base.RemoveInheritanceContext(context, property);
    }

    /// <summary>Connects value and direct lifetime listeners without adding actual tree membership.</summary>
    /// <param name="mentor">The framework source.</param>
    /// <param name="state">The sparse listener state.</param>
    /// <param name="connect">Whether to add or remove the listeners.</param>
    private static void SetMentorSubscription(DependencyObject? mentor, VisualInheritanceState state, bool connect)
    {
        if (mentor is FrameworkElement element)
        {
            if (connect)
            {
                element.InheritedMentorValueChanged += state.ValueChanged;
                element.InheritedMentorResourcesChanged += state.ResourcesChanged;
                element.Loaded += state.LifetimeChanged;
                element.Unloaded += state.LifetimeChanged;
            }
            else
            {
                element.InheritedMentorValueChanged -= state.ValueChanged;
                element.InheritedMentorResourcesChanged -= state.ResourcesChanged;
                element.Loaded -= state.LifetimeChanged;
                element.Unloaded -= state.LifetimeChanged;
            }
        }
        else if (mentor is FrameworkContentElement content)
        {
            if (connect)
            {
                content.InheritedMentorValueChanged += state.ValueChanged;
            }
            else
            {
                content.InheritedMentorValueChanged -= state.ValueChanged;
            }
        }
    }

    /// <summary>Resolves visual containment before calling the UI parent override once.</summary>
    /// <param name="element">The framework element without logical ownership.</param>
    /// <returns>The visual or valid UI framework parent, or null.</returns>
    private static DependencyObject? GetVisualOrUiParent(FrameworkElement element)
    {
        if (FindContainingFrameworkElement(VisualTreeHelper.GetParent(element)) is { } parent)
        {
            return parent;
        }

        var candidate = element.GetUIParentCore();
        return candidate is FrameworkElement or FrameworkContentElement ? candidate : null;
    }

    /// <summary>Skips core tree nodes until reaching the nearest framework object.</summary>
    /// <param name="value">The first core node to inspect.</param>
    /// <returns>The containing framework object, or null.</returns>
    private static DependencyObject? FindContainingFrameworkElement(DependencyObject? value)
    {
        while (value is not null && value is not FrameworkElement and not FrameworkContentElement)
        {
            value = value switch
            {
                Visual or Visual3D => VisualTreeHelper.GetParent(value),
                ContentElement content => ContentOperations.GetParent(content),
                _ => null,
            };
        }

        return value;
    }

    /// <summary>Recognizes the two native visual content links that can mentor a framework element.</summary>
    /// <param name="property">The owning property.</param>
    /// <returns>Whether this offer uses a native visual inheritance link.</returns>
    private static bool IsVisualInheritanceProperty(DependencyProperty? property) => property == VisualBrush.VisualProperty || property == BitmapCacheBrush.TargetProperty;

    /// <summary>Reads the native effective-parent route used only for cycle rejection.</summary>
    /// <param name="value">The current context node.</param>
    /// <returns>Its visual/content parent, falling back to its own inheritance context.</returns>
    private static DependencyObject? GetEffectiveContextParent(DependencyObject value) => value switch
    {
        Visual or Visual3D => VisualTreeHelper.GetParent(value) ?? value.InheritanceContext,
        FrameworkContentElement content => content.Parent ?? value.InheritanceContext,
        ContentElement content => ContentOperations.GetParent(content) ?? value.InheritanceContext,
        _ => value.InheritanceContext,
    };

    /// <summary>Installs weak listeners only when this visual first acquires a framework mentor.</summary>
    /// <param name="state">The accepted visual context state.</param>
    private void EnsureMentorCallbacks(VisualInheritanceState state)
    {
        if (state.ValueChanged is not null)
        {
            return;
        }

        var weak = new WeakReference<FrameworkElement>(this);
        state.ValueChanged = (sender, args) =>
        {
            if (!weak.TryGetTarget(out var element) || !ReferenceEquals(element._visualInheritance?.Mentor, sender))
            {
                return;
            }

            using var inheritedRefresh = ((DependencyObject)sender!).BeginInheritedChildRefresh(element, args.Property);
            element.RefreshInheritedProperty(args.Property);
        };
        state.LifetimeChanged = (sender, _) =>
        {
            if (!weak.TryGetTarget(out var element) || !ReferenceEquals(element._visualInheritance?.Mentor, sender) || sender is not FrameworkElement mentor)
            {
                return;
            }

            element.BroadcastLifetime(mentor.IsLoaded);
        };
        state.ResourcesChanged = (sender, _) =>
        {
            if (!weak.TryGetTarget(out var element) || !ReferenceEquals(element._visualInheritance?.Mentor, sender))
            {
                return;
            }

            element.RefreshResources();
        };
    }

    /// <summary>Defers initial mentor attachment but forwards subsequent direct lifetime events synchronously.</summary>
    /// <param name="previous">The retired framework source.</param>
    /// <param name="mentor">The new framework source.</param>
    private void RefreshMentorLifetime(DependencyObject? previous, DependencyObject? mentor)
    {
        if (previous is FrameworkElement { IsLoaded: true } && _isLoaded)
        {
            QueueUnload();
        }

        if (mentor is not FrameworkElement { IsLoaded: true } || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = Dispatcher.BeginInvoke(
            () =>
            {
                if (!ReferenceEquals(_visualInheritance?.Mentor, mentor) || mentor is not FrameworkElement { IsLoaded: true })
                {
                    return;
                }

                BroadcastLifetime(true);
            },
            Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Rejects an inheritance-context offer that would point back to this visual.</summary>
    /// <param name="context">The proposed context.</param>
    /// <returns>Whether this element is already an effective ancestor.</returns>
    private bool HasEffectiveContextAncestor(DependencyObject context)
    {
        HashSet<DependencyObject> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        for (DependencyObject? current = context; current is not null && visited.Add(current); current = GetEffectiveContextParent(current))
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Withdraws visual mentoring after removal or acquisition of an actual parent.</summary>
    private void ClearVisualInheritanceContext()
    {
        if (_visualInheritance is not { Context: not null } state)
        {
            return;
        }

        state.Context = null;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Stores sparse context ownership without allocating on ordinary framework elements.</summary>
    private sealed class VisualInheritanceState
    {
        /// <summary>Gets or sets the current framework source independently of brush ownership.</summary>
        internal DependencyObject? Mentor { get; set; }

        /// <summary>Gets or sets the weak inherited-value listener.</summary>
        internal EventHandler<DependencyPropertyChangedEventArgs>? ValueChanged { get; set; }

        /// <summary>Gets or sets the weak presentation lifetime listener.</summary>
        internal RoutedEventHandler? LifetimeChanged { get; set; }

        /// <summary>Gets or sets the weak resource ancestry listener.</summary>
        internal EventHandler? ResourcesChanged { get; set; }

        /// <summary>Gets or sets the accepted context.</summary>
        internal DependencyObject? Context { get; set; }

        /// <summary>Gets or sets whether independent contexts permanently shared this visual.</summary>
        internal bool Multiple { get; set; }
    }
}
