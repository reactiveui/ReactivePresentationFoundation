// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes a property that belongs to an <see cref="ElementMarkupObject"/>.</summary>
internal abstract class ElementObjectPropertyBase : ElementPropertyBase
{
    /// <summary>Initializes a new instance of the <see cref="ElementObjectPropertyBase"/> class.</summary>
    /// <param name="obj">The object that owns the property.</param>
    protected ElementObjectPropertyBase(ElementMarkupObject obj)
        : base(obj.Manager) => Owner = obj;

    /// <summary>Gets the object that owns the property.</summary>
    protected ElementMarkupObject Owner { get; }

    /// <inheritdoc/>
    protected override IValueSerializerContext GetItemContext() => Owner.Context;

    /// <inheritdoc/>
    protected override Type GetObjectType() => Owner.ObjectType;
}
