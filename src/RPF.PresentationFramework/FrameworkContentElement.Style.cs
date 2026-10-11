// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Selects exact runtime type styles through the existing framework resource route.</summary>
public partial class FrameworkContentElement
{
    /// <summary>The bindings of the setters of the current style, each evaluated for this element.</summary>
    private Dictionary<Data.BindingBase, StyleBindingProxy>? _contentStyleBindings;

    /// <summary>Follows the properties a setter of the current style binds two-way, so that a value given on top of the style reaches the source.</summary>
    private SetterBindingWriteBack? _contentWriteBack;

    /// <summary>The subscriptions that report when a property a setter binds two-way changes; they last as long as the element.</summary>
    private Dictionary<DependencyProperty, IDisposable>? _contentWriteSubscriptions;

    /// <summary>Prevents lookup hooks from recursively selecting an implicit style.</summary>
    private bool _selectingContentStyle;

    /// <summary>Caches selections against resource and actual ownership revisions.</summary>
    private FrameworkElement.ResourceStyleSelectionCache? _contentStyleSelection;

    /// <summary>Protects pending local assignments from internal implicit style publications.</summary>
    private bool _admittingContentStyle;

    /// <summary>The properties of the current setter layer that come from the theme style of the element rather than from a style of the application.</summary>
    private HashSet<DependencyProperty>? _contentThemeProperties;

    /// <summary>The properties that hold a value of the theme style at present.</summary>
    private HashSet<DependencyProperty>? _themeValueProperties;

    /// <summary>Whether the setter layer that was applied last included the theme style, which an element takes once it is initialized.</summary>
    private bool _contentThemeApplied;

    /// <summary>Prevents setter publications from recursively starting another refresh.</summary>
    private bool _refreshingContentStyle;

    /// <summary>Stores the style whose setter invalidation was most recently accepted.</summary>
    private Style? _appliedContentStyle;

    /// <summary>Tracks whether the published style has begun its setter invalidation.</summary>
    private bool _hasAppliedContentStyle;

    /// <summary>Retains the style accepted by the framework callback independently of dependency storage.</summary>
    private Style? _publishedContentStyle;

    /// <summary>Prevents reads during a style notification from applying a pending dependency value.</summary>
    private int _contentStylePublicationDepth;

    /// <summary>Initializes a new instance of the <see cref="FrameworkContentElement"/> class.</summary>
    public FrameworkContentElement()
    {
        if (StyleProperty.GetMetadata(GetType()).DefaultValue is not Style style)
        {
            return;
        }

        _admittingContentStyle = true;
        try
        {
            PublishContentStyleChange(null, style);
        }
        finally
        {
            _admittingContentStyle = false;
        }
    }

    /// <summary>Gets a value indicating whether a binding of a setter of the style of this element looks for its source in the tree.</summary>
    internal bool HasTreeStyleBindings => _contentStyleBindings is { Count: > 0 } followed && StyleBindingProxy.UsesTreeSource(followed.Keys);

    /// <summary>Gets the reusable weak identity for resource walks through this content element.</summary>
    internal WeakReference<DependencyObject> ResourceScopeIdentity
    {
        get => field ??= new(this);
    }

    /// <summary>Finds the sources of the bindings of this element that look for them in the tree again, after it or an element above it moved.</summary>
    internal void ResolveContentStyleBindingsAgain()
    {
        if (_contentStyleBindings is not { Count: > 0 } followed)
        {
            return;
        }

        var proxies = new List<StyleBindingProxy>();
        foreach (var item in followed)
        {
            if (StyleBindingProxy.UsesTreeSource(item.Key))
            {
                proxies.Add(item.Value);
            }
        }

        foreach (var proxy in proxies)
        {
            proxy.ResolveAgain();
        }
    }

    /// <summary>Reads local or implicit style scopes without publishing dependency property values.</summary>
    /// <returns>The applicable content style.</returns>
    internal Style? ReadResourceLookupStyle() => ReadResourceLookupStyle(out _);

