// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Media.Media3D;

namespace System.Windows;

/// <summary>Composes annotated implementation helpers separately from native framework API signatures.</summary>
public partial class FrameworkElement
{
    /// <summary>Retains implementation nullable contracts without contributing native API metadata defaults.</summary>
    private static class ComposedStatics
    {
        /// <summary>Refreshes compressed descendant routes only when a retained child edge owns the inherited entry.</summary>
        /// <param name="element">The owner retaining the inherited entry.</param>
        /// <param name="property">The retained inherited identity.</param>
        internal static void RefreshRetainedBoundaryChildren(FrameworkElement element, DependencyProperty property)
        {
            if (!element.HasFrozenChildBoundary())
            {
                return;
            }

            element.RefreshContextChildren(property);
        }

        /// <summary>Captures the actual loaded subtree without changing normal deferred lifetime state.</summary>
        /// <param name="visual">The originally queued subtree.</param>
        /// <param name="snapshot">The parent-first loaded element snapshot.</param>
        internal static void CapturePendingUnloadSnapshot(Visual visual, List<FrameworkElement> snapshot)
        {
            if (visual is FrameworkElement { _isLoaded: true } element)
            {
                snapshot.Add(element);
            }

            foreach (var child in visual.VisualChildren)
            {
                ComposedStatics.CapturePendingUnloadSnapshot(child, snapshot);
            }

            if (visual is Viewport3DVisual viewport && viewport.GetHostedVisuals() is { } hosted)
            {
                foreach (var root in hosted)
                {
                    ComposedStatics.CapturePendingUnloadSnapshot(root, snapshot);
                }
            }
        }

        /// <summary>Attempts every independent unloaded node notification while preserving the first callback failure.</summary>
        /// <param name="route">The actual parent-first route whose unloaded state is already committed.</param>
        internal static void RaiseUnloadRoute(List<FrameworkElement> route)
        {
            var failure = ComposedStatics.ReconcileLifetimeRoute(route, false);
            foreach (var element in route)
            {
                try
                {
                    element.RaiseEvent(new(UnloadedEvent) { Source = element });
                    RaiseOnContentDescendants(element, UnloadedEvent);
                }
                catch (Exception exception)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            failure?.Throw();
        }

        /// <summary>Preserves public loaded-event order and first-failure termination after all internal hooks have run.</summary>
        /// <param name="route">The actual committed parent-first loaded route.</param>
        internal static void RaiseLoadedRoute(List<FrameworkElement> route)
        {
            var failure = ComposedStatics.ReconcileLifetimeRoute(route, true);
            foreach (var element in route)
            {
                if (element.Dispatcher.HasShutdownStarted)
                {
                    break;
                }

                try
                {
                    element.RaiseEvent(new(LoadedEvent) { Source = element });
                    RaiseOnContentDescendants(element, LoadedEvent);
                }
                catch (Exception exception)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                    break;
                }
            }

            failure?.Throw();
        }

        /// <summary>Reads framework logical parent storage without inventing parents for data objects.</summary>
        /// <param name="child">The stored logical object.</param>
        /// <returns>The actual framework parent, or null for ordinary data content.</returns>
        internal static DependencyObject? GetLogicalParent(object child) => child switch
        {
            FrameworkElement element => element.Parent,
            FrameworkContentElement content => content.Parent,
            _ => null,
        };

        /// <summary>Recognizes properties already included in every attachment context.</summary>
        /// <param name="property">The inherited property.</param>
        /// <returns>Whether the identity was already refreshed.</returns>
        internal static bool IsCommonContextProperty(DependencyProperty property) => ReferenceEquals(property, DataContextProperty) ||
            ReferenceEquals(property, Controls.Control.ForegroundProperty) || ReferenceEquals(property, Controls.Control.FontSizeProperty) ||
            ReferenceEquals(property, LanguageProperty);

        /// <summary>Captures a child-first route before any initialization callback can mutate its tree.</summary>
        /// <param name="visual">The actual retained node.</param>
        /// <param name="route">The child-first element and ownership snapshot, which is created when the first element needs it.</param>
        internal static void CollectInitializationRoute(Visual visual, ref List<(FrameworkElement Element, Visual? Parent, ulong Version)>? route)
        {
            var children = visual.VisualChildren;
            for (var i = 0; i < children.Count; i++)
            {
                ComposedStatics.CollectInitializationRoute(children[i], ref route);
            }

            if (visual is not FrameworkElement { _isInitialized: false } element)
            {
                return;
            }

            (route ??= []).Add((element, element.ParentVisual, element.ParentChangeVersion));
        }

        /// <summary>Attempts an independent snapshot node without allocating an Action for error capture.</summary>
        /// <param name="element">The actual eligible node.</param>
        /// <param name="failure">The first original failure.</param>
        internal static void CompleteInitializationPreservingFailure(FrameworkElement element, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
        {
            try
            {
                element.CompleteInitialization();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        /// <summary>Connects value and direct lifetime listeners without adding actual tree membership.</summary>
        /// <param name="mentor">The framework source.</param>
        /// <param name="state">The sparse listener state.</param>
        /// <param name="connect">Whether to add or remove the listeners.</param>
        internal static void SetMentorSubscription(DependencyObject? mentor, VisualInheritanceState state, bool connect)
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
        internal static DependencyObject? GetVisualOrUiParent(FrameworkElement element)
        {
            if (ComposedStatics.FindContainingFrameworkElement(VisualTreeHelper.GetParent(element)) is { } parent)
            {
                return parent;
            }

            var candidate = element.GetUIParentCore();
            return candidate is FrameworkElement or FrameworkContentElement ? candidate : null;
        }

        /// <summary>Skips core tree nodes until reaching the nearest framework object.</summary>
        /// <param name="value">The first core node to inspect.</param>
        /// <returns>The containing framework object, or null.</returns>
        internal static DependencyObject? FindContainingFrameworkElement(DependencyObject? value)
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
        internal static bool IsVisualInheritanceProperty(DependencyProperty? property) => property == VisualBrush.VisualProperty || property == BitmapCacheBrush.TargetProperty;

        /// <summary>Reads the native effective-parent route used only for cycle rejection.</summary>
        /// <param name="value">The current context node.</param>
        /// <returns>Its visual/content parent, falling back to its own inheritance context.</returns>
        internal static DependencyObject? GetEffectiveContextParent(DependencyObject value) => value switch
        {
            Visual or Visual3D => VisualTreeHelper.GetParent(value) ?? value.InheritanceContext,
            FrameworkContentElement content => content.Parent ?? value.InheritanceContext,
            ContentElement content => ContentOperations.GetParent(content) ?? value.InheritanceContext,
            _ => value.InheritanceContext,
        };

        /// <summary>Attempts every internal owner reconciliation before any public callback while retaining its first error.</summary>
        /// <param name="route">The actual committed parent-first route.</param>
        /// <param name="loaded">The state committed by this route.</param>
        /// <returns>The first internal failure, if any, without skipping independent peers.</returns>
        private static System.Runtime.ExceptionServices.ExceptionDispatchInfo? ReconcileLifetimeRoute(List<FrameworkElement> route, bool loaded)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            foreach (var element in route)
            {
                if (element._isLoaded != loaded)
                {
                    continue;
                }

                try
                {
                    element.OnPresentationLifetimeChanged();
                }
                catch (Exception exception)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }

            return failure;
        }
    }
}
