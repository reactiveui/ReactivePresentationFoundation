// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Describes an ordered set of source bindings combined into one target value.</summary>
[Markup.ContentProperty(nameof(Bindings))]
public partial class MultiBinding : BindingBase, Markup.IAddChild
{
    /// <summary>The canonical invalid-child diagnostic.</summary>
    private const string InvalidChildMessage = "MultiBinding accepts only single-source Binding children.";

    /// <summary>The owned collection used by the content-property contract.</summary>
    private BindingCollection? _bindings;

    /// <summary>Gets the ordered child bindings.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<BindingBase> Bindings => _bindings ??= new(this);

    /// <summary>Gets or sets the synchronization direction.</summary>
    [DefaultValue(BindingMode.Default)]
    public BindingMode Mode
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    } = BindingMode.Default;

    /// <summary>Gets or sets when target edits update the sources.</summary>
    [DefaultValue(UpdateSourceTrigger.PropertyChanged)]
    public UpdateSourceTrigger UpdateSourceTrigger
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter that combines the child values.</summary>
    [DefaultValue(null)]
    public IMultiValueConverter? Converter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter parameter.</summary>
    [DefaultValue(null)]
    public object? ConverterParameter
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the converter culture.</summary>
    [TypeConverter(typeof(CultureInfoIetfLanguageTagConverter))]
    [DefaultValue(null)]
    public Globalization.CultureInfo? ConverterCulture
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Reports whether the child collection participates in serialization.</summary>
    /// <returns>Whether at least one child binding is present.</returns>
    public bool ShouldSerializeBindings() => Bindings.Count != 0;

    /// <inheritdoc/>
    void Markup.IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Bindings.Add(value as BindingBase ?? throw new ArgumentException("MultiBinding content accepts Binding objects only.", nameof(value)));
    }

    /// <inheritdoc/>
    void Markup.IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("MultiBinding content cannot contain text.", nameof(text));
    }

    /// <inheritdoc/>
    internal override BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template) =>
        CreateAggregate(target, property, template);

    /// <inheritdoc/>
    internal override bool TryGetSetterTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        mode = Mode;
        trigger = UpdateSourceTrigger;
        return true;
    }

    /// <inheritdoc/>
    internal override void ValidateForTarget(DependencyObject target, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);
        SealDefinition();
        ValidateAggregateShape();
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        var mode = Mode == BindingMode.Default ? defaultMode : Mode;
        if (mode is not (BindingMode.OneWay or BindingMode.OneTime or BindingMode.TwoWay or BindingMode.OneWayToSource))
        {
            throw new InvalidOperationException($"MultiBinding mode '{mode}' is not valid.");
        }

        ValidateChildren();
    }

    /// <inheritdoc/>
    internal override BindingExpressionBase? CreateNonvisualExpression(DependencyObject target, DependencyProperty property)
    {
        ValidateForTarget(target, property);
        return CreateAggregate(target, property, false);
    }

    /// <summary>Creates the aggregate expression for any target.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <returns>The new expression.</returns>
    private MultiBindingExpression CreateAggregate(DependencyObject target, DependencyProperty property, bool template)
    {
        SealDefinition();
        var children = new Binding[Bindings.Count];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = (Binding)Bindings[index];
        }

        return new(target, property, this, template, children);
    }

    /// <summary>Validates the definition-level aggregate contract.</summary>
    private void ValidateAggregateShape()
    {
        _ = Converter is not null || !string.IsNullOrEmpty(StringFormat)
            ? true
            : throw new InvalidOperationException("MultiBinding requires either a Converter or a nonempty StringFormat.");
    }

    /// <summary>Validates child directions and source-update triggers.</summary>
    private void ValidateChildren()
    {
        foreach (var binding in Bindings)
        {
            if (binding is not Binding child)
            {
                throw new NotSupportedException(InvalidChildMessage);
            }

            if (child.UpdateSourceTrigger is UpdateSourceTrigger.LostFocus or UpdateSourceTrigger.Explicit)
            {
                throw new InvalidOperationException("A MultiBinding child UpdateSourceTrigger must be Default or PropertyChanged.");
            }
        }
    }

    /// <summary>Preserves WPF's child type and null restrictions.</summary>
    internal sealed class BindingCollection : Collection<BindingBase>
    {
        /// <summary>The definition whose sealing state controls collection mutation.</summary>
        private readonly MultiBinding _owner;

        /// <summary>Initializes a new instance of the <see cref="BindingCollection"/> class.</summary>
        /// <param name="owner">The definition owning these child bindings.</param>
        internal BindingCollection(MultiBinding owner) => _owner = owner;

        /// <summary>Validates one collection value.</summary>
        /// <param name="item">The requested child definition.</param>
        internal static void ValidateItem(BindingBase item)
        {
            ArgumentNullException.ThrowIfNull(item);
            _ = item is Binding ? true : throw new NotSupportedException(InvalidChildMessage);
        }

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            _owner.CheckSealed();
            base.ClearItems();
        }

        /// <inheritdoc/>
        protected override void InsertItem(int index, BindingBase item)
        {
            ValidateItem(item);
            _owner.CheckSealed();
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            _owner.CheckSealed();
            base.RemoveItem(index);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, BindingBase item)
        {
            ValidateItem(item);
            _owner.CheckSealed();
            base.SetItem(index, item);
        }
    }
}
