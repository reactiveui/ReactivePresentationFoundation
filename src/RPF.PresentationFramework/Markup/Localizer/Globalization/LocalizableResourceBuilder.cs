// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/LocalizableResourceBuilder.cs.
using System.Globalization;
using System.Text;
using System.Windows.Markup.Localizer;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>Builds the localizable resource of a node of the BAML tree, which includes the inheritance of its localizability.</summary>
internal sealed class LocalizableResourceBuilder
{
    /// <summary>The localizability of a node that is ignored.</summary>
    private static readonly LocalizabilityAttribute s_localizabilityIgnore = new(LocalizationCategory.Ignore);

    /// <summary>The resolver.</summary>
    private readonly InternalBamlLocalizabilityResolver _resolver;

    /// <summary>Initializes a new instance of the <see cref="LocalizableResourceBuilder"/> class.</summary>
    /// <param name="resolver">The resolver.</param>
    internal LocalizableResourceBuilder(InternalBamlLocalizabilityResolver resolver) => _resolver = resolver;

    /// <summary>Builds the resource of a node.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="node">The node.</param>
    /// <returns>The resource, or null when the node is not localizable.</returns>
    internal BamlLocalizableResource BuildFromNode(BamlLocalizableResourceKey key, BamlTreeNode node)
    {
        if (node.Formatted)
        {
            return null;
        }

        if (!TryGetLocalizability(node, out var localizability, out var commentNode, out var commentTargetName))
        {
            return null;
        }

        localizability = CombineAndPropagateInheritanceValues(node as ILocalizabilityInheritable, localizability);
        var content = string.Empty;
        return localizability.Category is LocalizationCategory.NeverLocalize or LocalizationCategory.Ignore || !TryGetContent(key, node, out content)
            ? null
            : new()
            {
                Readable = localizability.Readability == Readability.Readable,
                Modifiable = localizability.Modifiability == Modifiability.Modifiable,
                Category = localizability.Category,
                Content = content,
                Comments = _resolver.GetStringComment(commentNode, commentTargetName),
            };
    }

    /// <summary>Gets the content of a node as localizable text.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="currentNode">The node.</param>
    /// <param name="content">The content.</param>
    /// <returns>Whether the content is localizable.</returns>
    internal bool TryGetContent(BamlLocalizableResourceKey key, BamlTreeNode currentNode, out string content)
    {
        content = string.Empty;
        var type = currentNode.NodeType;
        if (type == BamlNodeType.Property)
        {
            return TryGetPropertyContent((BamlPropertyNode)currentNode, out content);
        }

        if (type == BamlNodeType.StartElement)
        {
            return TryGetElementContent(key, (BamlStartElementNode)currentNode, out content);
        }

        if (type != BamlNodeType.LiteralContent)
        {
            return true;
        }

        content = BamlResourceContentUtil.EscapeString(((BamlLiteralContentNode)currentNode).Content);
        return true;
    }

    /// <summary>Determines whether a value is a markup extension rather than a literal.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether the value is a markup extension.</returns>
    private static bool IsMarkupExtension(string value) => value.Length > 0 && value[0] == '{' && !(value.Length > 1 && value[1] == '}');

    /// <summary>Creates the localizability that a node inherits, from the localizability of its source and of its ancestors.</summary>
    /// <param name="source">The localizability that was set on the node.</param>
    /// <param name="inheritable">The localizability of the ancestors.</param>
    /// <returns>The localizability.</returns>
    private static LocalizabilityAttribute CreateInheritedLocalizability(LocalizabilityAttribute source, LocalizabilityAttribute inheritable) =>
        new(source.Category == LocalizationCategory.Inherit ? inheritable.Category : source.Category)
        {
            Readability = source.Readability == Readability.Inherit ? inheritable.Readability : source.Readability,
            Modifiability = source.Modifiability == Modifiability.Inherit ? inheritable.Modifiability : source.Modifiability,
        };

    /// <summary>Combines two localizabilities by taking the more restrictive part of each.</summary>
    /// <param name="first">The first localizability, or null.</param>
    /// <param name="second">The second localizability, or null.</param>
    /// <returns>The combined localizability.</returns>
    private static LocalizabilityAttribute CombineMinimumLocalizability(LocalizabilityAttribute first, LocalizabilityAttribute second)
    {
        return first is null || second is null
            ? first ?? second
            : new(CombineCategory(first, second))
            {
                Readability = (Readability)Math.Min((int)first.Readability, (int)second.Readability),
                Modifiability = (Modifiability)Math.Min((int)first.Modifiability, (int)second.Modifiability),
            };
    }

