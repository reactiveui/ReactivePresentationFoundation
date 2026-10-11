// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains a resource key and publishes its current value through an owned local slot.</summary>
/// <param name="resourceKey">The resource key to resolve.</param>
[TypeConverter(typeof(Markup.ResourceReferenceExpressionConverter))]
internal sealed class ResourceReferenceExpression(object resourceKey) : Expression
{
    /// <summary>The property acquired on the first assignment.</summary>
    private DependencyProperty? _property;

    /// <summary>The accepted or provisional uncoerced value.</summary>
    private object? _value;

    /// <summary>Whether a transfer has crossed the raw acceptance boundary.</summary>
    private bool _accepted;

    /// <summary>The weak application resource notification for targets without an element scope.</summary>
    private EventHandler? _resourceChanged;

    /// <summary>The weak, key-filtered invalidation callback.</summary>
    private EventHandler? _resourceInvalidating;

    /// <summary>The inheritance-context notification owned by a nonframework target.</summary>
    private EventHandler? _inheritanceContextChanged;

    /// <summary>The immutable scope snapshot from the last resolution attempt.</summary>
    private volatile ResourceDictionary[] _scopes = [];

    /// <summary>Whether a relevant mutation requires a new source request.</summary>
    private volatile bool _resourceInvalid = true;

    /// <summary>Whether the last resource permitted caching.</summary>
    private bool _canCache;

    /// <summary>The number of resolutions that published a value, so caches can tell a reused resolution from a newer one.</summary>
    private ulong _revision;

    /// <summary>Counts all active resolutions so effective reads cannot recursively start another resolution.</summary>
    private int _refreshDepth;

    /// <summary>Prevents callback reads from starting a source request with a partial scope selection.</summary>
    private bool _capturingScopes;

    /// <summary>The weak system palette subscription for this target.</summary>
    private EventHandler? _systemColorsChanged;

    /// <summary>Gets the original key used to recreate the dynamic resource extension.</summary>
    internal object ResourceKey => resourceKey;

    /// <summary>Gets whether a read must use the currently accepted value while a resolution is active.</summary>
    internal bool IsRefreshingResource => _refreshDepth != 0;

    /// <summary>Gets whether an owner read must observe a pending resource invalidation.</summary>
    internal bool IsResourceInvalid => _resourceInvalid;

    /// <summary>Gets the revision of the published resource while it is resolved and cacheable, or null while it may still change.</summary>
    internal ulong? SettledRevision => _resourceInvalid || !_canCache || _refreshDepth != 0 ? null : _revision;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => true;

    /// <inheritdoc/>
    internal override bool AllowsUnsetBase => true;

    /// <inheritdoc/>
    internal override bool UnsetUsesDefault => true;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _value;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _accepted;

    /// <inheritdoc/>
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(property, _property);

