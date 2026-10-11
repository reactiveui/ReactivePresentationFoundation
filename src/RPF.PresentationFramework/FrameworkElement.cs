// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element behavior.</summary>
public class FrameworkElement : UIElement
{
    /// <summary>Stores the data context property.</summary>
    public static readonly DependencyProperty DataContextProperty = DependencyProperty.Register(nameof(DataContext), typeof(object), typeof(FrameworkElement));

    /// <summary>Identifies the style property.</summary>
    public static readonly DependencyProperty StyleProperty = DependencyProperty.Register(nameof(Style), typeof(Style), typeof(FrameworkElement));

    /// <summary>Identifies the margin property.</summary>
    public static readonly DependencyProperty MarginProperty = DependencyProperty.Register(nameof(Margin), typeof(Thickness), typeof(FrameworkElement));

    /// <summary>Identifies the width property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(nameof(Width), typeof(double), typeof(FrameworkElement), new(double.NaN));

    /// <summary>Identifies the height property.</summary>
    public static readonly DependencyProperty HeightProperty = DependencyProperty.Register(nameof(Height), typeof(double), typeof(FrameworkElement), new(double.NaN));

    /// <summary>Identifies the horizontal alignment property.</summary>
    public static readonly DependencyProperty HorizontalAlignmentProperty = DependencyProperty.Register(
        nameof(HorizontalAlignment),
        typeof(HorizontalAlignment),
        typeof(FrameworkElement),
        new(HorizontalAlignment.Stretch));

    /// <summary>Identifies the vertical alignment property.</summary>
    public static readonly DependencyProperty VerticalAlignmentProperty = DependencyProperty.Register(
        nameof(VerticalAlignment),
        typeof(VerticalAlignment),
        typeof(FrameworkElement),
        new(VerticalAlignment.Stretch));

    /// <summary>Stores the bindings.</summary>
    private readonly Dictionary<string, Data.BindingExpression> _bindings = [];

    /// <summary>Stores dynamic resource expressions.</summary>
    private readonly Dictionary<DependencyProperty, object> _resourceReferences = [];

    /// <summary>Stores properties assigned by the current style.</summary>
    private readonly HashSet<DependencyProperty> _styledProperties = [];

    /// <summary>Stores explicit names in this element's scope.</summary>
    private readonly Dictionary<string, object> _names = new(StringComparer.Ordinal);

    /// <summary>Prevents recursive resource refresh.</summary>
    private bool _refreshingResources;

    /// <summary>Tracks weak resource subscriptions.</summary>
    private bool _resourceSubscription;

    /// <summary>Notifies subscribers when the data context changed changes.</summary>
    public event EventHandler? DataContextChanged;

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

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

    /// <summary>Gets resources in this element's lookup scope.</summary>
    public ResourceDictionary Resources { get; } = [];

    /// <summary>Gets or sets the explicit style.</summary>
    public Style? Style
    {
        get => HasLocalValue(StyleProperty) ? GetValue(StyleProperty) as Style : TryFindResource(GetType()) as Style;
        set => SetValue(StyleProperty, value);
    }

    /// <summary>Gets or sets the data context.</summary>
    public object? DataContext
    {
        get => HasLocalValue(DataContextProperty) ? GetValue(DataContextProperty) : (VisualParent as FrameworkElement)?.DataContext;
        set
        {
            var previous = GetValue(DataContextProperty);
            SetValue(DataContextProperty, value);
            if (!Equals(previous, value))
            {
                return;
            }

            NotifyDataContextChanged();
        }
    }

    /// <summary>Gets the templated parent.</summary>
    public Controls.Control? TemplatedParent { get; internal set; }

