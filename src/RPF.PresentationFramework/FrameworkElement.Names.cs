// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides name lookup and scope change notifications.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the element name without automatically changing registered namescope aliases.</summary>
#nullable disable annotations
    public static readonly DependencyProperty NameProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(Name),
            typeof(string),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.None, static (owner, _) =>
            {
                if (owner is not FrameworkElement element)
                {
                    return;
                }

                element.NotifyNamesChanged();
            }) { IsAnimationProhibited = true },
            IsValidElementName);

    /// <summary>Observes only explicit attachments without adding ordinary element instance storage.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, NameScopeSubscription> AttachedNameScopeSubscriptions = new();

    /// <summary>Notifies named bindings when lookup contents change.</summary>
    internal event EventHandler? NamesChanged;

    /// <summary>Notifies named bindings when an observed ancestor changes parent.</summary>
    internal event EventHandler? NameScopeParentChanged;

    /// <summary>Removes a registered name and refreshes bindings that resolve it.</summary>
    /// <param name="name">The nonempty registered name.</param>
#nullable disable annotations
    public void UnregisterName(string name)
#nullable restore annotations
    {
        var scope = FindScope(this) ?? throw new InvalidOperationException("No name scope is available for this element.");
        scope.UnregisterName(name);
        if (scope is NameScope)
        {
            return;
        }

        NotifyNamesChanged();
    }

    /// <summary>Finds a name without entering another template's scope.</summary>
    /// <param name="name">The source name.</param>
    /// <param name="templateOwner">The template scope owner.</param>
    /// <returns>The named source, or null when unavailable.</returns>
    internal object? FindBindingName(string name, FrameworkElement? templateOwner)
    {
        if (NameScope.GetNameScope(this) is { } scope)
        {
            return scope.FindName(name);
        }

        if (string.Equals(Name, name, StringComparison.Ordinal))
        {
            return this;
        }

        foreach (var visual in VisualChildren)
        {
            if (visual is FrameworkElement child && NameScope.GetNameScope(child) is null && ReferenceEquals(child.RawTemplatedParent, templateOwner)
                && child.FindBindingName(name, templateOwner) is { } source)
            {
                return source;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    protected override void OnVisualChildrenChanged()
    {
        NamesChanged?.Invoke(this, EventArgs.Empty);
        base.OnVisualChildrenChanged();
    }

    /// <summary>Validates the documented letter/underscore then letter/digit/underscore name grammar.</summary>
    /// <param name="value">The proposed property value.</param>
    /// <returns>Whether the name is empty or follows the supported identifier grammar.</returns>
    private static bool IsValidElementName(object? value)
    {
        if (value is not string name)
        {
            return false;
        }

        if (name.Length == 0)
        {
            return true;
        }

        if (name[0] != '_' && !char.IsLetter(name[0]))
        {
            return false;
        }

        foreach (var character in name.AsSpan(1))
        {
            if (character != '_' && !char.IsLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads logical ownership without crossing a visual-only template boundary.</summary>
    /// <param name="current">The current lookup object.</param>
    /// <returns>The logical parent or nearest framework inheritance mentor, or null.</returns>
    private static DependencyObject? GetNameScopeParent(DependencyObject current)
    {
        if (LogicalTreeHelper.GetParent(current) is { } parent)
        {
            return parent;
        }

        var mentor = current.InheritanceContext;
        var cycle = new NameScopeCycleGuard(mentor);
        while (mentor is not null)
        {
            if (mentor is FrameworkElement or FrameworkContentElement)
            {
                return mentor;
            }

            mentor = mentor.InheritanceContext;
            cycle.Advance(mentor);
        }

        return null;
    }

    /// <summary>Counts the initial route before any attached-scope value callbacks can change it.</summary>
    /// <param name="owner">The starting lookup object.</param>
    /// <returns>The representable number of objects on the initial route.</returns>
    private static int CountNameScopeAncestors(DependencyObject owner)
    {
        var count = 0;
        var cycle = new NameScopeCycleGuard(owner);
        DependencyObject? current = owner;
        while (current is not null)
        {
            if (count == int.MaxValue)
            {
                throw new InvalidOperationException("The name-scope ancestry exceeds the representable traversal budget.");
            }

            count++;
            current = GetNameScopeParent(current);
            cycle.Advance(current);
        }

        return count;
    }

    /// <summary>Retargets the optional weak namescope observer after attachment changes.</summary>
    private void UpdateAttachedNameScopeSubscription()
    {
        if (AttachedNameScopeSubscriptions.TryGetValue(this, out var previous))
        {
            previous.Detach();
            _ = AttachedNameScopeSubscriptions.Remove(this);
        }

        if (NameScope.GetNameScope(this) is NameScope scope)
        {
            AttachedNameScopeSubscriptions.Add(this, new(this, scope));
        }

        NotifyNamesChanged();
    }

    /// <summary>Notifies lookup observers in the affected ancestor scopes.</summary>
    private void NotifyNamesChanged()
    {
        for (Visual? visual = this; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is FrameworkElement element)
            {
                element.NamesChanged?.Invoke(element, EventArgs.Empty);
            }
        }
    }

    /// <summary>Detects a stable ownership cycle without allocating per-lookup ancestry storage.</summary>
    private struct NameScopeCycleGuard
    {
        /// <summary>The growth factor for the bounded ownership-cycle comparison segment.</summary>
        private const int NameScopeCycleGrowthFactor = 2;

        /// <summary>The beginning of the current exponentially growing comparison segment.</summary>
        private DependencyObject? _checkpoint;

        /// <summary>The current comparison segment length.</summary>
        private int _length;

        /// <summary>The maximum length of the current comparison segment.</summary>
        private int _power;

        /// <summary>Initializes a new instance of the <see cref="NameScopeCycleGuard"/> struct.</summary>
        /// <param name="start">The first observed ownership object.</param>
        internal NameScopeCycleGuard(DependencyObject? start)
        {
            _checkpoint = start;
            _length = 0;
            _power = 1;
        }

        /// <summary>Checks one transition without rereading an ownership getter.</summary>
        /// <param name="current">The next observed ownership object.</param>
        internal void Advance(DependencyObject? current)
        {
            if (current is null)
            {
                return;
            }

            if (ReferenceEquals(current, _checkpoint))
            {
                throw new InvalidOperationException("The name-scope ancestry contains a cycle.");
            }

            _length++;
            if (_length != _power)
            {
                return;
            }

            _checkpoint = current;
            _length = 0;
            _power = _power <= int.MaxValue / NameScopeCycleGrowthFactor ? _power * NameScopeCycleGrowthFactor : int.MaxValue;
        }
    }

    /// <summary>Keeps an attached scope observable without retaining its owner from that scope.</summary>
    private sealed class NameScopeSubscription
    {
        /// <summary>The weak scope owner.</summary>
        private readonly WeakReference<FrameworkElement> _owner;

        /// <summary>The currently observed scope.</summary>
        private readonly NameScope _scope;

        /// <summary>The delegate held alive for the lifetime of this subscription.</summary>
        private readonly EventHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="NameScopeSubscription"/> class.</summary>
        /// <param name="owner">The attaching framework element.</param>
        /// <param name="scope">The attached scope.</param>
        internal NameScopeSubscription(FrameworkElement owner, NameScope scope)
        {
            _owner = new(owner);
            _scope = scope;
            _handler = Changed;
            scope.AddChangedListener(_handler);
        }

        /// <summary>Stops observing the previous attachment.</summary>
        internal void Detach() => _scope.RemoveChangedListener(_handler);

        /// <summary>Delivers a scope change on the owner's dispatcher.</summary>
        /// <param name="sender">The changed scope.</param>
        /// <param name="args">The change event arguments.</param>
        private void Changed(object? sender, EventArgs args)
        {
            if (!_owner.TryGetTarget(out var owner))
            {
                Detach();
                return;
            }

            if (owner.CheckAccess())
            {
                if (ReferenceEquals(NameScope.GetNameScope(owner), _scope))
                {
                    owner.NotifyNamesChanged();
                }

                return;
            }

            // NameScope itself is not a DispatcherObject. Deliver UI observations on the owner's dispatcher.
            var dispatcher = owner.Dispatcher;
            if (dispatcher.HasShutdownStarted)
            {
                return;
            }

            try
            {
                _ = dispatcher.BeginInvoke(DeliverChange);
            }
            catch (InvalidOperationException) when (dispatcher.HasShutdownStarted)
            {
                // A retained standalone scope remains usable while its former UI dispatcher shuts down.
            }
        }

        /// <summary>Rechecks the current attachment when queued work reaches its owner.</summary>
        private void DeliverChange() => Changed(null, EventArgs.Empty);
    }
}
