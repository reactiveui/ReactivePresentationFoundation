// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Xml;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Writes the start tag, the attributes and the property elements of an item.</summary>
public sealed partial class MarkupWriter
{
    /// <summary>The name of the key directive.</summary>
    private const string KeyName = "Key";

    /// <summary>The name of the xml:space attribute.</summary>
    private const string SpaceName = "space";

    /// <summary>The name of the xml:lang attribute.</summary>
    private const string LangName = "lang";

    /// <summary>The prefix of the XML namespace.</summary>
    private const string XmlPrefix = "xml";

    /// <summary>The prefix of namespace declarations.</summary>
    private const string XmlnsPrefix = "xmlns";

    /// <summary>The name of the template content property.</summary>
    private const string TemplateName = "Template";

    /// <summary>The name of the visual tree property.</summary>
    private const string VisualTreeName = "VisualTree";

    /// <summary>Records a property that is written as a property element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private static void AddComposite(MarkupProperty property, MarkupItemState state)
    {
        if (property.DependencyProperty is not null)
        {
            // Attached composite properties need no xmlns declarations of their own.
            _ = state.Scope.MakeAddressable(property.DependencyProperty.OwnerType);
        }

        if (property.IsKey)
        {
            _ = state.Scope.MakeAddressable(MarkupNamespaceCache.XamlNamespace);
        }

        state.AddComposite(property);
    }

    /// <summary>Gets a value indicating whether a property is the content property by name or by its type.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    /// <returns>True when the property is written as content.</returns>
    private static bool IsContentByAttribute(MarkupProperty property, MarkupItemState state)
    {
        var descriptor = property.PropertyDescriptor;

        // FrameworkTemplate.VisualTree is treated as content.
        if ((descriptor is not null && typeof(FrameworkTemplate).IsAssignableFrom(descriptor.ComponentType) && property.Name == TemplateName) ||
            property.Name == VisualTreeName)
        {
            return true;
        }

        var cpa = state.ContentPropertyAttribute;
        if (cpa is null || state.ContentProperty is not null || descriptor is null || descriptor.Name != cpa.Name)
        {
            return false;
        }

        return property.IsComposite ? IsCompositeContent(descriptor) : IsTextContent(property);
    }

    /// <summary>Gets a value indicating whether a composite property may be written as content.</summary>
    /// <param name="descriptor">The descriptor of the property.</param>
    /// <returns>False for read-write list properties, because some IAddChild implementations only accept the elements.</returns>
    private static bool IsCompositeContent(PropertyDescriptor descriptor) =>
        descriptor.IsReadOnly || !typeof(IList).IsAssignableFrom(descriptor.PropertyType);

    /// <summary>Gets a value indicating whether a text valued property may be written as content.</summary>
    /// <param name="property">The property.</param>
    /// <returns>True for non-null string or object properties that are not markup extensions.</returns>
    private static bool IsTextContent(MarkupProperty property) =>
        // Other non-composite values are not content, because they would lose the type converter context of the property.
        property.Value is not null && property.Value is not MarkupExtension && property.PropertyType.IsAssignableFrom(typeof(string));

    /// <summary>Defers a property whose DependsOn properties have not been written yet.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    /// <returns>True when the property was deferred.</returns>
    private static bool IsDeferredProperty(MarkupProperty property, MarkupItemState state)
    {
        if (property.PropertyDescriptor is null)
        {
            return false;
        }

        var defer = false;
        foreach (Attribute attribute in property.Attributes)
        {
            if (attribute is not DependsOnAttribute dependsOn || state.WrittenAttributes.ContainsKey(dependsOn.Name))
            {
                continue;
            }

            // Circular DependsOn attributes give a non-deterministic order, which is not reported.
            state.DeferredProperties ??= new PartiallyOrderedList<string, MarkupProperty>();
            state.DeferredProperties.SetOrder(dependsOn.Name, property.Name);
            defer = true;
        }

        if (defer)
        {
            state.DeferredProperties.Add(property.Name, property);
        }

        return defer;
    }

