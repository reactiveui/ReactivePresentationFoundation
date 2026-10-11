// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides framework element behavior.</summary>
public class FrameworkElement : UIElement
{
    /// <summary>Stores the data context property.</summary>
    public static readonly DependencyProperty DataContextProperty = DependencyProperty.Register(nameof(DataContext), typeof(object), typeof(FrameworkElement));

    /// <summary>Stores the bindings.</summary>
    private readonly Dictionary<string, Data.BindingExpression> _bindings = [];

    /// <summary>Notifies subscribers when the data context changed changes.</summary>
    public event EventHandler? DataContextChanged;

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the margin.</summary>
    public Thickness Margin { get; set; }

    /// <summary>Gets or sets the width.</summary>
    public double Width { get; set; } = double.NaN;

    /// <summary>Gets or sets the height.</summary>
    public double Height { get; set; } = double.NaN;

    /// <summary>Gets the actual width.</summary>
    public double ActualWidth => RenderSize.Width;

    /// <summary>Gets the actual height.</summary>
    public double ActualHeight => RenderSize.Height;

    /// <summary>Gets or sets the horizontal alignment.</summary>
    public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Stretch;

    /// <summary>Gets or sets the vertical alignment.</summary>
    public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Stretch;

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

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dependencyProperty">The dependencyProperty value.</param>
    public override void ClearValue(DependencyProperty dependencyProperty)
    {
        var previous = GetValue(dependencyProperty);
        var wasLocal = HasLocalValue(dependencyProperty);
        base.ClearValue(dependencyProperty);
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
}