    /// <inheritdoc/>
    internal override bool TryAttachTarget(DependencyObject target, DependencyProperty property)
    {
        if (_property is not null || IsDetached)
        {
            throw new ArgumentException("The resource expression has already been attached.");
        }

        SetExpressionTarget(target);
        _property = property;
        return true;
    }

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value) => _value = value;

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _value = value;
        _accepted = true;
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget() => _property!.EnsureWritable();

    /// <inheritdoc/>
    internal override void InitializeLocalSource()
    {
        var weak = new WeakReference<ResourceReferenceExpression>(this);
        EventHandler? invalidate = null;
        invalidate = (sender, arguments) =>
        {
            if (!weak.TryGetTarget(out var expression))
            {
                ResourceDictionary.Invalidating -= invalidate;
            }
            else
            {
                expression.InvalidateResource(sender as ResourceDictionary, (ResourceMutationEventArgs)arguments);
            }
        };
        SubscribeSystemColors(weak);
        _resourceInvalidating = invalidate;
        ResourceDictionary.Invalidating += invalidate;
        if (ExpressionTarget is FrameworkElement element)
        {
            element.RegisterResourceExpression(_property!, this);
        }
        else
        {
            EventHandler? handler = null;
            handler = (_, _) =>
            {
                if (!weak.TryGetTarget(out var expression))
                {
                    ResourceDictionary.Changed -= handler;
                }
                else if (expression.ExpressionTarget.CheckAccess())
                {
                    _ = expression.RefreshResource();
                }
            };
            _resourceChanged = handler;
            ResourceDictionary.Changed += handler;

            EventHandler contextChanged = (_, _) => RefreshForInheritanceContext(weak);
            _inheritanceContextChanged = contextChanged;
            ExpressionTarget.InheritanceContextChanged += contextChanged;
        }

        _ = RefreshResource();
    }

    /// <summary>Resolves a fresh source request without publishing after replacement or reentrancy.</summary>
    /// <returns>Whether the resolved resource may be cached.</returns>
    internal bool RefreshResource()
    {
        // A scope hook can read the effective target while its implicit style
        // is still being selected. That partial walk cannot become a newer
        // source request. Value hooks remain free to initiate newer resolutions.
        if (_capturingScopes)
        {
            return true;
        }

        _refreshDepth++;
        try
        {
            if (IsDetached)
            {
                return true;
            }

            var capture = CaptureValueRequestState();
            ResourceDictionary[] scopes;
            _capturingScopes = true;
            try
            {
                scopes = CaptureScopes();
            }
            finally
            {
                _capturingScopes = false;
            }

            if (!IsValueRequestCurrent(capture.ValueRequest))
            {
                return true;
            }

            if (!_resourceInvalid && _canCache && Enumerable.SequenceEqual(scopes, _scopes, ReferenceEqualityComparer.Instance))
            {
                return true;
            }

            var request = BeginValueRequest(capture.EffectiveRevision);
            _revision++;
            _scopes = scopes;
            _resourceInvalid = false;
            _canCache = false;
            var value = FindResourceValue(out var canCache, out var found);

            if (IsValueRequestCurrent(request))
            {
                _canCache = canCache;
            }

            ExpressionTarget.SetExpressionValue(_property!, found && value is not null ? value : DependencyProperty.UnsetValue, this, request, false);
            return canCache;
        }
        finally
        {
            _refreshDepth--;
        }
    }

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources()
    {
        if (ExpressionTarget is FrameworkElement element)
        {
            element.UnregisterResourceExpression(_property!, this);
        }

        SystemColorPalette.Changed -= _systemColorsChanged;
        _systemColorsChanged = null;
        ResourceDictionary.Changed -= _resourceChanged;
        _resourceChanged = null;
        ResourceDictionary.Invalidating -= _resourceInvalidating;
        _resourceInvalidating = null;
        ExpressionTarget.InheritanceContextChanged -= _inheritanceContextChanged;
        _inheritanceContextChanged = null;
    }

    /// <inheritdoc/>
    internal override void RefreshValueBeforeRead()
    {
        if (ExpressionTarget is FrameworkElement or FrameworkContentElement || IsRefreshingResource)
        {
            return;
        }

        _ = RefreshResource();
    }

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property)
    {
        var copy = new ResourceReferenceExpression(resourceKey);
        _ = copy.TryAttachTarget(target, property);
        return copy;
    }

    /// <summary>Refreshes one live target without letting its process-wide weak subscriptions capture it.</summary>
    /// <param name="weak">The resource expression's weak identity.</param>
    private static void RefreshForInheritanceContext(WeakReference<ResourceReferenceExpression> weak)
    {
        if (!weak.TryGetTarget(out var expression) || !expression.ExpressionTarget.CheckAccess())
        {
            return;
        }

        expression._resourceInvalid = true;
        _ = expression.RefreshResource();
    }

    /// <summary>Refreshes a palette reference only on its owning dispatcher.</summary>
    private void RefreshSystemColor()
    {
        if (IsDetached)
        {
            return;
        }

        _resourceInvalid = true;
        _ = RefreshResource();
    }

    /// <summary>Subscribes a system resource target without retaining its owner.</summary>
    /// <param name="weak">The expression identity.</param>
    private void SubscribeSystemColors(WeakReference<ResourceReferenceExpression> weak)
    {
        if (resourceKey is not SystemValueResourceKey)
        {
            return;
        }

        EventHandler? paletteChanged = null;
        paletteChanged = (_, _) =>
        {
            if (!weak.TryGetTarget(out var expression))
            {
                SystemColorPalette.Changed -= paletteChanged;
                return;
            }

            var dispatcher = expression.ExpressionTarget.Dispatcher;
            if (dispatcher.HasShutdownStarted)
            {
                return;
            }

            if (dispatcher.CheckAccess())
            {
                expression.RefreshSystemColor();
            }
            else
            {
                _ = dispatcher.BeginInvoke(expression.RefreshSystemColor);
            }
        };
        _systemColorsChanged = paletteChanged;
        SystemColorPalette.Changed += paletteChanged;
    }

    /// <summary>Captures framework, applicable style and application scopes for key-filtered invalidation.</summary>
    /// <returns>The ordered lookup scopes.</returns>
    private ResourceDictionary[] CaptureScopes()
    {
        List<ResourceDictionary> scopes = [];
        var owner = FrameworkMentorResolver.Find(ExpressionTarget);
        var boundary = InheritanceBehavior.Default;
        for (DependencyObject? ancestor = owner;
             ancestor is not null;
             ancestor = InheritanceBoundary.GetNextResourceScope(ancestor, out boundary))
        {
            if (ancestor is FrameworkElement element)
            {
                scopes.Add(element.Resources);
            }
            else if (ancestor is FrameworkContentElement content)
            {
                scopes.Add(content.Resources);
            }

            FrameworkElement.GetResourceLookupStyle(owner!, ancestor, _property)?.CaptureResourceScopes(scopes);
            FrameworkElement.GetResourceLookupTemplate(owner!, ancestor, _property)?.CaptureResourceScopes(scopes);
        }

        if (InheritanceBoundary.IncludesApplicationResources(boundary) && Application.CurrentOrNull is { } application)
        {
            scopes.Add(application.Resources);
        }

        return [.. scopes];
    }

    /// <summary>Resolves a resource through its target's supported ownership scopes.</summary>
    /// <param name="canCache">Whether the returned value can be cached.</param>
    /// <param name="found">Whether any scope contains the key.</param>
    /// <returns>The resource value or null.</returns>
    private object? FindResourceValue(out bool canCache, out bool found)
    {
        var mentor = FrameworkMentorResolver.Find(ExpressionTarget);
        if (mentor is FrameworkElement element)
        {
            return FrameworkElement.TryFindResource(element, resourceKey, out canCache, out found, _property);
        }

        if (mentor is FrameworkContentElement content)
        {
            return FrameworkElement.TryFindResource(content, resourceKey, out canCache, out found, _property);
        }

        canCache = true;
        object? value = null;
        found = Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out value, out canCache) == true;
        return value;
    }

    /// <summary>Invalidates only matching keys in participating scopes, including equal-value assignments.</summary>
    /// <param name="dictionary">The changed dictionary, or null for an application scope change.</param>
    /// <param name="change">The changed keys or merged scopes.</param>
    private void InvalidateResource(ResourceDictionary? dictionary, ResourceMutationEventArgs change)
    {
        if (dictionary is null)
        {
            _resourceInvalid = true;
            return;
        }

        var scopes = _scopes;
        foreach (var scope in scopes)
        {
            ResourceDictionaryLookupPath path = default;
            if (scope.ContainsScope(dictionary, ref path))
            {
                // Key comparisons can reenter and retire or refresh this expression.
                // Scope membership must be established before calling user key code.
                if (change.Contains(resourceKey) && !IsDetached && ReferenceEquals(scopes, _scopes))
                {
                    _resourceInvalid = true;
                }

                return;
            }
        }
    }
}
