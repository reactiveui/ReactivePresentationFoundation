// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeMap.cs.
using System.Windows.Markup.Localizer;
using System.Xml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// The resolver that the localization uses. It delegates to the resolver of the caller, caches the answers, resolves the classes
/// of the BAML itself, and answers with the localization comments of a comment document and of the BAML.
/// </summary>
internal sealed class InternalBamlLocalizabilityResolver : BamlLocalizabilityResolver
{
    /// <summary>The initial capacity of the caches of the resolver.</summary>
    private const int InitialCapacity = 8;

    /// <summary>The number of elements whose comments are cached.</summary>
    private const int CommentCacheSize = 8;

    /// <summary>The resolver of the caller, or null.</summary>
    private readonly BamlLocalizabilityResolver _externalResolver;

    /// <summary>The localizer that receives the errors.</summary>
    private readonly BamlLocalizer _localizer;

    /// <summary>The reader of the localization comment document, or null.</summary>
    private readonly TextReader _commentingText;

    /// <summary>The assemblies that the BAML uses.</summary>
    private List<string> _assemblyNames;

    /// <summary>The index of the assembly of each class that the BAML uses.</summary>
    private Dictionary<string, int> _classNameToAssemblyIndex;

    /// <summary>The cached localizability of classes.</summary>
    private Dictionary<string, ElementLocalizability> _classAttributeTable;

    /// <summary>The cached localizability of properties.</summary>
    private Dictionary<string, LocalizabilityAttribute> _propertyAttributeTable;

    /// <summary>The cached comments, which are reused in turn.</summary>
    private ElementComments[] _comments;

    /// <summary>The index of the slot of the cache that is reused next.</summary>
    private int _commentsIndex;

    /// <summary>The localization comment document, or null when there is none.</summary>
    private XmlDocument _commentsDocument;

    /// <summary>Initializes a new instance of the <see cref="InternalBamlLocalizabilityResolver"/> class.</summary>
    /// <param name="localizer">The localizer that receives the errors.</param>
    /// <param name="externalResolver">The resolver of the caller, or null.</param>
    /// <param name="comments">The localization comment document, or null.</param>
    internal InternalBamlLocalizabilityResolver(BamlLocalizer localizer, BamlLocalizabilityResolver externalResolver, TextReader comments)
    {
        _localizer = localizer;
        _externalResolver = externalResolver;
        _commentingText = comments;
    }

    /// <summary>Gets the localizability that applies when nothing is set, which inherits every part.</summary>
    private static LocalizabilityAttribute DefaultAttribute => new(LocalizationCategory.Inherit)
    {
        Modifiability = Modifiability.Inherit,
        Readability = Readability.Inherit,
    };

    /// <inheritdoc/>
    public override ElementLocalizability GetElementLocalizability(string assembly, string className)
    {
        if (_externalResolver is null || string.IsNullOrEmpty(assembly) || string.IsNullOrEmpty(className))
        {
            return new(null, DefaultAttribute);
        }

        if (_classAttributeTable.TryGetValue(className, out var cached))
        {
            return cached;
        }

        var loc = _externalResolver.GetElementLocalizability(assembly, className);
        if (loc?.Attribute is null)
        {
            loc = new(null, DefaultAttribute);
        }

        _classAttributeTable[className] = loc;
        return loc;
    }

    /// <inheritdoc/>
    public override LocalizabilityAttribute GetPropertyLocalizability(string assembly, string className, string property)
    {
        if (_externalResolver is null || string.IsNullOrEmpty(assembly) || string.IsNullOrEmpty(className) || string.IsNullOrEmpty(property))
        {
            return DefaultAttribute;
        }

        var fullName = $"{className}:{property}";
        if (_propertyAttributeTable.TryGetValue(fullName, out var cached))
        {
            return cached;
        }

        var loc = _externalResolver.GetPropertyLocalizability(assembly, className, property) ?? DefaultAttribute;
        _propertyAttributeTable[fullName] = loc;
        return loc;
    }

    /// <inheritdoc/>
    public override string ResolveFormattingTagToClass(string formattingTag)
    {
        foreach (var pair in _classAttributeTable)
        {
            if (SameText(pair.Value.FormattingTag, formattingTag))
            {
                return pair.Key;
            }
        }

        if (_externalResolver is null)
        {
            return null;
        }

        var className = _externalResolver.ResolveFormattingTagToClass(formattingTag);
        if (string.IsNullOrEmpty(className))
        {
            return className;
        }

        if (_classAttributeTable.TryGetValue(className, out var known))
        {
            known.FormattingTag = formattingTag;
        }
        else
        {
            _classAttributeTable[className] = new(formattingTag, null);
        }

        return className;
    }

