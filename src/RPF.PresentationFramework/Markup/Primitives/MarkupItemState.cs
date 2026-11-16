// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Holds what the writer has collected about one element while it writes the attributes.</summary>
internal sealed class MarkupItemState
{
    /// <summary>The properties written as property elements, or null when there are none.</summary>
    private List<MarkupProperty> _composites;

    /// <summary>Initializes a new instance of the <see cref="MarkupItemState"/> class.</summary>
    /// <param name="item">The object being written.</param>
    /// <param name="scope">The scope of the element.</param>
    /// <param name="prefix">The prefix of the element.</param>
    /// <param name="uri">The namespace of the element.</param>
    internal MarkupItemState(MarkupObject item, MarkupScope scope, string prefix, string uri)
    {
        Item = item;
        Scope = scope;
        Prefix = prefix;
        Uri = uri;
        ContentPropertyAttribute = item.Attributes[typeof(ContentPropertyAttribute)] as ContentPropertyAttribute;
        XmlLangPropertyAttribute = item.Attributes[typeof(XmlLangPropertyAttribute)] as XmlLangPropertyAttribute;
        UidPropertyAttribute = item.Attributes[typeof(UidPropertyAttribute)] as UidPropertyAttribute;
    }

    /// <summary>Gets the object being written.</summary>
    internal MarkupObject Item { get; }

    /// <summary>Gets the scope of the element.</summary>
    internal MarkupScope Scope { get; }

    /// <summary>Gets the prefix of the element.</summary>
    internal string Prefix { get; }

    /// <summary>Gets the namespace of the element.</summary>
    internal string Uri { get; }

    /// <summary>Gets the content property attribute of the object type.</summary>
    internal ContentPropertyAttribute ContentPropertyAttribute { get; }

    /// <summary>Gets the xml:lang property attribute of the object type.</summary>
    internal XmlLangPropertyAttribute XmlLangPropertyAttribute { get; }

    /// <summary>Gets the uid property attribute of the object type.</summary>
    internal UidPropertyAttribute UidPropertyAttribute { get; }

    /// <summary>Gets or sets the property that is written as the content of the element.</summary>
    internal MarkupProperty ContentProperty { get; set; }

    /// <summary>Gets the names of the properties that have been written.</summary>
    internal Dictionary<string, string> WrittenAttributes { get; } = [];

    /// <summary>Gets or sets the properties that wait for the properties they depend on.</summary>
    internal PartiallyOrderedList<string, MarkupProperty> DeferredProperties { get; set; }

    /// <summary>Gets the properties written as property elements, or null when there are none.</summary>
    internal List<MarkupProperty> Composites => _composites;

    /// <summary>Records a property that is written as a property element.</summary>
    /// <param name="property">The property.</param>
    internal void AddComposite(MarkupProperty property)
    {
        _composites ??= [];
        _composites.Add(property);
    }
}
