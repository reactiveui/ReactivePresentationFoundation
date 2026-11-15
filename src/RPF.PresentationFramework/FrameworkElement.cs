// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element behavior.</summary>
[Markup.RuntimeNameProperty(nameof(Name))]
[Markup.UsableDuringInitialization(true)]
[Markup.XmlLangProperty(nameof(Language))]
public partial class FrameworkElement : UIElement
{
    /// <summary>Identifies the explanatory content property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ToolTipProperty =
#nullable restore annotations
        Controls.ToolTipService.ToolTipProperty.AddOwner(typeof(FrameworkElement));

    /// <summary>Stores the data context property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty DataContextProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(DataContext),
            typeof(object),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the binding group inherited by this element and its descendants.</summary>
#nullable disable annotations
    public static readonly DependencyProperty BindingGroupProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(BindingGroup),
            typeof(Data.BindingGroup),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnBindingGroupChanged));

    /// <summary>Identifies the style property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty StyleProperty =
#nullable restore annotations
        DependencyProperty.Register(nameof(Style), typeof(Style), typeof(FrameworkElement));

    /// <summary>Identifies the margin property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MarginProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(Margin),
            typeof(Thickness),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Identifies the width property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty WidthProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(Width),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsExplicitDimension);

    /// <summary>Identifies the height property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty HeightProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(Height),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure),
            IsExplicitDimension);

    /// <summary>Identifies the horizontal alignment property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty HorizontalAlignmentProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(HorizontalAlignment),
            typeof(HorizontalAlignment),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(HorizontalAlignment.Stretch, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the vertical alignment property.</summary>
#nullable disable annotations
    public static readonly DependencyProperty VerticalAlignmentProperty =
#nullable restore annotations
        DependencyProperty.Register(
            nameof(VerticalAlignment),
            typeof(VerticalAlignment),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(VerticalAlignment.Stretch, FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Stores the bindings.</summary>
    private readonly Dictionary<object, Data.BindingExpressionBase?> _bindings = [];

    /// <summary>Stores dynamic resource expressions.</summary>
    private readonly Dictionary<DependencyProperty, ResourceReferenceExpression> _resourceReferences = [];

    /// <summary>Stores live resources supplied by the parent template.</summary>
    private readonly Dictionary<DependencyProperty, object> _templateResourceReferences = [];

    /// <summary>Stores properties assigned by the current style.</summary>
    private readonly HashSet<DependencyProperty> _styledProperties = [];

    /// <summary>Stores properties assigned by active style triggers.</summary>
    private readonly HashSet<DependencyProperty> _triggeredProperties = [];

    /// <summary>Reuses the ordinary setter collection during resource refresh.</summary>
    private readonly Dictionary<DependencyProperty, object?> _styleSetterValues = [];

    /// <summary>Reuses the active trigger collection during resource refresh.</summary>
    private readonly Dictionary<DependencyProperty, object?> _styleTriggerValues = [];

    /// <summary>Reuses the style inheritance validation path.</summary>
    private readonly HashSet<Style> _styleTraversal = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains theme setters not displaced by an application style, including equal-valued replacements.</summary>
    private HashSet<DependencyProperty>? _themeStyleProperties;

    /// <summary>Prevents recursive resource refresh.</summary>
    private bool _refreshingResources;

    /// <summary>Tracks the first resource resolution before change subscriptions take over.</summary>
    private bool _resourcesResolved;

    /// <summary>Interrupts live expression traversal when a callback changes its entries.</summary>
    private bool _resourceExpressionsChanged;

    /// <summary>Stores the resource generation resolved on this UI thread.</summary>
    private long _resourceVersion;

    /// <summary>Tracks weak resource subscriptions.</summary>
    private bool _resourceSubscription;

    /// <summary>Stores the currently observed style.</summary>
    private Style? _observedStyle;

    /// <summary>Tracks failures from retiring observations during a local style application.</summary>
    private StyleApplication? _styleApplication;

    /// <summary>Identifies the latest explicit style request across application callbacks.</summary>
    private ulong _styleRequest;

    /// <summary>Defers implicit resource refresh until a local style mutation has published its value.</summary>
    private bool _publishingLocalStyle;

    /// <summary>Stores the composed trigger evaluator.</summary>
    private StyleTriggerEvaluator? _triggerEvaluator;

    /// <summary>Stores the observation of the triggers of the default style; null when it has none.</summary>
    private StyleTriggerEvaluator? _themeTriggerEvaluator;

    /// <summary>Stores whether the default style was asked for its triggers, which happens once: the default style of a type does not change.</summary>
    private bool _themeTriggersObserved;

    /// <summary>Tracks condition changes while style values are being applied.</summary>
    private bool _triggerRefreshPending;

    /// <summary>Prevents nested condition settling loops.</summary>
    private bool _settlingTriggers;

    /// <summary>Stores subscribers to actual effective data context changes.</summary>
    private DependencyPropertyChangedEventHandler? _dataContextChanged;

    /// <summary>Occurs when the effective data context changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF requires DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF requires DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler DataContextChanged
#nullable restore annotations
    {
        add
        {
            VerifyAccess();
            if (value is null)
            {
                return;
            }

            InitializeInheritedObservationStorage(DataContextProperty);
            _dataContextChanged += value;
        }

        remove
        {
            VerifyAccess();
            _dataContextChanged -= value;
        }
    }

    /// <summary>Gets or sets explanatory content shown when the pointer rests over this element.</summary>
#nullable disable annotations
    public object ToolTip
#nullable restore annotations
    { get => GetValue(ToolTipProperty); set => SetValue(ToolTipProperty, value); }

    /// <summary>Gets or sets the name.</summary>
#nullable disable annotations
    public string Name
#nullable restore annotations
    { get => (string)GetValue(NameProperty)!; set => SetValue(NameProperty, value); }

    /// <summary>Gets or sets the margin.</summary>
    public Thickness Margin { get => (Thickness)GetValue(MarginProperty)!; set => SetValue(MarginProperty, value); }

    /// <summary>Gets or sets the width.</summary>
    public double Width { get => (double)GetValue(WidthProperty)!; set => SetValue(WidthProperty, value); }

    /// <summary>Gets or sets the height.</summary>
    public double Height { get => (double)GetValue(HeightProperty)!; set => SetValue(HeightProperty, value); }

    /// <summary>Gets the actual width.</summary>
    public double ActualWidth => RenderSize.Width;

    /// <summary>Gets the actual height.</summary>
    public double ActualHeight => RenderSize.Height;

    /// <summary>Gets or sets the horizontal alignment.</summary>
    public HorizontalAlignment HorizontalAlignment { get => (HorizontalAlignment)GetValue(HorizontalAlignmentProperty)!; set => SetValue(HorizontalAlignmentProperty, value); }

    /// <summary>Gets or sets the vertical alignment.</summary>
    public VerticalAlignment VerticalAlignment { get => (VerticalAlignment)GetValue(VerticalAlignmentProperty)!; set => SetValue(VerticalAlignmentProperty, value); }

    /// <summary>Gets or sets the explicit style.</summary>
#nullable disable annotations
    public Style Style
#nullable restore annotations
    {
        get => HasExplicitStyleValue() ? GetValue(StyleProperty) as Style : CoerceSelectedStyle(ReadResourceLookupStyle());
        set => SetValue(StyleProperty, value);
    }

    /// <summary>Gets or sets the data context.</summary>
#nullable disable annotations
    public object DataContext
#nullable restore annotations
    {
        get => GetValue(DataContextProperty);
        set
        {
            var previous = GetValue(DataContextProperty);
            SetValue(DataContextProperty, value);
            if (!Equals(previous, value))
            {
                return;
            }

            RefreshDataContextDependents();
        }
    }

    /// <summary>Gets or sets the transactional binding group inherited by this element's descendants.</summary>
#nullable disable annotations
    public Data.BindingGroup BindingGroup
#nullable restore annotations
    {
        get => (Data.BindingGroup?)GetValue(BindingGroupProperty);
        set => SetValue(BindingGroupProperty, value);
    }

    /// <summary>Gets the element whose control template created this element, or null when no template owner exists.</summary>
#nullable disable annotations
    public DependencyObject TemplatedParent
#nullable restore annotations
    {
        get => RawTemplatedParent;
    }

    /// <summary>Gets or sets the actual control origin used by template ownership services.</summary>
    internal Control? RawTemplatedParent { get; set; }

    /// <summary>Registers a name in the namescope that owns this element.</summary>
    /// <param name="name">The name.</param>
    /// <param name="scopedElement">The named object.</param>
#nullable disable annotations
    public void RegisterName(string name, object scopedElement)
#nullable restore annotations
    {
        var scope = FindScope(this) ?? throw new InvalidOperationException("No name scope is available for this element.");
        scope.RegisterName(name, scopedElement);
        if (scope is NameScope)
        {
            return;
        }

        NotifyNamesChanged();
    }

    /// <summary>Finds a registered name in the namescope that owns this element.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The named object or null.</returns>
#nullable disable annotations
    public object FindName(string name)
#nullable restore annotations
        => FindScope(this)?.FindName(name)!;

    /// <summary>Looks up a resource in this element, its ancestors, and the application.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resolved resource or null.</returns>
#nullable disable annotations
    public object TryFindResource(object resourceKey) => TryFindResource(resourceKey, out _);
#nullable restore annotations

    /// <summary>Looks up a required resource.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resolved resource.</returns>
#nullable disable annotations
    public object FindResource(object resourceKey)
    {
        var value = TryFindResource(resourceKey, out _, out var found);
        return found ? value : throw new ResourceReferenceKeyNotFoundException($"Resource '{resourceKey}' was not found.", resourceKey);
    }
#nullable restore annotations

    /// <summary>Assigns a live resource expression to a dependency property.</summary>
    /// <param name="dependencyProperty">The dependency property.</param>
    /// <param name="resourceKey">The resource key.</param>
#nullable disable annotations
    public void SetResourceReference(DependencyProperty dependencyProperty, object resourceKey)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(resourceKey);
        VerifyAccess();
        SetValue(dependencyProperty, new ResourceReferenceExpression(resourceKey));
    }

    /// <summary>Assigns a live resource at parent template precedence.</summary>
    /// <param name="dependencyProperty">The dependency property.</param>
    /// <param name="resourceKey">The resource key.</param>
    public void SetTemplateResourceReference(DependencyProperty dependencyProperty, object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(resourceKey);
        VerifyAccess();
        _templateResourceReferences[dependencyProperty] = resourceKey;
        _resourceExpressionsChanged = true;
        _resourcesResolved = false;
        RefreshResources();
    }

    /// <summary>Assigns a binding to a named CLR property.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpression SetBinding(string property, Data.Binding binding) => SetNamedBinding(property, binding, false);

    /// <summary>Attaches a supported binding definition to a dependency property.</summary>
    /// <param name="dp">The target dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The installed expression through its common binding contract.</returns>
#nullable disable annotations
    public Data.BindingExpressionBase SetBinding(DependencyProperty dp, Data.BindingBase binding)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        ArgumentNullException.ThrowIfNull(binding);
        VerifyAccess();
        return SetDependencyBinding(dp, binding, false);
    }

    /// <summary>Attaches a single-source binding using a source property path.</summary>
    /// <param name="dp">The target dependency property.</param>
    /// <param name="path">The source property path.</param>
    /// <returns>The installed single-source expression.</returns>
#nullable disable annotations
    public Data.BindingExpression SetBinding(DependencyProperty dp, string path)
#nullable restore annotations
        => SetDependencyBinding(dp, new(path), false);

    /// <summary>Assigns a binding definition after resolving a named dependency-property target.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpressionBase SetBinding(string property, Data.BindingBase binding) => SetNamedBindingBase(property, binding, false);

    /// <summary>Assigns a named binding in the parent template attribute layer.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpression SetTemplateBinding(string property, Data.Binding binding) => SetNamedBinding(property, binding, true);

    /// <summary>Assigns a dependency property binding in the parent template attribute layer.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpression SetTemplateBinding(DependencyProperty property, Data.Binding binding) => SetDependencyBinding(property, binding, true);

    /// <summary>Assigns a binding definition in the parent-template attribute layer.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpressionBase SetTemplateBinding(string property, Data.BindingBase binding) => SetNamedBindingBase(property, binding, true);

    /// <summary>Assigns a dependency-property binding definition in the parent-template attribute layer.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpressionBase SetTemplateBinding(DependencyProperty property, Data.BindingBase binding) => SetDependencyBinding(property, binding, true);

    /// <summary>Attaches a compiler-lowered template expression while preserving its markup origin. This is an RPF compiler helper.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="binding">The lowered binding definition.</param>
    /// <param name="templateBinding">Whether the original markup was a TemplateBinding extension.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpression SetTemplateBinding(string property, Data.Binding binding, bool templateBinding) => SetNamedBinding(property, binding, true, templateBinding);

    /// <summary>Attaches a compiler-lowered template expression while preserving its markup origin. This is an RPF compiler helper.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="binding">The lowered binding definition.</param>
    /// <param name="templateBinding">Whether the original markup was a TemplateBinding extension.</param>
    /// <returns>The active expression.</returns>
    public Data.BindingExpression SetTemplateBinding(DependencyProperty property, Data.Binding binding, bool templateBinding) => SetDependencyBinding(property, binding, true, templateBinding);

    /// <summary>Performs the update layout operation.</summary>
    public new virtual void UpdateLayout() => base.UpdateLayout();

    /// <summary>Gets the binding for a dependency property.</summary>
    /// <param name="dp">The property.</param>
    /// <returns>The expression or null.</returns>
#nullable disable annotations
    public Data.BindingExpression GetBindingExpression(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        var expression = _bindings.GetValueOrDefault(dp);
        return expression switch
        {
            Data.BindingExpression { IsTemplateBinding: false } single => single,
            Data.PriorityBindingExpression priority => priority.ActiveBindingExpression as Data.BindingExpression,
            _ => null,
        };
    }

    /// <summary>Removes a binding from a dependency property.</summary>
    /// <param name="property">The property.</param>
    public void ClearBinding(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (!_bindings.TryGetValue(property, out var expression))
        {
            return;
        }

        _bindings[property] = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RetireBinding(expression, ref failure);
        if (IsBindingReserved(property))
        {
            _ = _bindings.Remove(property);
            try
            {
                if (expression?.IsTemplate == true)
                {
                    ClearTemplateValue(property);
                }
                else
                {
                    ClearValue(property);
                }
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Gets the active expression through its common binding contract.</summary>
    /// <param name="dp">The property.</param>
    /// <returns>The expression or null.</returns>
    internal Data.BindingExpressionBase? GetBindingExpressionBase(DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        return _bindings.GetValueOrDefault(dp);
    }

    /// <summary>Refreshes measurement resources before cached or collapsed layout.</summary>
    internal override void OnMeasureStarting()
    {
        if (_resourcesResolved && _resourceVersion == ResourceDictionary.GetVersion() && !HasInvalidResourceExpression)
        {
            return;
        }

        RefreshResources();
    }

    /// <summary>
    /// Gives a coerce callback of the style property the style found for the element when none was set on it: the style the element
    /// publishes from an earlier selection is not a base value, so the callback never receives its own earlier result.
    /// </summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The value the engine would pass to the callback.</param>
    /// <returns>The value to pass to the callback.</returns>
    internal override object? ReadCoercionBase(DependencyProperty property, object? value) =>
        ReferenceEquals(property, StyleProperty) && !HasExplicitStyleValue() ? ReadResourceLookupStyle() : value;

    /// <summary>Performs the refresh bindings operation.</summary>
    internal void RefreshBindings()
    {
        if (_bindings.Count == 0)
        {
            return;
        }

        // Refresh invokes application callbacks that can replace or add dictionary entries.
        BindingSnapshot local = default;
        Span<Data.BindingExpressionBase?> snapshot = _bindings.Count <= BindingSnapshotCapacity ? local : new Data.BindingExpressionBase?[_bindings.Count];
        var count = 0;
        foreach (var binding in _bindings.Values)
        {
            if (binding is null)
            {
                continue;
            }

            snapshot[count] = binding;
            count++;
        }

        foreach (var binding in snapshot[..count])
        {
            binding?.RefreshExpression();
        }
    }

    /// <summary>Reads a condition without recursively refreshing styles.</summary>
    /// <param name="property">The condition property.</param>
    /// <returns>The current effective value.</returns>
    internal object? ReadEffectiveValue(DependencyProperty property) => base.GetValueCore(property);

    /// <summary>Applies a trigger value on a named template child.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The active value.</param>
    internal void ApplyParentTemplateTriggerValue(DependencyProperty property, object? value) => SetParentTemplateTriggerValue(property, value);

    /// <summary>Removes a trigger value from a named template child.</summary>
    /// <param name="property">The target property.</param>
    internal void RemoveParentTemplateTriggerValue(DependencyProperty property) => ClearParentTemplateTriggerValue(property);

    /// <summary>Applies a trigger value on the templated control.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The active value.</param>
    internal void ApplyTemplateTriggerValue(DependencyProperty property, object? value) => SetTemplateTriggerValue(property, value);

    /// <summary>Removes a trigger value from the templated control.</summary>
    /// <param name="property">The target property.</param>
    internal void RemoveTemplateTriggerValue(DependencyProperty property) => ClearTemplateTriggerValue(property);

    /// <summary>Gets the binding for a property name.</summary>
    /// <param name="property">The property name.</param>
    /// <returns>The expression or null.</returns>
    internal Data.BindingExpression? GetBindingExpression(string property) => _bindings.GetValueOrDefault(ResolveBindingProperty(property)) as Data.BindingExpression;

    /// <summary>Removes a binding from a property name.</summary>
    /// <param name="property">The property name.</param>
    internal void ClearBinding(string property) => RemoveBinding(ResolveBindingProperty(property));

    /// <summary>Finds a resource while distinguishing a stored null from a missing key.</summary>
    /// <param name="resourceKey">The requested resource key.</param>
    /// <param name="canCache">Whether a consumer may retain the resolved resource.</param>
    /// <param name="found">Whether a dictionary contains the key.</param>
    /// <returns>The requested value or null.</returns>
    internal object? TryFindResource(object resourceKey, out bool canCache, out bool found) => TryFindResource(this, resourceKey, out canCache, out found);

    /// <summary>Reads the effective value after resolving implicit styles.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <returns>The effective value.</returns>
#nullable disable annotations
    protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        RefreshStaleResources();
        return _bindings.GetValueOrDefault(dp) is Data.BindingExpression binding && binding.TryGetSourceOnlyActivationValue(dp, out var pending)
            ? pending!
            : base.GetValueCore(dp);
    }

    /// <summary>
    /// Gives a property a current value. A stale style is evaluated first: evaluated while the current value is being set, it would
    /// take the value away again, although its own value did not change.
    /// </summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="value">The current value.</param>
#nullable disable annotations
    protected override void SetCurrentValueCore(DependencyProperty dp, object value)
#nullable restore annotations
    {
        VerifyAccess();
        RefreshStaleResources();
        base.SetCurrentValueCore(dp, value);
    }

    /// <summary>Assigns a local value and replaces any dynamic resource expression.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="value">The local value.</param>
#nullable disable annotations
    protected override void SetValueCore(DependencyProperty dp, object value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        if (dp.ReadOnly)
        {
            throw new InvalidOperationException("The dependency property is read-only.");
        }

        VerifyAccess();
        if (TrySetMarkupExpression(dp, value))
        {
            return;
        }

        if (TryAcceptBindingExpression(dp, value))
        {
            return;
        }

        if (value is not null && !dp.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException("The value does not match the property type.", nameof(value));
        }

        if (ReferenceEquals(dp, StyleProperty) && value is Style style)
        {
            style.CollectValues(GetType(), [with(comparer: ReferenceEqualityComparer.Instance)], [], eventSetters: []);
        }

        if (TrySetBoundValue(dp, value))
        {
            return;
        }

        if (ReferenceEquals(dp, StyleProperty))
        {
            SetLocalStyle(value);
            return;
        }

        base.SetValueCore(dp, value);
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dp">The property identity.</param>
#nullable disable annotations
    protected override void ClearValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        if (dp.ReadOnly)
        {
            throw new InvalidOperationException("The dependency property is read-only.");
        }

        VerifyAccess();
        if (!_bindings.TryGetValue(dp, out var binding) || binding?.IsTemplate != true)
        {
            RemoveBinding(dp);
        }

        var previous = ReferenceEquals(dp, StyleProperty) ? base.GetValueCore(dp) : GetValue(dp);
        var wasLocal = HasLocalValue(dp);
        if (ReferenceEquals(dp, StyleProperty))
        {
            _styleRequest++;
        }

        ClearLocalValueWithStylePublication(dp);
        RefreshResources();
        if (!wasLocal || !ReferenceEquals(dp, DataContextProperty) || !Equals(previous, GetValue(dp)))
        {
            return;
        }

        RefreshDataContextDependents();
    }

    /// <summary>Performs the arrange operation.</summary>
    /// <param name = "finalRect">The finalRect value.</param>
    protected override void ArrangeLayoutCore(Rect finalRect)
    {
        var margin = Margin;
        var slot = GetLayoutClippingSize(finalRect.Size, margin);
        if (HasSizeConstraints() || IsLayoutSizeSmaller(slot, _unclippedDesiredSize))
        {
            base.ArrangeLayoutCore(ResolveConstrainedArrangeRect(finalRect, slot, margin));
        }
        else
        {
            _constraintLayoutClip = null;
            _needsLayoutClip = false;
            _arrangeMaximumSize = new(double.PositiveInfinity, double.PositiveInfinity);
            var contentSize = new Size(
                HorizontalAlignment == HorizontalAlignment.Stretch ? slot.Width : _unclippedDesiredSize.Width,
                VerticalAlignment == VerticalAlignment.Stretch ? slot.Height : _unclippedDesiredSize.Height);
            var offset = GetLayoutAlignmentOffset(slot, contentSize);
            base.ArrangeLayoutCore(new(finalRect.X + margin.Left + offset.X, finalRect.Y + margin.Top + offset.Y, contentSize.Width, contentSize.Height));
        }

        RecordRenderSizeClipping(slot);
    }

    /// <summary>Measures content and includes explicit dimensions and margins.</summary>
    /// <param name="availableSize">The available layout space.</param>
    /// <returns>The desired layout size.</returns>
    protected override Size MeasureLayoutCore(Size availableSize)
    {
        if (HasSizeConstraints())
        {
            return MeasureConstrainedLayout(availableSize);
        }

        var margin = Margin;
        var available = new Size(Math.Max(0, availableSize.Width - margin.Left - margin.Right), Math.Max(0, availableSize.Height - margin.Top - margin.Bottom));
        var desired = base.MeasureLayoutCore(available);
        _unclippedDesiredSize = desired;
        return new(
            Math.Max(0, Math.Min(availableSize.Width, desired.Width + margin.Left + margin.Right)),
            Math.Max(0, Math.Min(availableSize.Height, desired.Height + margin.Top + margin.Bottom)));
    }

    /// <inheritdoc/>
    protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
    {
        var state = base.BeginPropertyChange(args);
        if (IsSizeConstraintProperty(args.Property))
        {
            _sizeConstraintChangeDepth++;
            _sizeConstraintGeneration++;
            _sizeConstraintsInitialized = false;
            _dimensionBoundsInitialized = false;
        }

        return state;
    }

    /// <inheritdoc/>
    protected override void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state)
    {
        try
        {
            base.EndPropertyChange(args, state);
        }
        finally
        {
            if (IsSizeConstraintProperty(args.Property))
            {
                _sizeConstraintChangeDepth--;
                _sizeConstraintsInitialized = false;
                _dimensionBoundsInitialized = false;
            }
        }
    }

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "e">The args value.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (ReferenceEquals(e.Property, NameScope.NameScopeProperty))
        {
            UpdateAttachedNameScopeSubscription();
        }

        if (e.IsValueChange)
        {
            InvalidatePropertyLayout(e);
            UpdateStyleBindingSource(e);
            UpdateTemplateTriggerBindingSource(e);
        }

        if (e.Property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
        {
            TrackInheritedProperty(e.Property);
            if (ReferenceEquals(e.Property, DataContextProperty) && e.IsValueChange)
            {
                NotifyDataContextChanged(e);
            }
            else
            {
                RefreshContextChildren(e.Property);
            }

            _logicalOwnership?.MentorValueChanged?.Invoke(this, e);
        }

        if (!ReferenceEquals(e.Property, StyleProperty))
        {
            return;
        }

        RefreshResources();
        OnStyleChanged((e.OldValue as Style)!, (e.NewValue as Style)!);
    }

    /// <summary>Performs the on visual parent changed operation.</summary>
    protected override void OnVisualParentChanged()
    {
        VerifyAccess();
        if (VisualParent is not null)
        {
            ClearVisualInheritanceContext();
        }

        if (TryClaimJointParentNotification(out var current))
        {
            if (current)
            {
                PublishJointVisualParentChange();
            }

            return;
        }

        _ = AdvanceContextVersion();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RefreshParentContext();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            RefreshLoadedState();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
        NameScopeParentChanged?.Invoke(this, EventArgs.Empty);
        CompleteInitialization();
    }

    /// <summary>Performs the add child visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void AddChildVisual(Visual child) => AttachVisual(child);

    /// <summary>Performs the remove child visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void RemoveChildVisual(Visual child) => DetachVisual(child);

    /// <summary>Refreshes the original parent-dependent property notifications before mandatory lifetime reconciliation.</summary>
    private void RefreshParentContext()
    {
        base.OnVisualParentChanged();
        RefreshContextInheritance();
    }

    /// <summary>Updates layout validity for a changed property.</summary>
    /// <param name="change">The effective dependency property change.</param>
    private void InvalidatePropertyLayout(DependencyPropertyChangedEventArgs change)
    {
        var property = change.Property;
        var metadata = property.GetMetadata(GetType()) as FrameworkPropertyMetadata;
        InvalidateParentLayout(metadata);

        if (NeedsPropertyMeasure(property, metadata) && ShouldInvalidatePropertyMeasure(change))
        {
            InvalidateMeasureForLayoutChange();
        }
        else if (metadata?.AffectsArrange == true)
        {
            InvalidateArrange();
        }

        if (metadata?.AffectsRender != true)
        {
            return;
        }

        InvalidateVisual();
    }

    /// <summary>Invalidates the parent for explicit property metadata effects.</summary>
    /// <param name="metadata">The changed property's metadata.</param>
    private void InvalidateParentLayout(FrameworkPropertyMetadata? metadata)
    {
        if (metadata?.AffectsParentMeasure == true)
        {
            (VisualParent as UIElement)?.InvalidateMeasure();
        }

        if (metadata?.AffectsParentArrange != true)
        {
            return;
        }

        (VisualParent as UIElement)?.InvalidateArrange();
    }

    /// <summary>Resolves an ancestor property through panels while preserving value precedence.</summary>
    /// <param name="property">The inheritable property.</param>
    private void RefreshInheritedProperty(DependencyProperty property)
    {
        if (property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        if (PreservesUnnotifiedInheritedBoundaryValue(property))
        {
            return;
        }

        SynchronizeInheritedParentRoute();
        if (HasRetainedBoundaryValue(property))
        {
            ComposedStatics.RefreshRetainedBoundaryChildren(this, property);
            return;
        }

        _contextTreeChange?.RecordInheritedRefresh(this);
        var context = BeginInheritedValueUpdate(property);
        if (GetInheritanceParent() is { } parent)
        {
            object? value = null;
            var contributes = CanInheritFromParent(property, parent) && parent.TryReadInheritedValue(property, out value);
            if (IsInheritedValueSourceCurrent(property, context) && ReferenceEquals(GetInheritanceParent(), parent))
            {
                if (contributes)
                {
                    SetInheritedValue(property, value, context);
                }
                else
                {
                    ClearInheritedValue(property, context);
                }
            }
        }
        else
        {
            ClearInheritedValue(property, context);
        }
    }

    /// <summary>Publishes the local style before resource reads may retire the prior observations.</summary>
    /// <param name="value">The requested local style.</param>
    /// <param name="validated">Whether registered validation already completed.</param>
    private void PublishLocalStyle(object? value, bool validated)
    {
        var previousPublication = _publishingLocalStyle;
        _publishingLocalStyle = true;
        try
        {
            if (validated)
            {
                SetValidatedLocalValue(StyleProperty, value);
            }
            else
            {
                base.SetValueCore(StyleProperty, value);
            }
        }
        finally
        {
            _publishingLocalStyle = previousPublication;
        }
    }

    /// <summary>Prevents a style clear's internal reads from refreshing before its publication.</summary>
    /// <param name="property">The cleared local property.</param>
    private void ClearLocalValueWithStylePublication(DependencyProperty property)
    {
        var previousPublication = _publishingLocalStyle;
        _publishingLocalStyle |= ReferenceEquals(property, StyleProperty);
        try
        {
            base.ClearValueCore(property);
        }
        finally
        {
            _publishingLocalStyle = previousPublication;
        }
    }

    /// <summary>Publishes resource expressions while fencing pending style admissions.</summary>
    /// <param name="property">The destination property.</param>
    /// <param name="value">The resource expression.</param>
    private void SetResourceReferenceValue(DependencyProperty property, object? value)
    {
        var previousAdmission = _admittingResourceStyle;
        if (ReferenceEquals(property, StyleProperty))
        {
            _styleRequest++;
        }

        _admittingResourceStyle |= ReferenceEquals(property, StyleProperty);
        try
        {
            base.SetValueCore(property, value);
        }
        finally
        {
            _admittingResourceStyle = previousAdmission;
            RemoveDetachedBinding(property);
        }
    }

    /// <summary>Detaches rejected conditions before publishing the restored style.</summary>
    /// <param name="previous">The previous effective style.</param>
    /// <param name="wasLocal">Whether the previous style was explicitly assigned.</param>
    /// <param name="request">The failed request that still owns restoration.</param>
    private void RestoreStyle(object? previous, bool wasLocal, ulong request)
    {
        _refreshingResources = true;
        _triggerRefreshPending = false;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            ObserveStyle(null, ref failure);
            if (request == _styleRequest)
            {
                if (wasLocal)
                {
                    base.SetValueCore(StyleProperty, previous);
                }
                else
                {
                    base.ClearValueCore(StyleProperty);
                }
            }
        }
        finally
        {
            _refreshingResources = false;
        }

        RefreshResources();
        failure?.Throw();
    }

    /// <summary>Performs the notify data context changed operation.</summary>
    /// <param name="args">The committed old and new effective values.</param>
    private void NotifyDataContextChanged(DependencyPropertyChangedEventArgs args)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        NotifyPreviousDataContextChanged(ref failure);
        try
        {
            _dataContextChanged?.Invoke(this, args);
            RefreshDataContextDependents();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Refreshes source-dependent state even when an equal value only changes its origin.</summary>
    private void RefreshDataContextDependents()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RefreshDataContextDependents(ref failure);
        failure?.Throw();
    }

    /// <summary>Completes independent context phases while preserving the first callback failure.</summary>
    /// <param name="failure">The first callback failure.</param>
    private void RefreshDataContextDependents(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        RefreshContextTriggersPreservingFailure(ref failure);
        try
        {
            RefreshContextChildren(DataContextProperty);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Runs the independent trigger phase even when an earlier context notification failed.</summary>
    /// <param name="failure">The first original phase failure.</param>
    private void RefreshContextTriggersPreservingFailure(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            RequestTriggerRefresh();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Removes a binding retired during a resource expression assignment.</summary>
    /// <param name="property">The assigned dependency property.</param>
    private void RemoveDetachedBinding(DependencyProperty property)
    {
        if (_bindings.GetValueOrDefault(property) is not { IsDetached: true })
        {
            return;
        }

        _ = _bindings.Remove(property);
    }

    /// <summary>Finds a resource and the winning dictionary's consumer cache permission.</summary>
    /// <param name="resourceKey">The requested resource key.</param>
    /// <param name="canCache">Whether a consumer may retain the resolved resource.</param>
    /// <returns>The requested value or null.</returns>
    private object? TryFindResource(object resourceKey, out bool canCache) => TryFindResource(resourceKey, out canCache, out _);

    /// <summary>Determines whether an explicit local or parent-template style masks implicit resources.</summary>
    /// <returns>Whether an explicit style source exists, including a null value.</returns>
    private bool HasExplicitStyleValue() => HasLocalValue(StyleProperty) || HasTemplateValue(StyleProperty);

    /// <summary>
    /// Gives the type of the element the last word on a style that was not set on the element: as in WPF, a coerce callback of
    /// the style property receives the style found for the element and returns the one to use.
    /// </summary>
    /// <param name="style">The style found for the element, or null.</param>
    /// <returns>The style to use.</returns>
    private Style? CoerceSelectedStyle(Style? style) =>
        StyleProperty.GetMetadata(GetType()).CoerceValueCallback is { } coerce && coerce(this, style!) is var coerced && !ReferenceEquals(coerced, DependencyProperty.UnsetValue)
            ? coerced as Style
            : style;

    /// <summary>Reads the explicit style without entering the resource-refresh override.</summary>
    /// <returns>The explicit effective style.</returns>
    private Style? ReadExplicitResourceStyle() => base.GetValueCore(StyleProperty) as Style;

    /// <summary>Updates style defaults and live resource values.</summary>
    /// <param name="refreshChildren">Whether a scope mutation requires descendant resolution.</param>
    private void RefreshResources(bool refreshChildren = true)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RefreshResourcesCore(refreshChildren, ref failure);
        }
        catch (Exception exception)
        {
            (failure ?? Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception)).Throw();
        }
        finally
        {
            if (_styleApplication is { } application)
            {
                application.RetirementFailure ??= failure;
            }
        }

        if (_styleApplication is not null)
        {
            return;
        }

        failure?.Throw();
    }

    /// <summary>Completes style replacement while retaining independent observation retirement failures.</summary>
    /// <param name="refreshChildren">Whether descendant resources need refresh.</param>
    /// <param name="failure">The first retired observation failure.</param>
    private void RefreshResourcesCore(bool refreshChildren, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        EnsureResourceSubscription();
        if (_refreshingResources)
        {
            return;
        }

        _refreshingResources = true;
        var version = ResourceDictionary.GetVersion();
        _resourcesResolved = false;
        _resourceExpressionsChanged = false;
        try
        {
            var canCache = true;
            var style = ReadResourceLookupStyle(out canCache);
            if (HasExplicitStyleValue())
            {
                style = base.GetValueCore(StyleProperty) as Style;
                canCache = true;
            }
            else
            {
                style = CoerceSelectedStyle(style);
            }

            var styleIsLocal = HasExplicitStyleValue();
            CollectStyleSetterValues(style);
            ObserveStyle(style, ref failure);
            _triggerEvaluator?.CollectValues(_styleTriggerValues);
            ResolveStyleBindings();
            PublishSelectedStyle(style, styleIsLocal);
            if (_styleApplication is { } application)
            {
                application.ResourceVersion = version;
            }

            ApplyStyleValues(_styleSetterValues, _styledProperties, false);
            ApplyStyleValues(_styleTriggerValues, _triggeredProperties, true);
            ApplyStyleEventSetters();
            var completed = RefreshResourceReferences(ref canCache);
            RefreshTemplateTriggerResources();
            _resourcesResolved = completed && canCache;
            _resourceVersion = version;

            if (refreshChildren)
            {
                RefreshContextResources();
                _logicalOwnership?.MentorResourcesChanged?.Invoke(this, EventArgs.Empty);
            }

            EnsureResourceStyleSelectionCurrent(style, styleIsLocal);
        }
        finally
        {
            _refreshingResources = false;
        }

        RefreshPendingTriggers();
    }

    /// <summary>Settles a later callback's authoritative local style replacement or removal.</summary>
    /// <param name="style">The style selected before resource callbacks.</param>
    /// <param name="styleIsLocal">Whether the selected style was supplied by a local or parent-template assignment.</param>
    private void EnsureResourceStyleSelectionCurrent(Style? style, bool styleIsLocal)
    {
        var currentStyleIsLocal = HasExplicitStyleValue();
        if (styleIsLocal == currentStyleIsLocal && (!currentStyleIsLocal || ReferenceEquals(style, base.GetValueCore(StyleProperty))))
        {
            return;
        }

        _resourcesResolved = false;
        _triggerRefreshPending = true;
    }

    /// <summary>Refreshes current owned child resources while preserving independent first-error progress.</summary>
    private void RefreshContextResources()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var children = SnapshotContextChildren(ref failure);
        for (var index = 0; index < children.Count; index++)
        {
            var entry = children.GetEntry(index);
            if (IsContextChildCurrent(entry))
            {
                try
                {
                    if (entry.Element is FrameworkElement element)
                    {
                        element.RefreshResources();
                    }
                    else if (entry.Element is FrameworkContentElement content)
                    {
                        content.RefreshContentResources();
                    }
                }
                catch (Exception exception)
                {
                    failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
                }
            }
        }

        failure?.Throw();
    }

    /// <summary>Replaces subscriptions when the selected style changes.</summary>
    /// <param name="style">The selected style.</param>
    /// <param name="failure">The first observation retirement error.</param>
    private void ObserveStyle(Style? style, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (ReferenceEquals(style, _observedStyle) && _resourceVersion == ResourceDictionary.GetVersion())
        {
            return;
        }

        var retired = _triggerEvaluator;
        _triggerEvaluator = null;
        _observedStyle = null;
        try
        {
            retired?.Detach();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (style is null)
        {
            return;
        }

        _triggerEvaluator = new(this, style, RequestTriggerRefresh);
        _observedStyle = style;
    }

    /// <summary>Collects the selected setters while retaining the theme identities displaced by application definitions.</summary>
    /// <param name="style">The selected application style.</param>
    private void CollectStyleSetterValues(Style? style)
    {
        _styleSetterValues.Clear();
        _themeStyleProperties?.Clear();
        _styleTriggerValues.Clear();
        _styleTraversal.Clear();
        _styleEventSetters.Clear();
        Controls.DefaultControlStyle.CollectValues(GetType(), _styleTraversal, _styleSetterValues, _themeStyleInitialized);
        CollectThemeTriggerValues();
        if (_styleSetterValues.Count > 0)
        {
            (_themeStyleProperties ??= []).UnionWith(_styleSetterValues.Keys);
        }

        style?.CollectValues(GetType(), _styleTraversal, _styleSetterValues, _themeStyleProperties, _styleEventSetters);
    }

    /// <summary>Updates one style precedence layer and restores inactive values.</summary>
    /// <param name="values">The selected values.</param>
    /// <param name="applied">The previous property identities.</param>
    /// <param name="triggers">Whether the layer contains trigger values.</param>
    private void ApplyStyleValues(Dictionary<DependencyProperty, object?> values, HashSet<DependencyProperty> applied, bool triggers)
    {
        if (!triggers)
        {
            ClearStaleRejectedStyleSetters(values);
        }

        foreach (var property in applied)
        {
            if (values.ContainsKey(property))
            {
                continue;
            }

            if (triggers)
            {
                ClearStyleTriggerValue(property);
            }
            else
            {
                ClearStyleValue(property);
            }
        }

        applied.IntersectWith(values.Keys);
        foreach (var item in values)
        {
            if (triggers)
            {
                SetStyleTriggerValue(item.Key, item.Value);
            }
            else
            {
                _ = applied.Add(item.Key);
                ApplyNativeStyleSetter(item.Key, item.Value);
            }

            _ = applied.Add(item.Key);
        }
    }

    /// <summary>Requests an immediate update when an observed condition changes.</summary>
    private void RequestTriggerRefresh()
    {
        if (_refreshingResources)
        {
            _triggerRefreshPending = true;
            return;
        }

        RefreshResources();
    }

    /// <summary>Detects trigger feedback loops while settling dependent conditions.</summary>
    private void RefreshPendingTriggers()
    {
        if (_settlingTriggers)
        {
            return;
        }

        const int MaximumTriggerPasses = 32;
        _settlingTriggers = true;
        try
        {
            for (var pass = 0; _triggerRefreshPending; pass++)
            {
                if (pass == MaximumTriggerPasses)
                {
                    _triggerRefreshPending = false;
                    throw new InvalidOperationException("Style trigger conditions contain an unstable feedback cycle.");
                }

                _triggerRefreshPending = false;
                RefreshResources();
            }
        }
        finally
        {
            _settlingTriggers = false;
        }
    }

    /// <summary>Updates local dynamic resource expressions.</summary>
    /// <param name="canCache">The aggregated permission to retain resolved resources.</param>
    /// <returns>Whether the pass completed without expression changes during callbacks.</returns>
    private bool RefreshResourceReferences(ref bool canCache)
    {
        if (_resourceExpressionsChanged || !RefreshTemplateResourceReferences(ref canCache))
        {
            return false;
        }

        foreach (var reference in _resourceReferences)
        {
            canCache &= reference.Value.RefreshResource();

            if (_resourceExpressionsChanged)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Updates template resource expressions while guarding callback mutations.</summary>
    /// <param name="canCache">The aggregated permission to retain resolved resources.</param>
    /// <returns>Whether the template expression traversal completed without expression changes.</returns>
    private bool RefreshTemplateResourceReferences(ref bool canCache)
    {
        foreach (var reference in _templateResourceReferences)
        {
            var resource = TryFindResource(reference.Value, out var resourceCanCache);
            canCache &= resourceCanCache;
            if (_resourceExpressionsChanged)
            {
                return false;
            }

            if (resource is null)
            {
                ClearTemplateValue(reference.Key);
            }
            else
            {
                SetTemplateValue(reference.Key, resource);
            }

            if (_resourceExpressionsChanged)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Subscribes after construction without retaining the element.</summary>
    private void EnsureResourceSubscription()
    {
        if (_resourceSubscription)
        {
            return;
        }

        _resourceSubscription = true;
        InstallResourceSubscription();
    }

    /// <summary>Creates the weak resource callback once for this element.</summary>
    private void InstallResourceSubscription()
    {
        var weak = new WeakReference<FrameworkElement>(this);
        EventHandler? refresh = null;
        refresh = (_, _) =>
        {
            if (!weak.TryGetTarget(out var element))
            {
                ResourceDictionary.Changed -= refresh;
                return;
            }

            if (!element.CheckAccess())
            {
                return;
            }

            element.RefreshResources();
        };
        ResourceDictionary.Changed += refresh;
    }
}