    /// <summary>Gets a value indicating whether a collection property needs an explicit collection tag.</summary>
    /// <param name="property">The property.</param>
    /// <param name="firstItem">The first item of the property.</param>
    /// <returns>True when the collection element must be written.</returns>
    private static bool NeedToWriteExplicitTag(MarkupProperty property, MarkupObject firstItem)
    {
        // An explicit tag is needed when the property is a collection with a null DefaultValue and
        // the first item is not already an explicit collection.
        if (!property.IsCollectionProperty || !HasNullDefaultValue(property.Attributes))
        {
            return false;
        }

        return firstItem.Instance is MarkupExtension extension
            ? extension is not NullExtension && !IsMatchingArray(property, extension)
            : !property.PropertyType.IsAssignableFrom(firstItem.ObjectType);
    }

    /// <summary>Checks for a null default using the attribute collection's type lookup.</summary>
    /// <param name="attributes">The property's current attributes.</param>
    /// <returns>Whether the selected default-value attribute equals the null default.</returns>
    private static bool HasNullDefaultValue(AttributeCollection attributes) =>
        attributes[typeof(DefaultValueAttribute)]?.Equals(NullDefaultValueAttribute) == true;

    /// <summary>Gets a value indicating whether an array extension produces the array type of a property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="extension">The markup extension.</param>
    /// <returns>True when the extension is an array that fits the property.</returns>
    private static bool IsMatchingArray(MarkupProperty property, MarkupExtension extension) =>
        property.PropertyType.IsArray && extension is ArrayExtension arrayExtension && property.PropertyType.IsAssignableFrom(RPF.XamlArrayRegistry.GetArrayType(arrayExtension.Type));

    /// <summary>Gets a value indicating whether a property is written as the content of its element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element, which receives the content property.</param>
    /// <returns>True when the property is the content property.</returns>
    private static bool IsContentProperty(MarkupProperty property, MarkupItemState state)
    {
        var isContentProperty = property.IsContent || IsContentByAttribute(property, state);
        if (isContentProperty)
        {
            state.ContentProperty = property;
        }

        return isContentProperty;
    }

    /// <summary>Writes an item and everything below it.</summary>
    /// <param name="item">The item.</param>
    /// <param name="scope">The scope of the item.</param>
    private void WriteItem(MarkupObject item, MarkupScope scope)
    {
        VerifyTypeIsSerializable(item.ObjectType);
        item.AssignRootContext(new MarkupWriterContext(scope));
        var uri = scope.MakeAddressable(item.ObjectType);
        var prefix = scope.GetPrefixOf(uri);
        _writer.WriteStartElement(prefix, GetElementName(item.ObjectType), uri);
        var state = new MarkupItemState(item, scope, prefix, uri);
        var previousFormatting = _xmlTextWriter?.Formatting ?? Formatting.None;
        foreach (var property in item.GetProperties(false))
        {
            WriteAttribute(property, state);
        }

        WriteNamespaceDeclarations(scope);
        WriteSpacePreserve(state);
        WriteCompositeProperties(state);
        WriteContentProperty(state);
        WriteDeferredProperties(state);
        _writer.WriteEndElement();
        RestoreFormatting(scope, previousFormatting);
    }

    /// <summary>Restores the formatting of an XmlTextWriter when an xml:space="preserve" scope ends.</summary>
    /// <param name="scope">The scope of the element that ended.</param>
    /// <param name="previousFormatting">The formatting before the element started.</param>
    private void RestoreFormatting(MarkupScope scope, Formatting previousFormatting)
    {
        if (!scope.IsTopOfSpacePreservationScope || _xmlTextWriter is null || _xmlTextWriter.Formatting == previousFormatting)
        {
            return;
        }

        _xmlTextWriter.Formatting = previousFormatting;
    }

