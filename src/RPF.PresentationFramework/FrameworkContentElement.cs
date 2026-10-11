// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides named, parented nonvisual framework content.</summary>
[Markup.RuntimeNameProperty(nameof(Name))]
[Markup.UsableDuringInitialization(true)]
[Markup.XmlLangProperty(nameof(Language))]
public partial class FrameworkContentElement : ContentElement, IParentContext
{
    /// <summary>Identifies the inherited data context.</summary>
#nullable disable annotations
    public static readonly DependencyProperty DataContextProperty = FrameworkElement.DataContextProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
#nullable restore annotations

    /// <summary>Identifies the content style.</summary>
    public static readonly DependencyProperty StyleProperty = FrameworkElement.StyleProperty.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Identifies the arbitrary application data associated with this content.</summary>
    public static readonly DependencyProperty TagProperty = FrameworkElement.TagProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the explanatory content property.</summary>
    public static readonly DependencyProperty ToolTipProperty = Controls.ToolTipService.ToolTipProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null));

    /// <summary>Stores style tracking and inherited requests only when content uses them.</summary>
    private ContentContextState? _contentContext;

    /// <summary>Defers ownership callbacks until collection relationships are committed.</summary>
    private int _parentNotificationDepth;

    /// <summary>Fences captured contexts across logical ownership and document fallback source changes.</summary>
    private ulong _logicalParentVersion;

    /// <summary>Retains the removed false gate while one atomic logical transfer is current.</summary>
    private bool _previousEnabledParentDisabled;

    /// <summary>Gets or sets the explicit or implicit content style.</summary>
    public Style? Style
    {
        get
        {
            if (Dispatcher.CheckAccess())
            {
                RefreshContentStyle();
            }

            return _publishedContentStyle;
        }

        set => SetValue(StyleProperty, value);
    }

    /// <summary>Gets or sets an arbitrary object associated with this content.</summary>
    public object? Tag { get => GetValue(TagProperty); set => SetValue(TagProperty, value); }

    /// <summary>Gets or sets the explanatory content displayed in a tool tip.</summary>
    [ComponentModel.Bindable(true)]
    [ComponentModel.Category("Appearance")]
    public object? ToolTip { get => GetValue(ToolTipProperty); set => SetValue(ToolTipProperty, value); }

    /// <summary>Gets the owning content element.</summary>
    public DependencyObject? Parent
    {
        get;
        internal set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            var oldParent = field;
            _previousEnabledParentDisabled = oldParent is not null && value is not null &&
                oldParent.ReadStoredEffectiveValue(IsEnabledProperty, true) is false;
            field = value;
            _logicalParentVersion = unchecked(_logicalParentVersion + 1);
            if (_parentNotificationDepth != 0)
            {
                return;
            }

            PublishParentChange((oldParent, value, _logicalParentVersion));
        }
    }

    /// <summary>Gets the document or framework logical context using the existing parent model.</summary>
    DependencyObject? IParentContext.LogicalParentContext => Parent;

    /// <summary>Gets the current logical-context revision.</summary>
    internal ulong LogicalParentVersion => _logicalParentVersion;

    /// <summary>Reserves one parent-dependent inherited request before callbacks run.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <returns>The actual parent and request revisions.</returns>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) BeginInheritedValueUpdate(DependencyProperty property)
    {
        VerifyAccess();
        var requests = (_contentContext ??= new()).InheritedRequests ??= [];
        _ = requests.TryGetValue(property, out var revision);
        revision.RequestVersion = unchecked(revision.RequestVersion + 1);
        requests[property] = revision;
        return (_logicalParentVersion, revision.RequestVersion, revision.SourceVersion);
    }

    /// <summary>Reads current inherited request authority without allocating inactive state.</summary>
    /// <param name="property">The inherited property identity.</param>
    /// <returns>The actual parent and request revisions.</returns>
    internal override (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion) ReadInheritedValueContext(DependencyProperty property)
    {
        var revision = _contentContext?.InheritedRequests?.GetValueOrDefault(property) ?? default;
        return (_logicalParentVersion, revision.RequestVersion, revision.SourceVersion);
    }

    /// <summary>Lets a newer inherited source cancel only its pending effective publication.</summary>
    /// <param name="property">The changed inherited identity.</param>
    internal override void InvalidateInheritedValueRequest(DependencyProperty property)
    {
        base.InvalidateInheritedValueRequest(property);
        if (property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        var requests = (_contentContext ??= new()).InheritedRequests ??= [];
        _ = requests.TryGetValue(property, out var revision);
        revision.SourceVersion = unchecked(revision.SourceVersion + 1);
        requests[property] = revision;
    }

    /// <summary>Commits logical ownership before publishing collection callbacks.</summary>
    /// <param name="parent">The new logical owner.</param>
    /// <returns>The immutable ownership transition retained until publication.</returns>
    internal (DependencyObject? OldParent, DependencyObject? Parent, ulong Version) SetParentWithoutNotification(DependencyObject? parent)
    {
        if (parent is TextBlock { AccessTextOwner: { } accessText })
        {
            parent = accessText;
        }

        if (this is Documents.TableCell or Documents.TableRow or Documents.TableRowGroup)
        {
            Documents.FlowTableGrid.NoteChange();
        }

        var oldParent = Parent;
        _parentNotificationDepth++;
        try
        {
            Parent = parent;
        }
        finally
        {
            _parentNotificationDepth--;
        }

        return (oldParent, Parent, _logicalParentVersion);
    }

    /// <summary>Publishes an ownership change after every collection relationship is committed.</summary>
    /// <param name="change">The exact committed transition, including its previous owner.</param>
    internal void PublishParentChange((DependencyObject? OldParent, DependencyObject? Parent, ulong Version) change)
    {
        if (!IsEnabledLogicalOwnershipCurrent(change.Parent, change.Version))
        {
            return;
        }

        OnParentChanged();

        if (!IsEnabledLogicalOwnershipCurrent(change.Parent, change.Version))
        {
            return;
        }

        CompleteInitialization();
        if (!IsEnabledLogicalOwnershipCurrent(change.Parent, change.Version))
        {
            return;
        }

        RefreshEnabledLogicalParent(change);
    }

    /// <inheritdoc/>
    /// <param name="dp">The property identity.</param>
    /// <param name="value">The requested local value.</param>
#nullable disable annotations
    protected override void SetValueCore(DependencyProperty dp, object value)
#nullable restore annotations
    {
        if (!ReferenceEquals(dp, StyleProperty) && value is not ResourceReferenceExpression)
        {
            base.SetValueCore(dp, value);
            return;
        }

        if (value is Style style)
        {
            Dictionary<DependencyProperty, object?> admitted = [];
            style.CollectValues(GetType(), [with(comparer: ReferenceEqualityComparer.Instance)], admitted);
        }

        var previousAdmission = _admittingContentStyle;
        _admittingContentStyle = true;
        try
        {
            base.SetValueCore(dp, value);
        }
        finally
        {
            _admittingContentStyle = previousAdmission;
        }

        RefreshContentStyle();
    }

    /// <inheritdoc/>
    /// <param name="dp">The property identity.</param>
#nullable disable annotations
    protected override void ClearValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        if (!ReferenceEquals(dp, StyleProperty))
        {
            base.ClearValueCore(dp);
            return;
        }

        var previousAdmission = _admittingContentStyle;
        _admittingContentStyle = true;
        try
        {
            base.ClearValueCore(dp);
        }
        finally
        {
            _admittingContentStyle = previousAdmission;
        }

        RefreshContentStyle();
    }

    /// <summary>Refreshes context-dependent values after logical ownership changes.</summary>
    protected virtual void OnParentChanged()
    {
        RefreshContentContext();
        StyleBindingProxy.NotifyParentChanged(this);
    }

    /// <summary>Replaces style setters until a callback selects a different style.</summary>
    /// <param name="values">The validated effective style setters.</param>
    /// <param name="isCurrent">Whether callbacks have preserved the selected style.</param>
    /// <returns>Whether every setter belongs to the still-current selection.</returns>
    private bool ApplyStyleValues(Dictionary<DependencyProperty, object?> values, Func<bool> isCurrent)
    {
        var styledProperties = (_contentContext ??= new()).StyledProperties ??= [];
        var previousProperties = new DependencyProperty[styledProperties.Count];
        styledProperties.CopyTo(previousProperties);
        foreach (var property in previousProperties)
        {
            if (!values.ContainsKey(property))
            {
                _ = styledProperties.Remove(property);
                _ = _themeValueProperties?.Remove(property);
                var clearing = IsApplyingStyleValue;
                IsApplyingStyleValue = true;
                try
                {
                    ClearStyleValue(property);
                }
                finally
                {
                    IsApplyingStyleValue = clearing;
                }

                if (!isCurrent())
                {
                    return false;
                }
            }
        }

        foreach (var pair in values)
        {
            // Keep partial application tracked if a callback changes selection or throws.
            _ = styledProperties.Add(pair.Key);
            ApplyContentStyleValue(pair.Key, pair.Value);

            if (!isCurrent())
            {
                return false;
            }
        }

        if (!ApplyContentTriggerValues(isCurrent))
        {
            return false;
        }

        _appliedThemeStyle = _collectedThemeStyle;
        _contentThemeApplied = _initialization.IsInitialized;
        return true;
    }

    /// <summary>Sets one value of the style layer; no value of a style or of the theme style is a change of the content of the element, so the element does not report it as one.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    private void ApplyContentStyleValue(DependencyProperty property, object? value)
    {
        var applying = IsApplyingStyleValue;
        IsApplyingStyleValue = true;
        try
        {
            if (_contentThemeProperties?.Contains(property) != true)
            {
                _ = _themeValueProperties?.Remove(property);
                SetStyleValue(property, value);
                return;
            }

            _ = (_themeValueProperties ??= []).Add(property);
            SetStyleValue(property, value, BaseValueSourceInternal.ThemeStyle);
        }
        finally
        {
            IsApplyingStyleValue = applying;
        }
    }

    /// <summary>Reuses one lazy reference for existing style tracking and inherited request revisions.</summary>
    private sealed class ContentContextState
    {
        /// <summary>Gets or sets inherited-value listeners only for content sources with framework mentees.</summary>
        internal EventHandler<DependencyPropertyChangedEventArgs>? MentorValueChanged { get; set; }

        /// <summary>Gets or sets properties supplied by the explicit style.</summary>
        internal HashSet<DependencyProperty>? StyledProperties { get; set; }

        /// <summary>Gets or sets current parent-dependent request revisions.</summary>
        internal Dictionary<DependencyProperty, (ulong RequestVersion, ulong SourceVersion)>? InheritedRequests { get; set; }

        /// <summary>Gets or sets handlers only when the content event is used.</summary>
        internal DependencyPropertyChangedEventHandler? DataContextChanged { get; set; }

        /// <summary>Gets or sets the reusable immutable tracked identity snapshot.</summary>
        private DependencyProperty[]? InheritedProperties { get; set; }

        /// <summary>Captures the same immutable identity set until a new property is tracked.</summary>
        /// <returns>The reusable inherited identity snapshot.</returns>
        internal DependencyProperty[] GetInheritedPropertySnapshot()
        {
            if (InheritedRequests is not { Count: > 0 } requests)
            {
                return [];
            }

            if (InheritedProperties is null || InheritedProperties.Length != requests.Count)
            {
                InheritedProperties = [.. requests.Keys];
            }

            return InheritedProperties;
        }
    }
}