    /// <summary>Reads a resource style and preserves nested dictionary cache permissions.</summary>
    /// <param name="canCache">Whether the complete selection route permits caching.</param>
    /// <returns>The current explicit or implicit style.</returns>
    internal Style? ReadResourceLookupStyle(out bool canCache)
    {
        var selected = SelectContentStyle(out _, out canCache) as Style;
        return HasLocalValue(StyleProperty) ? _publishedContentStyle : selected;
    }

    /// <summary>Publishes the selected implicit style and its setters using existing value layers.</summary>
    internal void RefreshContentStyle()
    {
        if (_refreshingContentStyle || _selectingContentStyle || _admittingContentStyle || _contentStylePublicationDepth != 0)
        {
            return;
        }

        _refreshingContentStyle = true;
        try
        {
            if (GetLocalExpression(StyleProperty) is ResourceReferenceExpression { IsRefreshingResource: false } expression)
            {
                _ = expression.RefreshResource();
            }

            RefreshContentStyleValues();
        }
        finally
        {
            _refreshingContentStyle = false;
        }

        SettleContentTriggers();
    }

    /// <inheritdoc/>
    internal override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
    {
        if (!ReferenceEquals(args.Property, StyleProperty))
        {
            return base.PreparePropertyPublication(args);
        }

        _contentStylePublicationDepth++;
        return this;
    }

    /// <inheritdoc/>
    internal override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
    {
        if (!ReferenceEquals(args.Property, StyleProperty))
        {
            base.ReleasePropertyPublication(args, token, committed);
            return;
        }

        _contentStylePublicationDepth--;
    }

    /// <summary>Responds after an effective style and its setters change.</summary>
    /// <param name="oldStyle">The previous effective style.</param>
    /// <param name="newStyle">The newly effective style.</param>
#nullable disable annotations
    protected internal virtual void OnStyleChanged(Style oldStyle, Style newStyle)
    {
    }
#nullable restore annotations

    /// <summary>Applies the selected setter layer inside the style property notification.</summary>
    /// <param name="oldStyle">The previous committed style.</param>
    /// <param name="newStyle">The committed style for this notification.</param>
    private void PublishContentStyleChange(Style? oldStyle, Style? newStyle)
    {
        _publishedContentStyle = newStyle;
        if (!_hasAppliedContentStyle || !ReferenceEquals(_appliedContentStyle, newStyle))
        {
            var values = CollectContentStyleValues(newStyle);
            _appliedContentStyle = newStyle;
            _hasAppliedContentStyle = true;
            _ = ApplyStyleValues(values, () => ReferenceEquals(_publishedContentStyle, newStyle));
        }

        OnStyleChanged(oldStyle!, newStyle!);
    }

    /// <summary>Selects a local value or the exact runtime type resource, preserving missing metadata.</summary>
    /// <param name="found">Whether implicit lookup found a resource, including null.</param>
    /// <returns>The selected value or metadata fallback.</returns>
    private object? SelectContentStyle(out bool found) => SelectContentStyle(out found, out _);

    /// <summary>Selects a style while honoring dictionary cache permissions.</summary>
    /// <param name="found">Whether lookup found an implicit resource.</param>
    /// <param name="canCache">Whether the complete lookup permits caching.</param>
    /// <returns>The explicit or implicit selection.</returns>
    private object? SelectContentStyle(out bool found, out bool canCache)
    {
        found = false;
        canCache = true;
        if (HasLocalValue(StyleProperty) || _selectingContentStyle)
        {
            canCache = !_selectingContentStyle && FrameworkElement.IsCacheableStyleExpression(GetLocalExpression(StyleProperty));
            return ReadExplicitContentStyle();
        }

        if (_contentStyleSelection is { } cached && cached.IsCurrent())
        {
            found = cached.Found;
            return cached.Value;
        }