    /// <summary>Writes one property as an attribute, or records it for later when it needs an element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteAttribute(MarkupProperty property, MarkupItemState state)
    {
        if (property.IsConstructorArgument)
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, UnserializableKeyValueMessage, property.PropertyType.FullName));
        }

        if (IsContentProperty(property, state) || IsDeferredProperty(property, state))
        {
            return;
        }

        if (property.IsComposite)
        {
            AddComposite(property, state);
        }
        else if (property.IsAttached || property.PropertyDescriptor is null)
        {
            WriteNonClrAttribute(property, state);
        }
        else
        {
            WriteClrAttribute(property, state);
        }
    }

    /// <summary>Writes an attached property, a key, or a value that is converted from text.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteNonClrAttribute(MarkupProperty property, MarkupItemState state)
    {
        if (property.IsValueAsString)
        {
            // The property carries the text that a type converter turns into the object.
            state.ContentProperty = property;
            return;
        }

        if (property.IsKey)
        {
            var xamlUri = state.Scope.MakeAddressable(MarkupNamespaceCache.XamlNamespace);
            _writer.WriteAttributeString(state.Scope.GetPrefixOf(xamlUri), KeyName, xamlUri, property.StringValue);
            return;
        }

        WriteAttachedAttribute(property, state);
    }

    /// <summary>Writes an attached property as an attribute.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteAttachedAttribute(MarkupProperty property, MarkupItemState state)
    {
        var scope = state.Scope;
        var dependencyProperty = property.DependencyProperty;
        var typeUri = scope.MakeAddressable(dependencyProperty.OwnerType);
        scope.MakeAddressable(property.TypeReferences);
        if (property.Attributes[typeof(DesignerSerializationOptionsAttribute)] is DesignerSerializationOptionsAttribute
            {
                DesignerSerializationOptions: DesignerSerializationOptions.SerializeAsAttribute,
            })
        {
            WriteUid(property, scope);
            return;
        }

        property.VerifyOnlySerializableTypes();
        var propertyPrefix = scope.GetPrefixOf(typeUri);
        var localName = $"{dependencyProperty.OwnerType.Name}.{dependencyProperty.Name}";
        if (string.IsNullOrEmpty(propertyPrefix))
        {
            _writer.WriteAttributeString(localName, property.StringValue);
        }
        else
        {
            _writer.WriteAttributeString(propertyPrefix, localName, typeUri, property.StringValue);
        }
    }

    /// <summary>Writes UIElement.Uid as x:Uid, which is the only attached property that is forced to be an attribute.</summary>
    /// <param name="property">The property.</param>
    /// <param name="scope">The scope of the element.</param>
    private void WriteUid(MarkupProperty property, MarkupScope scope)
    {
        if (property.DependencyProperty != UIElement.UidProperty)
        {
            return;
        }

        var xamlUri = scope.MakeAddressable(typeof(TypeExtension));
        _writer.WriteAttributeString(scope.GetPrefixOf(xamlUri), property.DependencyProperty.Name, xamlUri, property.StringValue);
    }

    /// <summary>Writes a CLR property as an attribute.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteClrAttribute(MarkupProperty property, MarkupItemState state)
    {
        property.VerifyOnlySerializableTypes();
        var name = property.PropertyDescriptor.Name;
        if (state.XmlLangPropertyAttribute is { } xlpa && xlpa.Name == name)
        {
            _writer.WriteAttributeString(XmlPrefix, LangName, MarkupNamespaceCache.XmlNamespace, property.StringValue);
        }
        else if (state.UidPropertyAttribute is { } upa && upa.Name == name)
        {
            var xamlUri = state.Scope.MakeAddressable(MarkupNamespaceCache.XamlNamespace);
            _writer.WriteAttributeString(state.Scope.GetPrefixOf(xamlUri), name, xamlUri, property.StringValue);
        }
        else
        {
            _writer.WriteAttributeString(name, property.StringValue);
        }

        state.WrittenAttributes[property.Name] = property.Name;
    }

    /// <summary>Writes the xmlns declarations that were made in a scope.</summary>
    /// <param name="scope">The scope.</param>
    private void WriteNamespaceDeclarations(MarkupScope scope)
    {
        foreach (var mapping in scope.EnumerateLocalMappings())
        {
            _writer.WriteAttributeString(XmlnsPrefix, mapping.Key, MarkupNamespaceCache.XmlnsNamespace, mapping.Value);
        }
    }

    /// <summary>Writes xml:space="preserve" when the text content would change by whitespace normalization.</summary>
    /// <param name="state">The state of the element.</param>
    private void WriteSpacePreserve(MarkupItemState state)
    {
        var scope = state.Scope;
        if (scope.XmlnsSpacePreserve || state.ContentProperty is null || HasOnlyNormalizationNeutralStrings(state.ContentProperty, false, false))
        {
            return;
        }

        _writer.WriteAttributeString(XmlPrefix, SpaceName, MarkupNamespaceCache.XmlNamespace, "preserve");
        scope.XmlnsSpacePreserve = true;

        // A write of an empty string marks the element as having mixed content, which stops the
        // writer from indenting inside an element with xml:space="preserve".
        _writer.WriteString(string.Empty);

        // An XmlTextWriter would otherwise keep adding whitespace in the preserved element.
        if (_xmlTextWriter is null || !scope.IsTopOfSpacePreservationScope)
        {
            return;
        }

        _xmlTextWriter.Formatting = Formatting.None;
    }

    /// <summary>Writes the properties that need property elements.</summary>
    /// <param name="state">The state of the element.</param>
    private void WriteCompositeProperties(MarkupItemState state)
    {
        if (state.Composites is null)
        {
            return;
        }

        foreach (var property in state.Composites)
        {
            WriteCompositeProperty(property, state);
        }
    }

    /// <summary>Writes one property as a property element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteCompositeProperty(MarkupProperty property, MarkupItemState state)
    {
        var propertyTagWritten = false;
        var explicitTagWritten = false;
        foreach (var subItem in property.Items)
        {
            if (!propertyTagWritten)
            {
                propertyTagWritten = true;
                WritePropertyElementStart(property, state);
                explicitTagWritten = NeedToWriteExplicitTag(property, subItem);
                if (explicitTagWritten)
                {
                    WriteExplicitTagStart(property, state.Scope);
                }
            }

            WriteItem(subItem, new(state.Scope));
        }

        if (!propertyTagWritten)
        {
            return;
        }

        if (explicitTagWritten)
        {
            _writer.WriteEndElement();
        }

        _writer.WriteEndElement();
    }

    /// <summary>Writes the start tag of a property element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WritePropertyElementStart(MarkupProperty property, MarkupItemState state)
    {
        if (!property.IsAttached && property.PropertyDescriptor is not null)
        {
            _writer.WriteStartElement(state.Prefix, $"{state.Item.ObjectType.Name}.{property.PropertyDescriptor.Name}", state.Uri);
            state.WrittenAttributes[property.Name] = property.Name;
            return;
        }

        if (property.IsKey)
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, UnserializableKeyValueMessage, property.Value.GetType().FullName));
        }

        var dependencyProperty = property.DependencyProperty;
        var ownerUri = state.Scope.MakeAddressable(dependencyProperty.OwnerType);
        _writer.WriteStartElement(state.Scope.GetPrefixOf(ownerUri), $"{dependencyProperty.OwnerType.Name}.{dependencyProperty.Name}", ownerUri);
    }

    /// <summary>Writes the properties that were deferred until the properties they depend on were written.</summary>
    /// <param name="state">The state of the element.</param>
    private void WriteDeferredProperties(MarkupItemState state)
    {
        if (state.DeferredProperties is null)
        {
            return;
        }

        foreach (var property in state.DeferredProperties)
        {
            if (state.WrittenAttributes.ContainsKey(property.Name))
            {
                continue;
            }

            state.WrittenAttributes[property.Name] = property.Name;
            _writer.WriteStartElement(state.Prefix, $"{state.Item.ObjectType.Name}.{property.PropertyDescriptor.Name}", state.Uri);
            WriteDeferredValue(property, state);
            _writer.WriteEndElement();
        }
    }

    /// <summary>Writes the value of a deferred property inside its property element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="state">The state of the element.</param>
    private void WriteDeferredValue(MarkupProperty property, MarkupItemState state)
    {
        if (!property.IsComposite && !property.StringValue.StartsWith('{'))
        {
            _writer.WriteString(property.StringValue);
            return;
        }

        foreach (var subItem in property.Items)
        {
            WriteItem(subItem, new(state.Scope));
        }
    }

    /// <summary>Writes the start tag of the explicit collection element of a property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="scope">The scope of the element.</param>
    private void WriteExplicitTagStart(MarkupProperty property, MarkupScope scope)
    {
        var tagType = property.Value.GetType();
        var uri = scope.MakeAddressable(tagType);
        _writer.WriteStartElement(scope.GetPrefixOf(uri), GetElementName(tagType), uri);
    }
}
