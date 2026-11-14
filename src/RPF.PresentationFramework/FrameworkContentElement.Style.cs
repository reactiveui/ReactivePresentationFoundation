// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Selects exact runtime type styles through the existing framework resource route.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Prevents lookup hooks from recursively selecting an implicit style.</summary>
    private bool _selectingContentStyle;

    /// <summary>Caches selections against resource and actual ownership revisions.</summary>
    private FrameworkElement.ResourceStyleSelectionCache? _contentStyleSelection;

    /// <summary>Protects pending local assignments from internal implicit style publications.</summary>
    private bool _admittingContentStyle;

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
            canCache = !_selectingContentStyle && GetLocalExpression(StyleProperty) is null;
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
            var value = FrameworkElement.TryFindResource(this, GetType(), out canCache, out found, StyleProperty);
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
            if (_hasAppliedContentStyle && ReferenceEquals(_appliedContentStyle, published))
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

    /// <summary>Reuses a cacheable implicit selection only while its published setter layer remains current.</summary>
    /// <returns>Whether the existing style can be used without another scope capture.</returns>
    private bool HasCurrentAppliedImplicitContentStyle()
    {
        if (_contentStyleSelection is not { } selection || !IsReusableContentStyleSelection(selection))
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
        if (selected is Style style)
        {
            style.CollectValues(GetType(), [with(comparer: ReferenceEqualityComparer.Instance)], values);
        }

        Style.RejectBoundValues(values);
        return values;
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
}
