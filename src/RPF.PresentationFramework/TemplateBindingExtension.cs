// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>Represents a template binding that can be set on the nodes of a template visual tree.</summary>
[TypeConverter(typeof(TemplateBindingExtensionConverter))]
[MarkupExtensionReturnType(typeof(object))]
public class TemplateBindingExtension : MarkupExtension
{
    /// <summary>The templated-parent property to bind to.</summary>
    private DependencyProperty? _property;

    /// <summary>The optional converter between the source and target.</summary>
    private IValueConverter? _converter;

    /// <summary>The optional converter parameter.</summary>
    private object? _parameter;

    /// <summary>Initializes a new instance of the <see cref="TemplateBindingExtension"/> class.</summary>
    public TemplateBindingExtension()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TemplateBindingExtension"/> class.</summary>
    /// <param name="property">The templated-parent property to bind to.</param>
    public TemplateBindingExtension(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        _property = property;
    }

    /// <summary>Gets or sets the templated-parent property to bind to.</summary>
    [ConstructorArgument("property")]
    public DependencyProperty Property
    {
        get => _property!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _property = value;
        }
    }

    /// <summary>Gets or sets the converter interposed between the source and target properties.</summary>
    [DefaultValue(null)]
    public IValueConverter Converter
    {
        get => _converter!;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _converter = value;
        }
    }

    /// <summary>Gets or sets the parameter passed to the converter.</summary>
    [DefaultValue(null)]
    public object ConverterParameter
    {
        get => _parameter!;
        set => _parameter = value;
    }

    /// <summary>Creates the expression that represents this template binding.</summary>
    /// <param name="serviceProvider">Optional target services.</param>
    /// <returns>A <see cref="TemplateBindingExpression"/> for this extension.</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (_property is null)
        {
            throw new InvalidOperationException(TemplateBindingResources.GetString("MarkupExtensionProperty"));
        }

        return new TemplateBindingExpression(this);
    }

    /// <summary>Lowers this extension to the equivalent binding against the templated parent.</summary>
    /// <returns>A binding to the templated parent, one-way for a read-only property such as a scroll offset.</returns>
    internal Binding CreateBinding() => new()
    {
        Path = new(_property!),
        RelativeSource = new(RelativeSourceMode.TemplatedParent),
        Mode = _property!.ReadOnly ? BindingMode.OneWay : BindingMode.Default,
        Converter = _converter,
        ConverterParameter = _parameter,
    };
}
