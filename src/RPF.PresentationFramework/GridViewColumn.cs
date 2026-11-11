// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Represents a column that displays data in a <see cref="GridView"/>.</summary>
/// <remarks>
/// RPF sizes an auto-width column to the widest header or cell it has measured; the width never shrinks while the column stays in use.
/// </remarks>
[ContentProperty(nameof(Header))]
[StyleTypedProperty(Property = nameof(HeaderContainerStyle), StyleTargetType = typeof(GridViewColumnHeader))]
public class GridViewColumn : DependencyObject, INotifyPropertyChanged
{
    /// <summary>Identifies the <see cref="Header"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
        nameof(Header),
        typeof(object),
        typeof(GridViewColumn),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(Header))));

    /// <summary>Identifies the <see cref="HeaderContainerStyle"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderContainerStyleProperty = DependencyProperty.Register(
        nameof(HeaderContainerStyle),
        typeof(Style),
        typeof(GridViewColumn),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(HeaderContainerStyle))));

    /// <summary>Identifies the <see cref="HeaderTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateProperty = DependencyProperty.Register(
        nameof(HeaderTemplate),
        typeof(DataTemplate),
        typeof(GridViewColumn),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(HeaderTemplate))));

    /// <summary>Identifies the <see cref="HeaderTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderTemplateSelectorProperty = DependencyProperty.Register(
        nameof(HeaderTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(GridViewColumn),
        new FrameworkPropertyMetadata(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(HeaderTemplateSelector))));

    /// <summary>Identifies the <see cref="HeaderStringFormat"/> dependency property.</summary>
    public static readonly DependencyProperty HeaderStringFormatProperty = DependencyProperty.Register(
        nameof(HeaderStringFormat),
        typeof(string),
        typeof(GridViewColumn),
        new FrameworkPropertyMetadata(null, static (d, e) => ((GridViewColumn)d).OnHeaderStringFormatChanged((string?)e.OldValue, (string?)e.NewValue)));

    /// <summary>Identifies the <see cref="CellTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty CellTemplateProperty = DependencyProperty.Register(
        nameof(CellTemplate),
        typeof(DataTemplate),
        typeof(GridViewColumn),
        new(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(CellTemplate))));

    /// <summary>Identifies the <see cref="CellTemplateSelector"/> dependency property.</summary>
    public static readonly DependencyProperty CellTemplateSelectorProperty = DependencyProperty.Register(
        nameof(CellTemplateSelector),
        typeof(DataTemplateSelector),
        typeof(GridViewColumn),
        new(null, static (d, _) => ((GridViewColumn)d).RaisePropertyChanged(nameof(CellTemplateSelector))));

    /// <summary>Identifies the <see cref="Width"/> dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = FrameworkElement.WidthProperty.AddOwner(
        typeof(GridViewColumn),
        new(double.NaN, static (d, _) => ((GridViewColumn)d).OnWidthChanged()));

    /// <summary>Stores the largest measured width of the column's content.</summary>
    private double _desiredWidth;

    /// <summary>Stores the owner that supplies the inheritance context.</summary>
    private DependencyObject? _inheritanceContext;

    /// <summary>Stores the subscribers of the property change notification.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="GridViewColumn"/> class.</summary>
    public GridViewColumn() => ResetPrivateData();

    /// <inheritdoc/>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets or sets the content of the header of the column.</summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }

    /// <summary>Gets or sets the style to apply to the column header.</summary>
    public Style? HeaderContainerStyle { get => (Style?)GetValue(HeaderContainerStyleProperty); set => SetValue(HeaderContainerStyleProperty, value); }

    /// <summary>Gets or sets the template to use to display the content of the column header.</summary>
    public DataTemplate? HeaderTemplate { get => (DataTemplate?)GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }

    /// <summary>Gets or sets the selector that provides logic to select a template for the column header.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? HeaderTemplateSelector { get => (DataTemplateSelector?)GetValue(HeaderTemplateSelectorProperty); set => SetValue(HeaderTemplateSelectorProperty, value); }

    /// <summary>Gets or sets a composite string that specifies how to format the header if it is displayed as a string.</summary>
    public string? HeaderStringFormat { get => (string?)GetValue(HeaderStringFormatProperty); set => SetValue(HeaderStringFormatProperty, value); }

    /// <summary>Gets or sets the data item that is bound to the column cells.</summary>
    public BindingBase? DisplayMemberBinding
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            RaisePropertyChanged(nameof(DisplayMemberBinding));
        }
    }

    /// <summary>Gets or sets the template to use to display the contents of a column cell.</summary>
    public DataTemplate? CellTemplate { get => (DataTemplate?)GetValue(CellTemplateProperty); set => SetValue(CellTemplateProperty, value); }

    /// <summary>Gets or sets the selector that provides logic to select a template for the column cells.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DataTemplateSelector? CellTemplateSelector { get => (DataTemplateSelector?)GetValue(CellTemplateSelectorProperty); set => SetValue(CellTemplateSelectorProperty, value); }

    /// <summary>Gets or sets the requested width of the column; <see cref="double.NaN"/> sizes the column to its content.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double Width { get => (double)GetValue(WidthProperty)!; set => SetValue(WidthProperty, value); }

    /// <summary>Gets the actual width of the column.</summary>
    public double ActualWidth
    {
        get;
        private set
        {
            if (!double.IsFinite(value) || value < 0 || Math.Abs(field - value) < double.Epsilon)
            {
                return;
            }

            field = value;
            RaisePropertyChanged(nameof(ActualWidth));
        }
    }

    /// <inheritdoc/>
    internal override DependencyObject? InheritanceContext => _inheritanceContext;

    /// <summary>Gets the largest width measured for the column content.</summary>
    internal double DesiredWidth => _desiredWidth;

    /// <summary>Gets or sets a value indicating whether the column owns a collection.</summary>
    internal bool IsInCollection { get; set; }

    /// <inheritdoc/>
    public override string ToString() => $"{GetType()}: {Header}";

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        if (ReferenceEquals(_inheritanceContext, context))
        {
            return;
        }

        _inheritanceContext = context;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        if (!ReferenceEquals(_inheritanceContext, context))
        {
            return;
        }

        _inheritanceContext = null;
        OnInheritanceContextChanged(EventArgs.Empty);
    }

    /// <summary>Grows the content width of an auto-sized column.</summary>
    /// <param name="width">The measured width of a header or cell.</param>
    /// <returns>The resulting content width.</returns>
    internal double EnsureWidth(double width)
    {
        if (width > _desiredWidth)
        {
            _desiredWidth = width;
            UpdateActualWidth();
        }

        return _desiredWidth;
    }

    /// <summary>Discards measured widths.</summary>
    internal void ResetPrivateData()
    {
        _desiredWidth = 0;
        UpdateActualWidth();
    }

    /// <summary>Raises the property change notification.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnPropertyChanged(PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, e);

    /// <summary>Called when <see cref="HeaderStringFormat"/> changes.</summary>
    /// <param name="oldHeaderStringFormat">The previous format.</param>
    /// <param name="newHeaderStringFormat">The new format.</param>
    protected virtual void OnHeaderStringFormatChanged(string? oldHeaderStringFormat, string? newHeaderStringFormat)
    {
    }

    /// <summary>Raises <see cref="OnPropertyChanged(PropertyChangedEventArgs)"/> for a property name.</summary>
    /// <param name="name">The property name.</param>
    private void RaisePropertyChanged(string name) => OnPropertyChanged(new(name));

    /// <summary>Applies a changed requested width.</summary>
    private void OnWidthChanged()
    {
        UpdateActualWidth();
        RaisePropertyChanged(nameof(Width));
    }

    /// <summary>Recomputes the actual width from the requested and measured widths.</summary>
    private void UpdateActualWidth()
    {
        var width = Width;
        ActualWidth = double.IsNaN(width) ? _desiredWidth : width;
    }
}
