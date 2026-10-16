// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides name lookup and scope change notifications.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the element name without automatically changing registered namescope aliases.</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(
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
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        VerifyAccess();
        if (FindAttachedNameScope() is { } scope)
        {
            scope.UnregisterName(name);
            if (scope is not NameScope)
            {
                NotifyNamesChanged();
            }

            return;
        }

        if (!_names.Remove(name))
        {
            throw new ArgumentException("The name is not registered in this scope.", nameof(name));
        }

        NotifyNamesChanged();
    }

    /// <summary>Finds a name without entering another template's scope.</summary>
    /// <param name="name">The source name.</param>
    /// <param name="templateOwner">The template scope owner.</param>
    /// <returns>The named source, or null when unavailable.</returns>
    internal object? FindBindingName(string name, Control? templateOwner)
    {
        if (NameScope.GetNameScope(this) is { } scope)
        {
            return scope.FindName(name);
        }

        if (_names.TryGetValue(name, out var registered))
        {
            return registered;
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

    /// <summary>Finds the closest explicitly attached namescope in the current parent context.</summary>
    /// <returns>The nearest explicitly attached namescope, or null.</returns>
    private Markup.INameScope? FindAttachedNameScope()
    {
        for (DependencyObject? current = this; current is not null; current = Visual.GetParentContext(current))
        {
            if (NameScope.GetNameScope(current) is { } scope)
            {
                return scope;
            }
        }

        return null;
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
        for (Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is FrameworkElement element)
            {
                element.NamesChanged?.Invoke(element, EventArgs.Empty);
            }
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
