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
        /// <summary>Gets or sets the accepted context.</summary>
        internal DependencyObject? Context { get; set; }

        /// <summary>Gets or sets whether independent contexts permanently shared this visual.</summary>
        internal bool Multiple { get; set; }
    }
}