    /// <summary>Sets the localizability of a node from its source and from what its ancestor passes on.</summary>
    /// <param name="node">The node.</param>
    /// <param name="localizabilityFromSource">The localizability that is set on the node.</param>
    /// <param name="inheritableAttribute">The localizability that the ancestor passes on.</param>
    /// <returns>The localizability of the node.</returns>
    private static LocalizabilityAttribute InheritFromAncestor(
        ILocalizabilityInheritable node,
        LocalizabilityAttribute localizabilityFromSource,
        LocalizabilityAttribute inheritableAttribute)
    {
        var treeNode = (BamlTreeNode)node;
        if (treeNode.NodeType is BamlNodeType.StartElement or BamlNodeType.LiteralContent)
        {
            node.InheritableAttribute = localizabilityFromSource is { Category: LocalizationCategory.Inherit, Readability: Readability.Inherit, Modifiability: Modifiability.Inherit }
                ? inheritableAttribute
                : CreateInheritedLocalizability(localizabilityFromSource, inheritableAttribute);
            return node.InheritableAttribute;
        }

        var parent = (ILocalizabilityInheritable)treeNode.Parent;
        var inheritedAttribute = CombineMinimumLocalizability(inheritableAttribute, parent.InheritableAttribute);
        node.InheritableAttribute = CreateInheritedLocalizability(localizabilityFromSource, inheritedAttribute);
        if (parent.IsIgnored && localizabilityFromSource.Category == LocalizationCategory.Inherit)
        {
            node.IsIgnored = true;
            return s_localizabilityIgnore;
        }

        return node.InheritableAttribute;
    }

    /// <summary>Combines two categories: a category that excludes the resource wins, then the first category that is set.</summary>
    /// <param name="first">The first localizability.</param>
    /// <param name="second">The second localizability.</param>
    /// <returns>The category.</returns>
    private static LocalizationCategory CombineCategory(LocalizabilityAttribute first, LocalizabilityAttribute second)
    {
        if (first.Category == LocalizationCategory.NeverLocalize || second.Category == LocalizationCategory.NeverLocalize)
        {
            return LocalizationCategory.NeverLocalize;
        }

        if (first.Category == LocalizationCategory.Ignore || second.Category == LocalizationCategory.Ignore)
        {
            return LocalizationCategory.Ignore;
        }

        return first.Category != LocalizationCategory.None ? first.Category : second.Category;
    }

    /// <summary>Gets the localizability that is set on a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="localizability">The localizability.</param>
    /// <param name="commentNode">The element that holds the comments of the node.</param>
    /// <param name="commentTargetName">The name that the comments use for the node.</param>
    /// <returns>Whether the node can be localized at all.</returns>
    private bool TryGetLocalizability(
        BamlTreeNode node,
        out LocalizabilityAttribute localizability,
        out BamlStartElementNode commentNode,
        out string commentTargetName)
    {
        localizability = null;
        commentNode = null;
        commentTargetName = null;
        if (node.NodeType == BamlNodeType.Property)
        {
            return TryGetPropertyLocalizability((BamlStartComplexPropertyNode)node, out localizability, out commentNode, out commentTargetName);
        }

        if (node.NodeType is not (BamlNodeType.StartElement or BamlNodeType.LiteralContent))
        {
            return false;
        }

        commentNode = node as BamlStartElementNode ?? (BamlStartElementNode)node.Parent;
        GetLocalizabilityForElementNode(commentNode, out localizability, out _);
        commentTargetName = BamlConst.ContentSuffix;
        return true;
    }

    /// <summary>Gets the localizability that is set on a property.</summary>
    /// <param name="propertyNode">The property.</param>
    /// <param name="localizability">The localizability.</param>
    /// <param name="commentNode">The element that holds the comments of the property.</param>
    /// <param name="commentTargetName">The name that the comments use for the property.</param>
    /// <returns>Whether the property can be localized at all, which is not the case for the localization comments themselves.</returns>
    private bool TryGetPropertyLocalizability(
        BamlStartComplexPropertyNode propertyNode,
        out LocalizabilityAttribute localizability,
        out BamlStartElementNode commentNode,
        out string commentTargetName)
    {
        localizability = null;
        commentNode = null;
        commentTargetName = null;
        if (LocComments.IsLocCommentsProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName)
            || LocComments.IsLocLocalizabilityProperty(propertyNode.OwnerTypeFullName, propertyNode.PropertyName))
        {
            return false;
        }

