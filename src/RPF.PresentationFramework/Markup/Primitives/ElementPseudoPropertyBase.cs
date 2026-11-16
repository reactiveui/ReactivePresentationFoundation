// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a part of an object that is not a property, such as its key, its constructor arguments or its items.</summary>
internal abstract class ElementPseudoPropertyBase : ElementObjectPropertyBase
{
    /// <summary>The raw value.</summary>
    private readonly object _value;

    /// <summary>The type of the pseudo property.</summary>
    private readonly Type _type;

    /// <summary>Initializes a new instance of the <see cref="ElementPseudoPropertyBase"/> class.</summary>
    /// <param name="value">The raw value.</param>
    /// <param name="type">The type of the pseudo property.</param>
    /// <param name="obj">The object that owns the pseudo property.</param>
    protected ElementPseudoPropertyBase(object value, Type type, ElementMarkupObject obj)
        : base(obj)
    {
        _value = value;
        _type = type;
    }

    /// <inheritdoc/>
    public override Type PropertyType => _type;

    /// <inheritdoc/>
    public override object Value => ElementProperty.CheckForMarkupExtension(PropertyType, _value, Context, true);

    /// <inheritdoc/>
    public override AttributeCollection Attributes => AttributeCollection.Empty;

    /// <inheritdoc/>
    public override IEnumerable<Type> TypeReferences => [];
}
