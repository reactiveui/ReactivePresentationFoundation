// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.ComponentModel;
using System.Xml.Serialization;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Writes the content of an element and decides whether its whitespace needs xml:space.</summary>
public sealed partial class MarkupWriter
{
    /// <summary>The local name of the XData element.</summary>
    private const string XDataTag = "XData";

    /// <summary>Gets the types whose instances are written as their content, from the ContentWrapper attributes of a type.</summary>
    /// <param name="type">The type of the content property.</param>
    /// <returns>The wrapper types, which are empty when the type has none.</returns>
    private static List<Type> GetWrapperTypes(Type type)
    {
        var wrapperTypes = new List<Type>();
        var attributes = RPF.XamlWriterAttributeRegistry.GetAttributesForType(type);
        if (attributes[typeof(ContentWrapperAttribute)] is null)
        {
            return wrapperTypes;
        }

        foreach (Attribute attribute in attributes)
        {
            if (attribute is ContentWrapperAttribute contentAttribute)
            {
                wrapperTypes.Add(contentAttribute.ContentWrapper);
            }
        }

        return wrapperTypes;
    }

    /// <summary>Gets the content property of a wrapper item when the wrapper can be left out.</summary>
    /// <param name="wrapperTypes">The wrapper types.</param>
    /// <param name="item">The item.</param>
    /// <returns>The content property, or null when the wrapper has to be written.</returns>
    private static MarkupProperty GetWrappedProperty(List<Type> wrapperTypes, MarkupObject item)
    {
        if (!wrapperTypes.Contains(item.ObjectType))
        {
            return null;
        }

        var cpa = item.Attributes[typeof(ContentPropertyAttribute)] as ContentPropertyAttribute;
        MarkupProperty contentProperty = null;
        foreach (var property in item.Properties)
        {
            if (!property.IsContent && (cpa is null || property.PropertyDescriptor is null || property.PropertyDescriptor.Name != cpa.Name))
            {
                // Any other property than the content property means the wrapper has to be written.
                return null;
            }

            contentProperty = property;
        }

        return contentProperty;
    }

    /// <summary>Gets a value indicating whether an item asks to trim the whitespace around it.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item has a TrimSurroundingWhitespace attribute.</returns>
    private static bool ShouldTrimSurroundingWhitespace(MarkupObject item) =>
        item.Attributes[typeof(TrimSurroundingWhitespaceAttribute)] is not null;

    /// <summary>Gets a value indicating whether the whitespace normalization of XAML leaves a string unchanged.</summary>
    /// <param name="value">The string.</param>
    /// <param name="keepLeadingSpace">Whether a leading space is kept.</param>
    /// <param name="keepTrailingSpace">Whether a trailing space is kept.</param>
    /// <returns>True when the string is unchanged by normalization.</returns>
    private static bool IsNormalizationNeutralString(string value, bool keepLeadingSpace, bool keepTrailingSpace)
    {
        var lastCharSpace = !keepLeadingSpace;
        foreach (var currentChar in value)
        {
            // Tabs, carriage returns, line feeds and form feeds are turned into spaces. Any line feed counts as
            // non-neutral, so the Chinese, Japanese and Thai line feed rules need no special handling.
            if (currentChar is '\t' or '\r' or '\n' or '\f')
            {
                return false;
            }

            // Two or more spaces in a row, or a leading space, are normalized.
            if (currentChar == ' ' && lastCharSpace)
            {
                return false;
            }

            lastCharSpace = currentChar == ' ';
        }

        return !lastCharSpace || keepTrailingSpace;
    }

    /// <summary>Writes the content property of an element.</summary>
    /// <param name="state">The state of the element.</param>
    private void WriteContentProperty(MarkupItemState state)
    {
        var contentProperty = state.ContentProperty;
        if (contentProperty is null)
        {
            return;
        }

        if (!contentProperty.IsComposite)
        {
            _writer.WriteString(contentProperty.Value as string ?? contentProperty.StringValue);
        }
        else if (contentProperty.Value is IXmlSerializable serializable)
        {
            WriteXmlIsland(serializable, state.Scope);
        }
        else
        {
            WriteCompositeContent(contentProperty, state.Scope);
        }

        state.WrittenAttributes[contentProperty.Name] = contentProperty.Name;
    }

    /// <summary>Writes the XML of an object as an x:XData element.</summary>
    /// <param name="xmlSerializable">The object that writes its XML.</param>
    /// <param name="scope">The scope of the element.</param>
    private void WriteXmlIsland(IXmlSerializable xmlSerializable, MarkupScope scope)
    {
        _ = scope.MakeAddressable(MarkupNamespaceCache.XamlNamespace);
        _writer.WriteStartElement(scope.GetPrefixOf(MarkupNamespaceCache.XamlNamespace), XDataTag, MarkupNamespaceCache.XamlNamespace);
        xmlSerializable.WriteXml(_writer);
        _writer.WriteEndElement();
    }

    /// <summary>Writes the items of a composite content property.</summary>
    /// <param name="contentProperty">The content property.</param>
    /// <param name="scope">The scope of the element.</param>
    private void WriteCompositeContent(MarkupProperty contentProperty, MarkupScope scope)
    {
        var wrapperTypes = GetWrapperTypes(contentProperty.PropertyType);
        var lastWasString = false;
        foreach (var subItem in contentProperty.Items)
        {
            lastWasString = wrapperTypes.Count == 0
                ? WriteContentItem(contentProperty, subItem, scope, lastWasString)
                : WriteWrappedContentItem(wrapperTypes, subItem, scope, lastWasString);
        }
    }

