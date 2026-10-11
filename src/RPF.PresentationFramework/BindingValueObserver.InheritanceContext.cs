// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves nonvisual bindings through their framework inheritance-context mentor.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Resolves the captured explicit source or the current framework mentor's DataContext.</summary>
    /// <returns>The current root source.</returns>
    private object? ResolveNonvisualSource()
    {
        if (_binding.RelativeSource?.Mode == RelativeSourceMode.Self)
        {
            return _target;
        }

        if (!_usesNonvisualContext)
        {
            return _nonvisualSource;
        }

        return _usesContentParentContext ? _contentParentContext!.ReadSource() : ResolveMentoredSource();
    }

    /// <summary>Resolves the source of a mentored nonvisual target from the mentor.</summary>
    /// <returns>The mentor's DataContext, the named element or the relative source, or null while it is unavailable.</returns>
    private object? ResolveMentoredSource()
    {
        var current = FindCachedMentor();
        if (current is not null)
        {
            SetNonvisualMentor(current);
        }

        _lookupRoot = FrameworkMentorResolver.FindLookupRoot(current);
        if (!string.IsNullOrEmpty(_binding.ElementName))
        {
            return _lookupRoot is null ? null : ResolveElementName(_binding.ElementName);
        }

        return _binding.RelativeSource is { } relative
            ? ResolveMentoredRelativeSource(relative, current)
            : (current ?? _nonvisualMentor) switch
            {
                FrameworkElement element => element.DataContext,
                FrameworkContentElement contentElement => contentElement.DataContext,
                _ => null,
            };
    }

    /// <summary>Gets the mentor from the per-target cache, which only an inheritance-context change invalidates.</summary>
    /// <returns>The nearest framework element or content element, or null.</returns>
    private DependencyObject? FindCachedMentor()
    {
        if (!_mentorCacheValid)
        {
            _cachedMentor = FrameworkMentorResolver.Find(_target);
            _mentorCacheValid = true;
        }

        return _cachedMentor;
    }

    /// <summary>Resolves a relative source of a nonvisual target through its mentor.</summary>
    /// <param name="relative">The relative source selection.</param>
    /// <param name="mentor">The current mentor, or null while the target has none.</param>
    /// <returns>The selected source, or null while it is unavailable.</returns>
    private object? ResolveMentoredRelativeSource(RelativeSource relative, DependencyObject? mentor)
    {
        if (WalksInheritanceAncestors)
        {
            return ResolveRelativeSource();
        }

        if (mentor is null)
        {
            ClearRelativeSubscriptions();
            return null;
        }

        if (relative.Mode == RelativeSourceMode.TemplatedParent)
        {
            ClearRelativeSubscriptions();
            return (mentor as FrameworkElement)?.TemplatedParent;
        }

        return _lookupRoot is null ? null : ResolveRelativeSource();
    }

    /// <summary>Drops every cached mentor-dependent resolution after the inheritance context of the target changed.</summary>
    /// <param name="sender">The target whose context changed.</param>
    /// <param name="args">The change arguments.</param>
    private void OnTargetInheritanceContextChanged(object? sender, EventArgs args)
    {
        _mentorCacheValid = false;
        _cachedMentor = null;
        if (_ancestorSource is not null || _previousDataAttached)
        {
            _ancestorSource = null;
            ClearRelativeSubscriptions();
        }

        RequestChange();
    }

    /// <summary>Moves DataContext observation to the currently resolved framework mentor.</summary>
    /// <param name="mentor">The new mentor, or null while detached.</param>
    private void SetNonvisualMentor(DependencyObject? mentor)
    {
        if (ReferenceEquals(_nonvisualMentor, mentor))
        {
            return;
        }

        if (_nonvisualMentor is FrameworkElement previousElement)
        {
            previousElement.DataContextChanged -= ContextChanged;
        }
        else if (_nonvisualMentor is FrameworkContentElement previousContentElement)
        {
            previousContentElement.DataContextChanged -= ContextChanged;
        }

        _nonvisualMentor = mentor;
        if (!UsesMentorDataContext)
        {
            return;
        }

        if (mentor is FrameworkElement element)
        {
            element.DataContextChanged += ContextChanged;
        }
        else if (mentor is FrameworkContentElement contentElement)
        {
            contentElement.DataContextChanged += ContextChanged;
        }
    }

    /// <summary>Refreshes a captured parent while retaining the native initial transfer during context reentry.</summary>
    private void RefreshContentParentSource()
    {
        var context = _contentParentContext ??= new(this);
        context.IsReading = true;
        try
        {
            RefreshCore();
        }
        finally
        {
            context.IsReading = false;
        }

        if (!context.RefreshPending || _disposed)
        {
            return;
        }

        var value = Value;
        for (var pass = 0; context.RefreshPending && !_disposed; pass++)
        {
            if (pass == ContentParentContext.RefreshPassLimit)
            {
                throw new InvalidOperationException("Content binding context changes did not settle during source resolution.");
            }

            context.RefreshPending = false;
            context.IsReading = true;
            try
            {
                RefreshCore();
            }
            finally
            {
                context.IsReading = false;
            }
        }

        if (_disposed)
        {
            return;
        }

        Value = value;
    }

    /// <summary>Retains the selected parent without letting a parent event retain the bound content.</summary>
    /// <param name="observer">The expression's source observer.</param>
    private sealed class ContentParentContext(BindingValueObserver observer) : IDisposable
    {
        /// <summary>Bounds application getters that keep replacing the initial context.</summary>
        internal const int RefreshPassLimit = 32;

        /// <summary>References the source observer weakly from parent events and queued retry work.</summary>
        private readonly WeakReference<BindingValueObserver> _observer = new(observer);

        /// <summary>References the framework parent selected by the successful attachment.</summary>
        private WeakReference<DependencyObject>? _parent;

        /// <summary>Distinguishes a captured source route from its first or deferred attachment attempt.</summary>
        private bool _initialized;

        /// <summary>Prevents queued source work from reviving a detached expression.</summary>
        private bool _disposed;

        /// <summary>Gets or sets whether an application source getter is currently running.</summary>
        internal bool IsReading { get; set; }

        /// <summary>Gets or sets whether initial context reentry requires a new root after the current read.</summary>
        internal bool RefreshPending { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            _disposed = true;
            if (_parent?.TryGetTarget(out var parent) == true)
            {
                Unsubscribe(parent);
            }

            _parent = null;
        }

        /// <summary>Reads the captured parent's context, retaining a live source after the parent is collected.</summary>
        /// <returns>The selected parent context or the previously resolved root.</returns>
        internal object? ReadSource()
        {
            if (!_observer.TryGetTarget(out var owner) || _disposed)
            {
                return null;
            }

            if (!_initialized)
            {
                return Attach(owner, false);
            }

            return _parent?.TryGetTarget(out var parent) == true
                ? parent.GetValue(FrameworkContentElement.DataContextProperty)
                : owner.Root;
        }

        /// <summary>Distinguishes an explicit null context from inherited or metadata default null.</summary>
        /// <param name="parent">The potential context source.</param>
        /// <returns>Whether the parent owns a context value or modifier.</returns>
        private static bool HasExplicitContext(DependencyObject parent)
        {
            var source = parent.ReadValueSource(FrameworkContentElement.DataContextProperty, out var modifiers);
            return source != BaseValueSourceInternal.Inherited &&
                (source != BaseValueSourceInternal.Default || modifiers.IsExpression || modifiers.IsAnimated || modifiers.IsCoerced || modifiers.IsCurrent);
        }

        /// <summary>Selects a parent only during attachment, keeping later reparenting independent of this binding.</summary>
        /// <param name="owner">The live source observer.</param>
        /// <param name="lastChance">Whether this is the final deferred attachment attempt.</param>
        /// <returns>The selected parent's current data context.</returns>
        private object? Attach(BindingValueObserver owner, bool lastChance)
        {
            _initialized = true;
            var parent = ((FrameworkContentElement)owner._target).GetContentContextParent();
            var value = parent?.GetValue(FrameworkContentElement.DataContextProperty);
            if (parent is not null && (value is not null || lastChance || HasExplicitContext(parent)))
            {
                _parent = new(parent);
                Subscribe(parent);
            }
            else if (!lastChance)
            {
                _ = owner._target.Dispatcher.BeginInvoke(RetryAttachment, Threading.DispatcherPriority.DataBind);
            }

            return value;
        }

        /// <summary>Attempts deferred attachment after synchronous construction and parent changes have completed.</summary>
        private void RetryAttachment()
        {
            if (_disposed || !_observer.TryGetTarget(out var owner) || owner._disposed)
            {
                return;
            }

            _ = Attach(owner, true);
            owner.RequestChange();
        }

        /// <summary>Subscribes only the captured framework parent's context identity.</summary>
        /// <param name="parent">The captured source.</param>
        private void Subscribe(DependencyObject parent)
        {
            if (parent is FrameworkContentElement content)
            {
                content.DataContextChanged += ParentContextChanged;
            }
            else if (parent is FrameworkElement element)
            {
                element.DataContextChanged += ParentContextChanged;
            }

            if (!_disposed)
            {
                return;
            }

            Unsubscribe(parent);
        }

        /// <summary>Retires a captured parent handler without evaluating its context.</summary>
        /// <param name="parent">The previously captured source.</param>
        private void Unsubscribe(DependencyObject parent)
        {
            if (parent is FrameworkContentElement content)
            {
                content.DataContextChanged -= ParentContextChanged;
            }
            else if (parent is FrameworkElement element)
            {
                element.DataContextChanged -= ParentContextChanged;
            }
        }

        /// <summary>Updates a resolved source while preserving the first in-flight content transfer.</summary>
        /// <param name="sender">The captured context producer.</param>
        /// <param name="args">The committed context change.</param>
        private void ParentContextChanged(object? sender, DependencyPropertyChangedEventArgs args)
        {
            if (_disposed || !_observer.TryGetTarget(out var owner) || owner._disposed)
            {
                Dispose();
                return;
            }

            if (owner._target.PeekLocalExpression(FrameworkContentElement.DataContextProperty) is BindingExpression { HasAcceptedLocalBase: false })
            {
                if (IsReading)
                {
                    RefreshPending = true;
                }
                else
                {
                    owner.Refresh();
                }

                return;
            }

            owner.RequestChange();
        }
    }
}
