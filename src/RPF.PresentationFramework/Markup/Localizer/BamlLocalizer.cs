// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Baml2006;
using System.Xaml;

namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Extracts localizable resources from a BAML stream.</summary>
public class BamlLocalizer
{
    /// <summary>The name given to the content property of an element.</summary>
    private const string ContentPropertyName = "$Content";

    /// <summary>The BAML stream.</summary>
    private readonly Stream _bamlStream;

    /// <summary>The resolver of localizability attributes, or null.</summary>
    private readonly BamlLocalizabilityResolver _resolver;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream.</param>
    public BamlLocalizer(Stream source)
        : this(source, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream.</param>
    /// <param name="resolver">The resolver of localizability attributes.</param>
    public BamlLocalizer(Stream source, BamlLocalizabilityResolver resolver)
        : this(source, resolver, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream.</param>
    /// <param name="resolver">The resolver of localizability attributes.</param>
    /// <param name="comments">The localization comments. They are accepted but not interpreted.</param>
    public BamlLocalizer(Stream source, BamlLocalizabilityResolver resolver, TextReader comments)
    {
        ArgumentNullException.ThrowIfNull(source);
        _bamlStream = source;
        _resolver = resolver;
        _ = comments;
    }

    /// <summary>Occurs when a localization error is found.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares this delegate type, so the public contract keeps it.")]
    public event BamlLocalizerErrorNotifyEventHandler ErrorNotify;

    /// <summary>Extracts the localizable resources of the BAML stream.</summary>
    /// <returns>The resources keyed by Uid, class and property.</returns>
    public BamlLocalizationDictionary ExtractResources()
    {
        _bamlStream.Position = 0;
        BamlLocalizationDictionary dictionary = new();
        Stack<ElementState> elements = new();
        using Baml2006Reader reader = new(_bamlStream);
        while (reader.Read())
        {
            Process(reader, elements, dictionary);
        }

        return dictionary;
    }

    /// <summary>Writes the BAML with the localized resources applied.</summary>
    /// <param name="stream">The stream that receives the BAML.</param>
    /// <param name="updates">The localized resources.</param>
    /// <exception cref="NotSupportedException">Always; the BAML writer is not available.</exception>
    public void UpdateBaml(Stream stream, BamlLocalizationDictionary updates)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(updates);
        throw new NotSupportedException("Writing BAML is not supported.");
    }

    /// <summary>Raises the <see cref="ErrorNotify"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnErrorNotify(BamlLocalizerErrorNotifyEventArgs e) => ErrorNotify?.Invoke(this, e);

    /// <summary>Records a string value of the current member.</summary>
    /// <param name="element">The open element.</param>
    /// <param name="value">The value.</param>
    private static void RecordValue(ElementState element, string value)
    {
        var member = element.Member;
        if (member is null || value is null)
        {
            return;
        }

        if (member == XamlLanguage.Uid)
        {
            element.Uid = value;
        }
        else if (!member.IsDirective)
        {
            var name = member == element.Type.ContentProperty ? ContentPropertyName : member.Name;
            element.Properties.Add(new(name, value));
        }
    }

    /// <summary>Applies one node of the reader to the element stack.</summary>
    /// <param name="reader">The reader positioned on the node.</param>
    /// <param name="elements">The open elements.</param>
    /// <param name="dictionary">The extracted resources.</param>
    private void Process(Baml2006Reader reader, Stack<ElementState> elements, BamlLocalizationDictionary dictionary)
    {
        var node = reader.NodeType;
        if (node is XamlNodeType.StartObject or XamlNodeType.GetObject)
        {
            elements.Push(new(reader.Type));
        }
        else if (node == XamlNodeType.StartMember)
        {
            elements.Peek().Member = reader.Member;
        }
        else if (node == XamlNodeType.EndMember)
        {
            elements.Peek().Member = null;
        }
        else if (node == XamlNodeType.Value)
        {
            RecordValue(elements.Peek(), reader.Value as string);
        }
        else if (node == XamlNodeType.EndObject)
        {
            Complete(elements.Pop(), dictionary);
        }
    }

    /// <summary>Adds the localizable properties of a finished element to the dictionary.</summary>
    /// <param name="element">The element.</param>
    /// <param name="dictionary">The resources.</param>
    private void Complete(ElementState element, BamlLocalizationDictionary dictionary)
    {
        if (element.Uid is null)
        {
            return;
        }

        var className = element.Type.UnderlyingType?.FullName ?? element.Type.Name;
        var assembly = element.Type.UnderlyingType?.Assembly.GetName().Name;
        foreach (var property in element.Properties)
        {
            var attribute = _resolver?.GetPropertyLocalizability(assembly, className, property.Key);
            if (attribute is not null && attribute.Category == LocalizationCategory.NeverLocalize)
            {
                continue;
            }

            Add(dictionary, new(element.Uid, className, property.Key), property.Value, attribute);
        }
    }

    /// <summary>Adds a resource, reporting duplicates.</summary>
    /// <param name="dictionary">The resources.</param>
    /// <param name="key">The resource key.</param>
    /// <param name="content">The content.</param>
    /// <param name="attribute">The localizability, or null.</param>
    private void Add(BamlLocalizationDictionary dictionary, BamlLocalizableResourceKey key, string content, LocalizabilityAttribute attribute)
    {
        if (dictionary.Contains(key))
        {
            OnErrorNotify(new(key, BamlLocalizerError.DuplicateUid));
            return;
        }

        var category = attribute?.Category ?? LocalizationCategory.Text;
        var modifiable = attribute is null || attribute.Modifiability != Modifiability.Unmodifiable;
        var readable = attribute is null || attribute.Readability != Readability.Unreadable;
        dictionary.Add(key, new(content, null, category, modifiable, readable));
    }

    /// <summary>Tracks an element while its nodes are read.</summary>
    private sealed class ElementState
    {
        /// <summary>Initializes a new instance of the <see cref="ElementState"/> class.</summary>
        /// <param name="type">The type of the element.</param>
        internal ElementState(XamlType type) => Type = type;

        /// <summary>Gets the type of the element.</summary>
        internal XamlType Type { get; }

        /// <summary>Gets or sets the member being read.</summary>
        internal XamlMember Member { get; set; }

        /// <summary>Gets or sets the x:Uid of the element.</summary>
        internal string Uid { get; set; }

        /// <summary>Gets the string properties read for the element.</summary>
        internal List<KeyValuePair<string, string>> Properties { get; } = [];
    }
}