        GetLocalizabilityForPropertyNode(propertyNode, out localizability);
        commentTargetName = propertyNode.PropertyName;
        commentNode = (BamlStartElementNode)propertyNode.Parent;
        return true;
    }

    /// <summary>Gets the content of a property.</summary>
    /// <param name="propertyNode">The property.</param>
    /// <param name="content">The content.</param>
    /// <returns>Whether the property is localizable: markup extensions are not, unless the comments declare them readable.</returns>
    private bool TryGetPropertyContent(BamlPropertyNode propertyNode, out string content)
    {
        content = BamlResourceContentUtil.EscapeString(propertyNode.Value);
        if (!IsMarkupExtension(content))
        {
            return true;
        }

        var localizability = _resolver.GetLocalizabilityComment(propertyNode.Parent as BamlStartElementNode, propertyNode.PropertyName);
        return localizability is { Readability: Readability.Readable };
    }

    /// <summary>Gets the content of an element, in which the child elements are placeholders or formatting tags.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="elementNode">The element.</param>
    /// <param name="content">The content.</param>
    /// <returns>Whether the content could be built.</returns>
    private bool TryGetElementContent(BamlLocalizableResourceKey key, BamlStartElementNode elementNode, out string content)
    {
        content = elementNode.Content;
        if (content is not null)
        {
            return true;
        }

        StringBuilder contentBuilder = new();
        foreach (var child in elementNode.Children)
        {
            if (child is BamlStartElementNode childElement)
            {
                if (!TryFormatElementContent(key, childElement, out var childContent))
                {
                    content = string.Empty;
                    return false;
                }

                _ = contentBuilder.Append(childContent);
            }
            else if (child is BamlTextNode textNode)
            {
                _ = contentBuilder.Append(BamlResourceContentUtil.EscapeString(textNode.Content));
            }
        }

        elementNode.Content = contentBuilder.ToString();
        content = elementNode.Content;
        return true;
    }

    /// <summary>Formats a child element as part of the content of its parent.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="node">The child element.</param>
    /// <param name="content">The formatted content.</param>
    /// <returns>Whether the child could be formatted.</returns>
    private bool TryFormatElementContent(BamlLocalizableResourceKey key, BamlStartElementNode node, out string content)
    {
        content = string.Empty;
        GetLocalizabilityForElementNode(node, out var attribute, out var formattingTag);
        attribute = CombineAndPropagateInheritanceValues(node, attribute);
        if (formattingTag is not null
            && attribute.Category != LocalizationCategory.NeverLocalize
            && attribute.Category != LocalizationCategory.Ignore
            && attribute.Modifiability == Modifiability.Modifiable
            && attribute.Readability == Readability.Readable)
        {
            return TryFormatInline(key, node, formattingTag, out content);
        }

        if (node.Uid is null)
        {
            _resolver.RaiseErrorNotifyEvent(new(key, BamlLocalizerError.UidMissingOnChildElement));
            return false;
        }

        content = string.Create(CultureInfo.InvariantCulture, $"{BamlConst.ChildStart}{BamlResourceContentUtil.EscapeString(node.Uid)}{BamlConst.ChildEnd}");
        return true;
    }

    /// <summary>Formats a child element inline in its formatting tag.</summary>
    /// <param name="key">The key of the resource.</param>
    /// <param name="node">The child element.</param>
    /// <param name="formattingTag">The formatting tag.</param>
    /// <param name="content">The formatted content.</param>
    /// <returns>Whether the content of the child could be built.</returns>
    private bool TryFormatInline(BamlLocalizableResourceKey key, BamlStartElementNode node, string formattingTag, out string content)
    {
        content = string.Empty;
        StringBuilder contentBuilder = new();
        var openingTag = node.Uid is not null
            ? $"<{formattingTag} {BamlConst.DefinitionUid}=\"{BamlResourceContentUtil.EscapeString(node.Uid)}\">"
            : $"<{formattingTag}>";
        _ = contentBuilder.Append(openingTag);

        if (!TryGetContent(key, node, out var childContent))
        {
            return false;
        }

        _ = contentBuilder.Append(childContent).Append("</").Append(formattingTag).Append('>');
        node.Formatted = true;
        content = contentBuilder.ToString();
        return true;
    }

    /// <summary>Gets the localizability that is set on an element and its formatting tag.</summary>
    /// <param name="node">The element.</param>
    /// <param name="localizability">The localizability.</param>
    /// <param name="formattingTag">The formatting tag, or null.</param>
    private void GetLocalizabilityForElementNode(BamlStartElementNode node, out LocalizabilityAttribute localizability, out string formattingTag)
    {
        var result = _resolver.GetElementLocalizability(node.AssemblyName, node.TypeFullName);
        var comment = _resolver.GetLocalizabilityComment(node, BamlConst.ContentSuffix);
        localizability = comment is not null ? comment.Override(result.Attribute) : result.Attribute;
        formattingTag = result.FormattingTag;
    }

    /// <summary>Gets the localizability that is set on a property.</summary>
    /// <param name="node">The property.</param>
    /// <param name="localizability">The localizability.</param>
    private void GetLocalizabilityForPropertyNode(BamlStartComplexPropertyNode node, out LocalizabilityAttribute localizability)
    {
        if (string.IsNullOrEmpty(node.OwnerTypeFullName))
        {
            GetLocalizabilityForElementNode((BamlStartElementNode)node.Parent, out localizability, out _);
            return;
        }

        var comment = _resolver.GetLocalizabilityComment((BamlStartElementNode)node.Parent, node.PropertyName);
        localizability = _resolver.GetPropertyLocalizability(node.AssemblyName, node.OwnerTypeFullName, node.PropertyName);
        localizability = comment?.Override(localizability) ?? localizability;
    }

    /// <summary>
    /// Combines the localizability that is set on a node with what it inherits from its ancestors, and remembers the result on the node
    /// so that its descendants inherit it.
    /// </summary>
    /// <param name="node">The node, or null when it takes no part in the inheritance.</param>
    /// <param name="localizabilityFromSource">The localizability that is set on the node.</param>
    /// <returns>The localizability of the node.</returns>
    private LocalizabilityAttribute CombineAndPropagateInheritanceValues(ILocalizabilityInheritable node, LocalizabilityAttribute localizabilityFromSource)
    {
        if (node is null)
        {
            return localizabilityFromSource;
        }

        if (node.InheritableAttribute is not null)
        {
            return !node.IsIgnored ? node.InheritableAttribute : s_localizabilityIgnore;
        }

        if (localizabilityFromSource.Category is not (LocalizationCategory.Ignore or LocalizationCategory.Inherit)
            && localizabilityFromSource.Readability != Readability.Inherit
            && localizabilityFromSource.Modifiability != Modifiability.Inherit)
        {
            node.InheritableAttribute = localizabilityFromSource;
            return node.InheritableAttribute;
        }

        var inheritableAttribute = GetAncestorAttribute(node);
        if (localizabilityFromSource.Category == LocalizationCategory.Ignore)
        {
            node.InheritableAttribute = inheritableAttribute;
            node.IsIgnored = true;
            return s_localizabilityIgnore;
        }

        return InheritFromAncestor(node, localizabilityFromSource, inheritableAttribute);
    }

    /// <summary>Gets the localizability that the ancestor of a node passes on, working it out when the ancestor has not been visited yet.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The localizability.</returns>
    private LocalizabilityAttribute GetAncestorAttribute(ILocalizabilityInheritable node)
    {
        var ancestor = node.LocalizabilityAncestor;
        var inheritableAttribute = ancestor.InheritableAttribute;
        if (inheritableAttribute is not null)
        {
            return inheritableAttribute;
        }

        if (ancestor is BamlStartElementNode elementNode)
        {
            GetLocalizabilityForElementNode(elementNode, out inheritableAttribute, out _);
        }
        else
        {
            GetLocalizabilityForPropertyNode((BamlStartComplexPropertyNode)ancestor, out inheritableAttribute);
        }

        _ = CombineAndPropagateInheritanceValues(ancestor, inheritableAttribute);
        return ancestor.InheritableAttribute;
    }
}

#nullable restore annotations