        _contentStyleSelection = null;
        var context = new FrameworkElement.ResourceStyleSelectionCache(this);
        _selectingContentStyle = true;
        try
        {
            var value = FrameworkElement.TryFindResource(this, GetType(), out canCache, out found, StyleProperty, isImplicitStyleLookup: true);
            if (HasLocalValue(StyleProperty))
            {
                return ReadExplicitContentStyle();
            }

            value = found ? value : ReadContentStyleFallback();
            canCache &= context.IsCurrent();
            if (canCache)
            {
                context.Value = value;
                context.Found = found;
                _contentStyleSelection = context;
            }

            return value;
        }
        finally
        {
            _selectingContentStyle = false;
        }
    }

    /// <summary>Validates selection before publishing implicit identity and setter layers.</summary>
    private void RefreshContentStyleValues()
    {
        if (HasCurrentAppliedImplicitContentStyle())
        {
            return;
        }

        RefreshContentStyleValuesCore();
    }

    /// <summary>Reselects and publishes the content style when the cached layer cannot be reused.</summary>
    private void RefreshContentStyleValuesCore()
    {
        while (true)
        {
            var parentVersion = _logicalParentVersion;
            var resourceVersion = ResourceDictionary.GetVersion();
            var wasLocal = HasLocalValue(StyleProperty);
            var context = new FrameworkElement.ResourceStyleSelectionCache(this);
            var selected = SelectContentStyle(out var found);
            var values = CollectContentStyleValues(selected);
            bool IsCurrent() => IsContentStyleSelectionCurrent(selected, ref parentVersion, ref resourceVersion, ref wasLocal, ref found, ref context);
            if (!IsCurrent())
            {
                continue;
            }

            if (!HasLocalValue(StyleProperty))
            {
                PublishImplicitContentStyle(selected, found);
                if (!IsCurrent())
                {
                    continue;
                }
            }

            var published = _publishedContentStyle;
            if (IsContentStyleApplied(published))
            {
                return;
            }

            _hasAppliedContentStyle = false;
            if (!ReferenceEquals(selected, published))
            {
                values = CollectContentStyleValues(published);
            }

            if (!ApplyStyleValues(values, () => ReferenceEquals(_publishedContentStyle, published) && IsCurrent()))
            {
                continue;
            }

            _appliedContentStyle = published;
            _hasAppliedContentStyle = true;
            return;
        }
    }

    /// <summary>Tells whether the setters of a style and of the theme style are the ones the element holds.</summary>
    /// <param name="published">The published style.</param>
    /// <returns>Whether nothing has to be applied again.</returns>
    private bool IsContentStyleApplied(Style? published) =>
        _hasAppliedContentStyle && ReferenceEquals(_appliedContentStyle, published) && _contentThemeApplied == _initialization.IsInitialized &&
        ReferenceEquals(_appliedThemeStyle, FindCurrentThemeStyle());

    /// <summary>Reuses a cacheable implicit selection only while its published setter layer remains current.</summary>
    /// <returns>Whether the existing style can be used without another scope capture.</returns>
    private bool HasCurrentAppliedImplicitContentStyle()
    {
        if (_contentStyleSelection is not { } selection || _contentThemeApplied != _initialization.IsInitialized || !IsReusableContentStyleSelection(selection))
        {
            return false;
        }

        var source = ReadStoredStyleValueSource(StyleProperty);
        return !selection.Found || selection.Value is null
            ? source == BaseValueSourceInternal.Unknown
            : source == BaseValueSourceInternal.ImplicitReference &&
                ReferenceEquals(ReadExplicitContentStyle(), selection.Value) &&
                ReadStoredStyleValueSource(StyleProperty) == BaseValueSourceInternal.ImplicitReference &&
                IsReusableContentStyleSelection(selection);
    }

    /// <summary>Checks cached ownership and published identities without invoking value hooks.</summary>
    /// <param name="selection">The implicit selection to validate.</param>
    /// <returns>Whether the applied selection remains reusable.</returns>
    private bool IsReusableContentStyleSelection(FrameworkElement.ResourceStyleSelectionCache selection) =>
        !HasLocalValue(StyleProperty) && GetLocalExpression(StyleProperty) is null &&
        ReferenceEquals(_contentStyleSelection, selection) && selection.IsCurrent() && _hasAppliedContentStyle &&
        ReferenceEquals(selection.Value, _publishedContentStyle) && ReferenceEquals(_appliedContentStyle, _publishedContentStyle);

