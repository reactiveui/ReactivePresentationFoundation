// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Data;

/// <summary>Describes an ordered set of source bindings combined into one target value.</summary>
[Markup.ContentProperty(nameof(Bindings))]
public class MultiBinding : BindingBase, Markup.IAddChild
{
    /// <summary>The canonical invalid-child diagnostic.</summary>
    private const string InvalidChildMessage = "MultiBinding accepts only single-source Binding children.";

    /// <summary>The owned collection used by the content-property contract.</summary>
    private readonly BindingCollection _bindings;

    /// <summary>Initializes a new instance of the <see cref="MultiBinding"/> class.</summary>
    public MultiBinding() => _bindings = [];

    /// <summary>Gets the ordered child bindings.</summary>
    public Collection<BindingBase> Bindings => _bindings;

    /// <summary>Gets or sets the synchronization direction.</summary>
    public BindingMode Mode { get; set; } = BindingMode.Default;

    /// <summary>Gets or sets when target edits update the sources.</summary>
    public UpdateSourceTrigger UpdateSourceTrigger { get; set; }

    /// <summary>Gets or sets the converter that combines the child values.</summary>
    public IMultiValueConverter? Converter { get; set; }

    /// <summary>Gets or sets the converter parameter.</summary>
    public object? ConverterParameter { get; set; }

    /// <summary>Gets or sets the converter culture.</summary>
    public Globalization.CultureInfo? ConverterCulture { get; set; }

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
    internal override BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template)
    {
        _bindings.Seal();
        var children = new Binding[_bindings.Count];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = (Binding)_bindings[index];
        }

        return new MultiBindingExpression(target, property, this, template, children);
    }

    /// <inheritdoc/>
    internal override void ValidateForTarget(FrameworkElement target, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(property);
        ValidateAggregateShape();
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        var mode = Mode == BindingMode.Default ? defaultMode : Mode;
        if (mode is not (BindingMode.OneWay or BindingMode.OneTime))
        {
            throw new NotSupportedException("MultiBinding currently supports OneWay and OneTime target transfer. Source-writing modes are not yet supported.");
        }

        ValidateChildren();
    }

    /// <summary>Validates the definition-level aggregate contract.</summary>
    private void ValidateAggregateShape()
    {
        _ = _bindings.Count != 0
            ? true
            : throw new InvalidOperationException("MultiBinding requires at least one child Binding.");
        _ = Converter is not null || !string.IsNullOrEmpty(StringFormat)
            ? true
            : throw new InvalidOperationException("MultiBinding requires either a Converter or a nonempty StringFormat.");
        _ = string.IsNullOrEmpty(BindingGroupName)
            ? true
            : throw new NotSupportedException("MultiBinding source transactions are not yet supported by BindingGroup.");
    }

    /// <summary>Validates child directions and source-update triggers.</summary>
    private void ValidateChildren()
    {
        foreach (var binding in _bindings)
        {
            if (binding is not Binding child)
            {
                throw new NotSupportedException(InvalidChildMessage);
            }

            if (child.Mode == BindingMode.OneWayToSource)
            {
                throw new NotSupportedException("A OneWayToSource child cannot participate in a target-reading MultiBinding.");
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
        /// <summary>Tracks whether the owning definition has created an expression.</summary>
        private bool _sealed;

        /// <summary>Validates one collection value.</summary>
        /// <param name="item">The requested child definition.</param>
        internal static void ValidateItem(BindingBase item)
        {
            ArgumentNullException.ThrowIfNull(item);
            _ = item is Binding ? true : throw new NotSupportedException(InvalidChildMessage);
        }

        /// <summary>Prevents subsequent collection mutation.</summary>
        internal void Seal() => _sealed = true;

        /// <inheritdoc/>
        protected override void ClearItems()
        {
            CheckMutable();
            base.ClearItems();
        }

        /// <inheritdoc/>
        protected override void InsertItem(int index, BindingBase item)
        {
            CheckMutable();
            ValidateItem(item);
            base.InsertItem(index, item);
        }

        /// <inheritdoc/>
        protected override void RemoveItem(int index)
        {
            CheckMutable();
            base.RemoveItem(index);
        }

        /// <inheritdoc/>
        protected override void SetItem(int index, BindingBase item)
        {
            CheckMutable();
            ValidateItem(item);
            base.SetItem(index, item);
        }

        /// <summary>Checks collection mutability after the definition has been attached.</summary>
        private void CheckMutable()
        {
            if (!_sealed)
            {
                return;
            }

            throw new InvalidOperationException("A MultiBinding child collection cannot be changed after attachment.");
        }
    }
}
