// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.ComponentModel;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Forwards serializer queries to the context of an item and reports the descriptor of its property.</summary>
internal sealed class ElementPropertyContext : ValueSerializerContextWrapper
{
    /// <summary>The property whose descriptor is reported.</summary>
    private readonly ElementPropertyBase _property;

    /// <summary>Initializes a new instance of the <see cref="ElementPropertyContext"/> class.</summary>
    /// <param name="property">The property.</param>
    /// <param name="baseContext">The context of the item that owns the property.</param>
    internal ElementPropertyContext(ElementPropertyBase property, IValueSerializerContext baseContext)
        : base(baseContext) => _property = property;

    /// <inheritdoc/>
    public override PropertyDescriptor PropertyDescriptor => _property.PropertyDescriptor;
}