    /// <summary>Rechecks selection only when callbacks changed its local or resource context.</summary>
    /// <param name="selected">The style whose setters are being applied.</param>
    /// <param name="parentVersion">The last checked ownership revision.</param>
    /// <param name="resourceVersion">The last checked resource revision.</param>
    /// <param name="wasLocal">Whether the last checked selection was local.</param>
    /// <param name="found">Whether the current lookup found an implicit resource.</param>
    /// <param name="context">The captured complete ownership route.</param>
    /// <returns>Whether the selected style still supplies the setter layer.</returns>
    private bool IsContentStyleSelectionCurrent(
        object? selected,
        ref ulong parentVersion,
        ref long resourceVersion,
        ref bool wasLocal,
        ref bool found,
        ref FrameworkElement.ResourceStyleSelectionCache context)
    {
        var isLocal = HasLocalValue(StyleProperty);
        if (isLocal)
        {
            wasLocal = true;
            return ReferenceEquals(selected, ReadExplicitContentStyle());
        }

        if (!wasLocal && parentVersion == _logicalParentVersion && resourceVersion == ResourceDictionary.GetVersion() && context.IsCurrent(allowExpressions: true))
        {
            return true;
        }

        parentVersion = _logicalParentVersion;
        resourceVersion = ResourceDictionary.GetVersion();
        wasLocal = false;
        context = new(this);
        return ReferenceEquals(selected, SelectContentStyle(out found));
    }

    /// <summary>Collects immutable setter definitions before changing effective layers.</summary>
    /// <param name="selected">The selected local or implicit style.</param>
    /// <returns>The validated setter values.</returns>
    private Dictionary<DependencyProperty, object?> CollectContentStyleValues(object? selected)
    {
        var values = new Dictionary<DependencyProperty, object?>();
        var own = new Dictionary<DependencyProperty, object?>();
        if (selected is Style style)
        {
            style.CollectValues(GetType(), [with(comparer: ReferenceEqualityComparer.Instance)], own);
        }

        _contentThemeProperties = null;
        var overrides = ReadLocalValue(OverridesDefaultStyleProperty) is true || (own.TryGetValue(OverridesDefaultStyleProperty, out var flag) && flag is true);
        _themeStyleOverridden = overrides;
        _collectedThemeStyle = null;
        if (_initialization.IsInitialized && !overrides)
        {
            _collectedThemeStyle = Controls.DefaultControlStyle.FindThemeStyle(this);
            _ = Controls.DefaultControlStyle.CollectContentValues(this, [with(comparer: ReferenceEqualityComparer.Instance)], values);
            ObserveContentThemeTriggers(Controls.DefaultControlStyle.FindTriggeredStyle(this));
            _contentThemeTriggers?.CollectValues(values);
            if (values.Count > 0)
            {
                _contentThemeProperties = [.. values.Keys];
            }
        }
        else
        {
            ObserveContentThemeTriggers(null);
        }

        foreach (var item in own)
        {
            values[item.Key] = item.Value;
            _ = _contentThemeProperties?.Remove(item.Key);
        }

        CollectContentTriggerValues(selected as Style);
        ResolveContentStyleBindings(values);
        return values;
    }

    /// <summary>
    /// Replaces the bindings and the resource references among the values of the setters of a style by the values they have for this
    /// element, and stops following the bindings the style no longer uses.
    /// </summary>
    /// <param name="values">The values of the setters.</param>
    private void ResolveContentStyleBindings(Dictionary<DependencyProperty, object?> values)
    {
        _contentWriteBack?.Clear();
        HashSet<Data.BindingBase>? active = null;
        ResolveContentStyleBindings(values, ref active);
        ResolveContentStyleBindings(_contentTriggerValues, ref active);
        RetireContentStyleBindings(active);
    }

