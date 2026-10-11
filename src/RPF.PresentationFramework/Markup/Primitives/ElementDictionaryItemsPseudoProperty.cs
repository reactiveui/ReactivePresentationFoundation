// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/ElementMarkupObject.cs.
using System.Collections;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Describes the entries of an object that is a dictionary as its content.</summary>
internal sealed class ElementDictionaryItemsPseudoProperty : ElementPseudoPropertyBase
{
    /// <summary>The dictionary.</summary>
    private readonly IDictionary _entries;

    /// <summary>Initializes a new instance of the <see cref="ElementDictionaryItemsPseudoProperty"/> class.</summary>
    /// <param name="value">The dictionary.</param>
    /// <param name="type">The type of the pseudo property.</param>
    /// <param name="obj">The dictionary object.</param>
    internal ElementDictionaryItemsPseudoProperty(IDictionary value, Type type, ElementMarkupObject obj)
        : base(value, type, obj) => _entries = value;

    /// <inheritdoc/>
    public override string Name => "Entries";

    /// <inheritdoc/>
    public override bool IsContent => true;

    /// <inheritdoc/>
    public override bool IsComposite => true;

    /// <inheritdoc/>
    public override IEnumerable<MarkupObject> Items
    {
        get
        {
            foreach (DictionaryEntry entry in _entries)
            {
                var item = new ElementMarkupObject(entry.Value, Manager);
                item.SetKey(new(entry.Key, typeof(object), item));
                yield return item;
            }
        }
    }
}