    /// <summary>Reads the effective value after resolving implicit styles.</summary>
    /// <param name="dependencyProperty">The dependency property.</param>
    /// <returns>The effective value.</returns>
    public override object? GetValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        EnsureResourceSubscription();
        RefreshResources();
        return base.GetValue(dependencyProperty);
    }

    /// <summary>Registers a name in this element's scope.</summary>
    /// <param name="name">The name.</param>
    /// <param name="scopedElement">The named object.</param>
    public void RegisterName(string name, object scopedElement)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(scopedElement);
        VerifyAccess();
        _names.Add(name, scopedElement);
    }

    /// <summary>Finds a registered name or a named descendant.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The named object or null.</returns>
    public object? FindName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        VerifyAccess();
        if (_names.TryGetValue(name, out var named))
        {
            return named;
        }

        if (string.Equals(Name, name, StringComparison.Ordinal))
        {
            return this;
        }

        foreach (var child in VisualChildren)
        {
            if (child is FrameworkElement element && element.FindName(name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Looks up a resource in this element, its ancestors, and the application.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resolved resource or null.</returns>
    public object? TryFindResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        VerifyAccess();
        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ancestor is FrameworkElement element && element.Resources.TryGetValue(resourceKey, out var value))
            {
                return value;
            }
        }

        return Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out var applicationValue) == true ? applicationValue : null;
    }

    /// <summary>Looks up a required resource.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resolved resource.</returns>
    public object FindResource(object resourceKey) => TryFindResource(resourceKey) ?? throw new KeyNotFoundException($"Resource '{resourceKey}' was not found.");

    /// <summary>Assigns a live resource expression to a dependency property.</summary>
    /// <param name="dependencyProperty">The dependency property.</param>
    /// <param name="resourceKey">The resource key.</param>
    public void SetResourceReference(DependencyProperty dependencyProperty, object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        ArgumentNullException.ThrowIfNull(resourceKey);
        VerifyAccess();
        _resourceReferences[dependencyProperty] = resourceKey;
        RefreshResources();
    }

    /// <summary>Assigns a local value and replaces any dynamic resource expression.</summary>
    /// <param name="dependencyProperty">The dependency property.</param>
    /// <param name="value">The local value.</param>
    public override void SetValue(DependencyProperty dependencyProperty, object? value)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        if (value is not null && !dependencyProperty.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException("The value does not match the property type.", nameof(value));
        }

        if (ReferenceEquals(dependencyProperty, StyleProperty) && value is Style style)
        {
            style.CollectValues(GetType(), [], []);
        }

        _ = _resourceReferences.Remove(dependencyProperty);
        base.SetValue(dependencyProperty, value);
        if (!ReferenceEquals(dependencyProperty, StyleProperty))
        {
            return;
        }

        RefreshResources();
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dependencyProperty">The dependencyProperty value.</param>
    public override void ClearValue(DependencyProperty dependencyProperty)
    {
        ArgumentNullException.ThrowIfNull(dependencyProperty);
        VerifyAccess();
        _ = _resourceReferences.Remove(dependencyProperty);
        var previous = GetValue(dependencyProperty);
        var wasLocal = HasLocalValue(dependencyProperty);
        base.ClearValue(dependencyProperty);
        RefreshResources();
        if (!wasLocal || !ReferenceEquals(dependencyProperty, DataContextProperty) || !Equals(previous, GetValue(dependencyProperty)))
        {
            return;
        }

        NotifyDataContextChanged();
    }

    /// <summary>Performs the set binding operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "binding">The binding value.</param>
    /// <returns>The operation result.</returns>
    public Data.BindingExpression SetBinding(string property, Data.Binding binding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(property);
        ArgumentNullException.ThrowIfNull(binding);
        if (_bindings.Remove(property, out var previous))
        {
            previous.Dispose();
        }

        var expression = new Data.BindingExpression(this, property, binding);
        _bindings.Add(property, expression);
        expression.Refresh();
        return expression;
    }

    /// <summary>Performs the set binding operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <param name = "binding">The binding value.</param>
    /// <returns>The operation result.</returns>
    public Data.BindingExpression SetBinding(DependencyProperty property, Data.Binding binding)
    {
        ArgumentNullException.ThrowIfNull(property);
        return SetBinding(property.Name, binding);
    }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    public override void Measure(Size availableSize)
    {
        RefreshResources();
        var available = new Size(Math.Max(0, availableSize.Width - Margin.Left - Margin.Right), Math.Max(0, availableSize.Height - Margin.Top - Margin.Bottom));
        base.Measure(available);
        DesiredSize = new(
            (double.IsNaN(Width) ? DesiredSize.Width : Width) + Margin.Left + Margin.Right,
            (double.IsNaN(Height) ? DesiredSize.Height : Height) + Margin.Top + Margin.Bottom);
    }

    /// <summary>Performs the arrange operation.</summary>
    /// <param name = "finalRect">The finalRect value.</param>
    public override void Arrange(Rect finalRect)
    {
        var width = Math.Max(0, finalRect.Width - Margin.Left - Margin.Right);
        var height = Math.Max(0, finalRect.Height - Margin.Top - Margin.Bottom);
        var desiredWidth = Math.Max(0, DesiredSize.Width - Margin.Left - Margin.Right);
        var desiredHeight = Math.Max(0, DesiredSize.Height - Margin.Top - Margin.Bottom);
        const double CenterAlignmentDivisor = 2;
        var naturalWidth = HorizontalAlignment == HorizontalAlignment.Stretch ? width : Math.Min(width, desiredWidth);
        var naturalHeight = VerticalAlignment == VerticalAlignment.Stretch ? height : Math.Min(height, desiredHeight);
        var w = double.IsNaN(Width) ? naturalWidth : Math.Min(width, Width);
        var h = double.IsNaN(Height) ? naturalHeight : Math.Min(height, Height);
        var horizontalOffset = HorizontalAlignment switch
        {
            HorizontalAlignment.Center => (width - w) / CenterAlignmentDivisor,
            HorizontalAlignment.Right => width - w,
            _ => 0,
        };
        var verticalOffset = VerticalAlignment switch
        {
            VerticalAlignment.Center => (height - h) / CenterAlignmentDivisor,
            VerticalAlignment.Bottom => height - h,
            _ => 0,
        };
        var x = finalRect.X + Margin.Left + horizontalOffset;
        var y = finalRect.Y + Margin.Top + verticalOffset;
        base.Arrange(new(x, y, w, h));
    }

    /// <summary>Performs the update layout operation.</summary>
    public virtual void UpdateLayout()
    {
        if (VisualParent is FrameworkElement parent)
        {
            parent.UpdateLayout();
        }
        else
        {
            var size = new Size(double.IsNaN(Width) ? ActualWidth : Width, double.IsNaN(Height) ? ActualHeight : Height);
            Measure(size);
            Arrange(new(0, 0, size.Width, size.Height));
        }
    }

    /// <summary>Performs the refresh bindings operation.</summary>
    internal void RefreshBindings()
    {
        foreach (var binding in _bindings.Values)
        {
            binding.Refresh();
        }
    }

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "args">The args value.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (ReferenceEquals(args.Property, StyleProperty))
        {
            RefreshResources();
        }

        if (!ReferenceEquals(args.Property, DataContextProperty))
        {
            return;
        }

        NotifyDataContextChanged();
    }

    /// <summary>Performs the on visual parent changed operation.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        RefreshResources();
        NotifyDataContextChanged();
    }

    /// <summary>Performs the add child visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void AddChildVisual(Visual child) => AttachVisual(child);

    /// <summary>Performs the remove child visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void RemoveChildVisual(Visual child) => DetachVisual(child);

    /// <summary>Performs the notify data context changed operation.</summary>
    private void NotifyDataContextChanged()
    {
        DataContextChanged?.Invoke(this, EventArgs.Empty);
        foreach (var visual in VisualChildren)
        {
            if (visual is FrameworkElement child && !child.HasLocalValue(DataContextProperty))
            {
                child.NotifyDataContextChanged();
            }
        }
    }

    /// <summary>Updates style defaults and live resource values.</summary>
    private void RefreshResources()
    {
        EnsureResourceSubscription();
        if (_refreshingResources)
        {
            return;
        }

        _refreshingResources = true;
        try
        {
            var style = HasLocalValue(StyleProperty) ? Style : TryFindResource(GetType()) as Style;
            var values = new Dictionary<DependencyProperty, object?>();
            style?.CollectValues(GetType(), [], values);
            SetStyleValue(StyleProperty, style);
            foreach (var property in _styledProperties)
            {
                if (!values.ContainsKey(property))
                {
                    ClearStyleValue(property);
                }
            }

            _styledProperties.Clear();
            foreach (var item in values)
            {
                SetStyleValue(item.Key, item.Value);
                _ = _styledProperties.Add(item.Key);
            }

            RefreshResourceReferences();

            foreach (var visual in VisualChildren)
            {
                if (visual is FrameworkElement child)
                {
                    child.RefreshResources();
                }
            }
        }
        finally
        {
            _refreshingResources = false;
        }
    }

    /// <summary>Updates local dynamic resource expressions.</summary>
    private void RefreshResourceReferences()
    {
        foreach (var reference in _resourceReferences)
        {
            var resource = TryFindResource(reference.Value);
            if (resource is null)
            {
                base.ClearValue(reference.Key);
            }
            else
            {
                base.SetValue(reference.Key, resource);
            }
        }
    }

    /// <summary>Subscribes after construction without retaining the element.</summary>
    private void EnsureResourceSubscription()
    {
        if (_resourceSubscription)
        {
            return;
        }

        _resourceSubscription = true;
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