    /// <summary>Replaces the bindings and the resource references in one layer of values.</summary>
    /// <param name="values">The values of the layer.</param>
    /// <param name="active">The bindings in use, which is created when the first one is found.</param>
    private void ResolveContentStyleBindings(Dictionary<DependencyProperty, object?> values, ref HashSet<Data.BindingBase>? active)
    {
        List<(DependencyProperty Property, object? Value)>? resolved = null;
        foreach (var item in values)
        {
            if (item.Value is Data.BindingBase binding)
            {
                _ = (active ??= [with(comparer: ReferenceEqualityComparer.Instance)]).Add(binding);
                (resolved ??= []).Add((item.Key, ReadContentStyleBinding(item.Key, binding)));
            }
            else if (item.Value is DynamicResourceExtension reference)
            {
                (resolved ??= []).Add((item.Key, ReadContentStyleResource(item.Key, reference)));
            }
        }

        foreach (var (property, value) in resolved ?? [])
        {
            values[property] = value;
        }
    }

    /// <summary>Collects and applies the values of the current style again, after a binding of one of its setters changed.</summary>
    private void RefreshBoundContentStyleValues()
    {
        if (_refreshingContentStyle || _selectingContentStyle || _admittingContentStyle || _contentStylePublicationDepth != 0)
        {
            return;
        }

        _refreshingContentStyle = true;
        try
        {
            // The style is the same one, but its values are not: apply them again.
            _hasAppliedContentStyle = false;
            RefreshContentStyleValuesCore();
        }
        finally
        {
            _refreshingContentStyle = false;
        }

        SettleContentTriggers();
    }

    /// <summary>Finds the resource a setter refers to from the place of this element in the tree.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="reference">The resource reference.</param>
    /// <returns>The resource, or the default value of the property when it is missing or unsuitable.</returns>
    private object? ReadContentStyleResource(DependencyProperty property, DynamicResourceExtension reference)
    {
        var resource = reference.ResourceKey is { } key ? TryFindResource(key) : null;
        return resource is not null && property.IsValidValue(resource) ? resource : property.GetMetadata(this).DefaultValue;
    }

