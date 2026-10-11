// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/FrameworkElementFactoryMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a property value that a <see cref="FrameworkElementFactory"/> sets on its elements.</summary>
internal sealed class FrameworkElementFactoryProperty : ElementPropertyBase
{
    /// <summary>The dependency property.</summary>
    private readonly DependencyProperty _property;

    /// <summary>The value, with resource references as dynamic resources.</summary>
    private readonly object _value;

    /// <summary>The factory object that owns the property.</summary>
    private readonly FrameworkElementFactoryMarkupObject _item;

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactoryProperty"/> class.</summary>
    /// <param name="property">The dependency property.</param>
    /// <param name="value">The value.</param>
    /// <param name="item">The factory object that owns the property.</param>
    internal FrameworkElementFactoryProperty(DependencyProperty property, object value, FrameworkElementFactoryMarkupObject item)
        : base(item.Manager)
    {
        _property = property;
        _value = value;
        _item = item;
    }

    /// <inheritdoc/>
    public override PropertyDescriptor PropertyDescriptor =>
        DependencyProperty.FromName(_property.Name, _item.ObjectType) == _property ? DependencyPropertyDescriptor.FromProperty(_property, _item.ObjectType) : null;

    /// <inheritdoc/>
    public override bool IsAttached => PropertyDescriptor is DependencyPropertyDescriptor { IsAttached: true };

    /// <inheritdoc/>
    public override AttributeCollection Attributes =>
        (PropertyDescriptor ?? DependencyPropertyDescriptor.FromProperty(_property, _item.ObjectType)).Attributes;

    /// <inheritdoc/>
    public override string Name => _property.Name;

    /// <inheritdoc/>
    public override Type PropertyType => _property.PropertyType;

    /// <inheritdoc/>
    public override DependencyProperty DependencyProperty => _property;

    /// <inheritdoc/>
    public override object Value => _value;

    /// <inheritdoc/>
    protected override IValueSerializerContext GetItemContext() => _item.Context;

    /// <inheritdoc/>
    protected override Type GetObjectType() => _item.ObjectType;
}
