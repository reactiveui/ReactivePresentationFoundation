// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.Collections;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes the items of an object that is a collection as its content.</summary>
internal sealed class ElementItemsPseudoProperty : ElementPseudoPropertyBase
{
    /// <summary>The collection.</summary>
    private readonly IEnumerable _items;

    /// <summary>Initializes a new instance of the <see cref="ElementItemsPseudoProperty"/> class.</summary>
    /// <param name="value">The collection.</param>
    /// <param name="type">The type of the pseudo property.</param>
    /// <param name="obj">The collection object.</param>
    internal ElementItemsPseudoProperty(IEnumerable value, Type type, ElementMarkupObject obj)
        : base(value, type, obj) => _items = value;

    /// <inheritdoc/>
    public override string Name => "Items";

    /// <inheritdoc/>
    public override bool IsContent => true;

    /// <inheritdoc/>
    public override bool IsComposite => true;

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            foreach (var instance in _items)
            {
                yield return new ElementMarkupObject(instance, Manager);
            }
        }
    }
}