    /// <summary>Writes one item of a content property that has no wrapper types.</summary>
    /// <param name="contentProperty">The content property.</param>
    /// <param name="subItem">The item.</param>
    /// <param name="scope">The scope of the element.</param>
    /// <param name="lastWasString">Whether the previous item was written as text.</param>
    /// <returns>True when the item was written as text.</returns>
    private bool WriteContentItem(MarkupProperty contentProperty, MarkupObject subItem, MarkupScope scope, bool lastWasString)
    {
        if (!lastWasString && subItem.ObjectType == typeof(string) && !IsCollectionType(contentProperty.PropertyType) && !HasNonValueProperties(subItem))
        {
            _writer.WriteString(TextValue(subItem));
            return true;
        }

        WriteItem(subItem, new(scope));
        return false;
    }

    /// <summary>Writes one item of a content property that has wrapper types, leaving the wrapper out when it can be.</summary>
    /// <param name="wrapperTypes">The wrapper types.</param>
    /// <param name="subItem">The item.</param>
    /// <param name="scope">The scope of the element.</param>
    /// <param name="lastWasString">Whether the previous item was written as text.</param>
    /// <returns>True when the item was written as text.</returns>
    private bool WriteWrappedContentItem(List<Type> wrapperTypes, MarkupObject subItem, MarkupScope scope, bool lastWasString)
    {
        var wrappedProperty = GetWrappedProperty(wrapperTypes, subItem);
        if (wrappedProperty is null)
        {
            WriteItem(subItem, new(scope));
            return false;
        }

        if (wrappedProperty.IsComposite)
        {
            return WriteWrappedItems(wrappedProperty, subItem, scope, lastWasString);
        }

        if (lastWasString)
        {
            WriteItem(subItem, new(scope));
            return false;
        }

        _writer.WriteString(wrappedProperty.StringValue);
        return true;
    }

    /// <summary>Writes the items of the composite content property of a wrapper that was left out.</summary>
    /// <param name="wrappedProperty">The content property of the wrapper.</param>
    /// <param name="subItem">The wrapper.</param>
    /// <param name="scope">The scope of the element.</param>
    /// <param name="lastWasString">Whether the previous item was written as text.</param>
    /// <returns>True when the last item was written as text.</returns>
    private bool WriteWrappedItems(MarkupProperty wrappedProperty, MarkupObject subItem, MarkupScope scope, bool lastWasString)
    {
        foreach (var wrappedItem in wrappedProperty.Items)
        {
            if (!lastWasString && subItem.ObjectType == typeof(string) && !HasNonValueProperties(subItem))
            {
                _writer.WriteString(TextValue(wrappedItem));
                lastWasString = true;
            }
            else
            {
                WriteItem(wrappedItem, new(scope));
                lastWasString = false;
            }
        }

        return lastWasString;
    }

    /// <summary>Gets a value indicating whether all strings of a content property survive whitespace normalization.</summary>
    /// <param name="contentProperty">The content property.</param>
    /// <param name="keepLeadingSpace">Whether a leading space is kept.</param>
    /// <param name="keepTrailingSpace">Whether a trailing space is kept.</param>
    /// <returns>True when no xml:space="preserve" is needed.</returns>
    private bool HasOnlyNormalizationNeutralStrings(MarkupProperty contentProperty, bool keepLeadingSpace, bool keepTrailingSpace)
    {
        if (!contentProperty.IsComposite)
        {
            return IsNormalizationNeutralString(contentProperty.StringValue, keepLeadingSpace, keepTrailingSpace);
        }

        // A leading space is only kept just after an inline and a trailing space only just before one.
        // The strings are examined when the item after them is known, and the first string that is
        // not normalization neutral ends the search.
        var currentTrim = !keepLeadingSpace;
        var previousTrim = !keepLeadingSpace;
        string text = null;
        MarkupProperty nested = null;
        var wrapperTypes = GetWrapperTypes(contentProperty.PropertyType);
        foreach (var subItem in contentProperty.Items)
        {
            previousTrim = currentTrim;
            currentTrim = ShouldTrimSurroundingWhitespace(subItem);
            if (!IsPendingNeutral(text, nested, !previousTrim, !currentTrim))
            {
                return false;
            }

            text = subItem.ObjectType == typeof(string) ? TextValue(subItem) : null;
            nested = text is null && wrapperTypes.Count > 0 ? GetWrappedProperty(wrapperTypes, subItem) : null;
        }

        return IsPendingNeutral(text, nested, !previousTrim, keepTrailingSpace);
    }

    /// <summary>Checks the string or the wrapped content that precedes the current item.</summary>
    /// <param name="text">The pending string, or null.</param>
    /// <param name="nested">The pending wrapped content property, or null.</param>
    /// <param name="keepLeadingSpace">Whether a leading space is kept.</param>
    /// <param name="keepTrailingSpace">Whether a trailing space is kept.</param>
    /// <returns>True when the pending content is normalization neutral, or there is none.</returns>
    private bool IsPendingNeutral(string text, MarkupProperty nested, bool keepLeadingSpace, bool keepTrailingSpace) =>
        text is not null
            ? IsNormalizationNeutralString(text, keepLeadingSpace, keepTrailingSpace)
            : nested is null || HasOnlyNormalizationNeutralStrings(nested, keepLeadingSpace, keepTrailingSpace);
}