    /// <inheritdoc/>
    public override string ResolveAssemblyFromClass(string className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return string.Empty;
        }

        if (_classNameToAssemblyIndex.TryGetValue(className, out var index))
        {
            return _assemblyNames[index];
        }

        if (_externalResolver is null)
        {
            return null;
        }

        var assemblyName = _externalResolver.ResolveAssemblyFromClass(className);
        AddClassAndAssembly(className, assemblyName);
        return assemblyName;
    }

    /// <summary>Remembers the assembly of a class that the BAML uses.</summary>
    /// <param name="className">The full name of the class.</param>
    /// <param name="assemblyName">The full name of its assembly.</param>
    internal void AddClassAndAssembly(string className, string assemblyName)
    {
        if (assemblyName is null || _classNameToAssemblyIndex.ContainsKey(className))
        {
            return;
        }

        var index = _assemblyNames.IndexOf(assemblyName);
        if (index < 0)
        {
            _assemblyNames.Add(assemblyName);
            index = _assemblyNames.Count - 1;
        }

        _classNameToAssemblyIndex.Add(className, index);
    }

    /// <summary>Prepares the caches and loads the comment document.</summary>
    internal void InitLocalizabilityCache()
    {
        _assemblyNames = [];
        _classNameToAssemblyIndex = [with(capacity: InitialCapacity)];
        _classAttributeTable = [with(capacity: InitialCapacity)];
        _propertyAttributeTable = [with(capacity: InitialCapacity)];
        _comments = new ElementComments[CommentCacheSize];
        _commentsIndex = 0;
        _commentsDocument = TryLoadCommentsDocument(out var document) ? document : null;
    }

    /// <summary>Releases the caches that the generation of BAML does not need.</summary>
    internal void ReleaseLocalizabilityCache()
    {
        _propertyAttributeTable = null;
        _comments = null;
        _commentsIndex = 0;
        _commentsDocument = null;
    }

    /// <summary>Gets the localizability that the comments declare for a property of an element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="localName">The name of the property.</param>
    /// <returns>The localizability, or null when the comments declare none.</returns>
    internal LocalizabilityGroup GetLocalizabilityComment(BamlStartElementNode node, string localName)
    {
        foreach (var attribute in LookupCommentForElement(node).LocalizationAttributes)
        {
            if (attribute.PropertyName == localName)
            {
                return (LocalizabilityGroup)attribute.Value;
            }
        }

        return null;
    }

    /// <summary>Gets the comment that the comments declare for a property of an element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="localName">The name of the property.</param>
    /// <returns>The comment, or null when the comments declare none.</returns>
    internal string GetStringComment(BamlStartElementNode node, string localName)
    {
        foreach (var comment in LookupCommentForElement(node).LocalizationComments)
        {
            if (comment.PropertyName == localName)
            {
                return (string)comment.Value;
            }
        }

        return null;
    }

    /// <summary>Raises the error event of the localizer.</summary>
    /// <param name="e">The event data.</param>
    internal void RaiseErrorNotifyEvent(BamlLocalizerErrorNotifyEventArgs e) => _localizer.RaiseErrorNotifyEvent(e);

    /// <summary>Determines whether two names are the same.</summary>
    /// <param name="left">The first name.</param>
    /// <param name="right">The second name.</param>
    /// <returns>Whether the names are equal.</returns>
    private static bool SameText(string left, string right) => string.Equals(left, right, StringComparison.Ordinal);

    /// <summary>Finds the element of a comment document that holds the directives of an element.</summary>
    /// <param name="doc">The document, or null.</param>
    /// <param name="uid">The Uid of the element.</param>
    /// <param name="found">The directives element.</param>
    /// <returns>Whether the document holds directives for the element.</returns>
    private static bool TryFindElementByID(XmlDocument doc, string uid, out XmlElement found)
    {
        found = null;
        if (doc?.DocumentElement is null)
        {
            return false;
        }

        foreach (XmlNode node in doc.DocumentElement.ChildNodes)
        {
            if (node is XmlElement element && element.Name == LocComments.LocCommentsElement
                && element.GetAttribute(LocComments.LocCommentIDAttribute) == uid)
            {
                found = element;
                return true;
            }
        }

        return false;
    }

    /// <summary>Loads the comment document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>Whether there is a comment document and it is valid XML.</returns>
    private bool TryLoadCommentsDocument(out XmlDocument document)
    {
        document = null;
        if (_commentingText is null)
        {
            return false;
        }

        XmlDocument doc = new();
        try
        {
            doc.Load(_commentingText);
        }
        catch (XmlException)
        {
            RaiseErrorNotifyEvent(new(new(string.Empty, string.Empty, string.Empty), BamlLocalizerError.InvalidCommentingXml));
            return false;
        }

        document = doc;
        return true;
    }

    /// <summary>Gets the comments of an element, from the cache, the comment document and the BAML.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The comments.</returns>
    private ElementComments LookupCommentForElement(BamlStartElementNode node)
    {
        if (node.Uid is null)
        {
            return new();
        }

        foreach (var cached in _comments)
        {
            if (cached?.ElementId == node.Uid)
            {
                return cached;
            }
        }

        ElementComments comment = new() { ElementId = node.Uid };
        if (TryFindElementByID(_commentsDocument, node.Uid, out var element))
        {
            SetLocalizationAttributes(node, comment, element.GetAttribute(LocComments.LocLocalizabilityAttribute));
            SetLocalizationComments(node, comment, element.GetAttribute(LocComments.LocCommentsAttribute));
        }

        ReadCommentsFromBaml(node, comment);
        _comments[_commentsIndex] = comment;
        _commentsIndex = (_commentsIndex + 1) % _comments.Length;
        return comment;
    }

    /// <summary>Takes the comments that the comment document does not declare from the Localization properties in the BAML.</summary>
    /// <param name="node">The element.</param>
    /// <param name="comment">The comments.</param>
    private void ReadCommentsFromBaml(BamlStartElementNode node, ElementComments comment)
    {
        if (node.Children is null)
        {
            return;
        }

        for (var i = 0; i < node.Children.Count && (comment.LocalizationComments.Length == 0 || comment.LocalizationAttributes.Length == 0); i++)
        {
            if (node.Children[i] is not BamlPropertyNode propertyNode)
            {
                continue;
            }

            if (LocComments.IsLocCommentsProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName) && comment.LocalizationComments.Length == 0)
            {
                SetLocalizationComments(node, comment, propertyNode.Value);
            }
            else if (LocComments.IsLocLocalizabilityProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName)
                && comment.LocalizationAttributes.Length == 0)
            {
                SetLocalizationAttributes(node, comment, propertyNode.Value);
            }
        }
    }

    /// <summary>Parses the localizability attributes of an element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="comments">The comments that receive the attributes.</param>
    /// <param name="attributes">The attributes to parse.</param>
    private void SetLocalizationAttributes(BamlStartElementNode node, ElementComments comments, string attributes)
    {
        if (string.IsNullOrEmpty(attributes))
        {
            return;
        }

        try
        {
            comments.LocalizationAttributes = LocComments.ParsePropertyLocalizabilityAttributes(attributes);
        }
        catch (FormatException)
        {
            RaiseErrorNotifyEvent(new(BamlTreeMap.GetKey(node), BamlLocalizerError.InvalidLocalizationAttributes));
        }
    }

    /// <summary>Parses the localization comments of an element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="comments">The comments that receive the comments.</param>
    /// <param name="stringComment">The comments to parse.</param>
    private void SetLocalizationComments(BamlStartElementNode node, ElementComments comments, string stringComment)
    {
        if (string.IsNullOrEmpty(stringComment))
        {
            return;
        }

        try
        {
            comments.LocalizationComments = LocComments.ParsePropertyComments(stringComment);
        }
        catch (FormatException)
        {
            RaiseErrorNotifyEvent(new(BamlTreeMap.GetKey(node), BamlLocalizerError.InvalidLocalizationComments));
        }
    }

    /// <summary>The comments of one element.</summary>
    private sealed class ElementComments
    {
        /// <summary>Gets or sets the Uid of the element.</summary>
        internal string ElementId { get; set; }

        /// <summary>Gets or sets the localizability attributes of the properties.</summary>
        internal PropertyComment[] LocalizationAttributes { get; set; } = [];

        /// <summary>Gets or sets the comments of the properties.</summary>
        internal PropertyComment[] LocalizationComments { get; set; } = [];
    }
}

#nullable restore annotations