    /// <summary>Reads the value a binding of a setter has for this element, and starts following the binding when it is new.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding.</param>
    /// <returns>A value the property accepts: the value of the binding, converted as a binding converts by default, or else the default value.</returns>
    private object? ReadContentStyleBinding(DependencyProperty property, Data.BindingBase binding)
    {
        _contentStyleBindings ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        ref var proxy = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_contentStyleBindings, binding, out _);
        proxy ??= StyleBindingProxy.Create(this, binding, RefreshBoundContentStyleValues);
        var read = ConvertContentStyleValue(property, proxy.Value);
        TrackContentStyleWrite(property, binding, proxy, read);
        return read;
    }

    /// <summary>Gives the value of a binding to a property: the value itself, or the value converted as a binding converts by default, or else the default.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="value">The value of the binding.</param>
    /// <returns>A value the property accepts.</returns>
    private object? ConvertContentStyleValue(DependencyProperty property, object? value)
    {
        if (property.IsValidValue(value))
        {
            return value;
        }

        var converted = Data.DefaultValueConverter.Convert(value, property.PropertyType, Globalization.CultureInfo.CurrentCulture);
        return !ReferenceEquals(converted, DependencyProperty.UnsetValue) && property.IsValidValue(converted) ? converted : property.GetMetadata(this).DefaultValue;
    }

    /// <summary>Remembers a property a setter binds two-way, so that a value given on top of the style reaches the source.</summary>
    /// <param name="property">The property the setter sets.</param>
    /// <param name="binding">The binding of the setter.</param>
    /// <param name="proxy">The proxy that evaluates the binding.</param>
    /// <param name="value">The value read from the source.</param>
    private void TrackContentStyleWrite(DependencyProperty property, Data.BindingBase binding, StyleBindingProxy proxy, object? value)
    {
        if (!proxy.TryGetWriteTransfer(out var mode, out var trigger))
        {
            _contentWriteBack?.Untrack(this, property);
            return;
        }

        _contentWriteBack ??= new(SetterBindingWriteBack.IsStyleLayer, WriteContentStyleBinding);
        if (!_contentWriteBack.Track(this, property, binding, mode, trigger, value))
        {
            return;
        }

        ObserveContentWrite(property);
    }

    /// <summary>Starts to follow the changes of a property a setter binds two-way. Unlike a property change callback, this also reports the physical text of a Run.</summary>
    /// <param name="property">The property.</param>
    private void ObserveContentWrite(DependencyProperty property)
    {
        _contentWriteSubscriptions ??= [];
        if (_contentWriteSubscriptions.Count == 0)
        {
            LostKeyboardFocus += OnContentWriteFocusLost;
        }

        if (_contentWriteSubscriptions.ContainsKey(property))
        {
            return;
        }

        _contentWriteSubscriptions.Add(property, ObserveValue(property).Subscribe(new ContentWriteObserver(this, property)));
    }

    /// <summary>Writes the values that waited for this element to lose the keyboard focus.</summary>
    /// <param name="sender">The element.</param>
    /// <param name="e">The event data.</param>
    private void OnContentWriteFocusLost(object sender, KeyboardFocusChangedEventArgs e) =>
        _contentWriteBack?.Changed(this, UIElement.IsKeyboardFocusWithinProperty, false);

    /// <summary>Writes a value of this element to the source of a setter binding, through the proxy that evaluates the binding.</summary>
    /// <param name="element">The element, which is this one.</param>
    /// <param name="property">The property of the element the value is of.</param>
    /// <param name="binding">The binding.</param>
    /// <param name="value">The value of the element.</param>
    private void WriteContentStyleBinding(DependencyObject element, DependencyProperty property, Data.BindingBase binding, object? value)
    {
        if (_contentStyleBindings is null || !_contentStyleBindings.TryGetValue(binding, out var proxy))
        {
            return;
        }

        proxy.Write(value);
    }

    /// <summary>Stops following the bindings no setter of the current style uses.</summary>
    /// <param name="active">The bindings of the current style, or null when it has none.</param>
    private void RetireContentStyleBindings(HashSet<Data.BindingBase>? active)
    {
        if (_contentStyleBindings is not { Count: > 0 } followed)
        {
            return;
        }

        List<Data.BindingBase>? retired = null;
        foreach (var binding in followed.Keys)
        {
            if (active?.Contains(binding) != true)
            {
                (retired ??= []).Add(binding);
            }
        }

        foreach (var binding in retired ?? [])
        {
            if (followed.Remove(binding, out var proxy))
            {
                proxy.Dispose();
            }
        }
    }

    /// <summary>Stores found resources, including null, and removes a stale layer on a miss.</summary>
    /// <param name="selected">The validated implicit candidate.</param>
    /// <param name="found">Whether the exact type key was found.</param>
    private void PublishImplicitContentStyle(object? selected, bool found)
    {
        if (!found || selected is null)
        {
            ClearExistingImplicitContentStyle();
        }
        else if (!ReferenceEquals(ReadExplicitContentStyle(), selected) || ReadStoredStyleValueSource(StyleProperty) != BaseValueSourceInternal.ImplicitReference)
        {
            SetStyleValue(StyleProperty, selected, BaseValueSourceInternal.ImplicitReference);
        }
    }

    /// <summary>Removes an existing implicit style without manufacturing a write for an absent layer.</summary>
    private void ClearExistingImplicitContentStyle()
    {
        if (ReadStoredStyleValueSource(StyleProperty) == BaseValueSourceInternal.Unknown)
        {
            return;
        }

        ClearStyleValue(StyleProperty);
    }

    /// <summary>Passes a change of a property a setter binds two-way on to the tracker.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="property">The property.</param>
    private sealed class ContentWriteObserver(FrameworkContentElement owner, DependencyProperty property) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => owner._contentWriteBack?.Changed(owner, property, value);

        /// <inheritdoc/>
        public void OnError(Exception error)
        {
        }

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}
