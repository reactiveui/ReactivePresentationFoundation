// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Primitives/MarkupWriter.cs.
using System.Collections;
using System.Globalization;
using System.Text;
using System.Xml;

#nullable disable
namespace System.Windows.Markup.Primitives;

/// <summary>Writes the markup objects of an object graph as XAML.</summary>
public sealed partial class MarkupWriter : IDisposable
{
    /// <summary>The number of characters in the string "Extension".</summary>
    private const int ExtensionLength = 9;

    /// <summary>The suffix of markup extension type names that is left out of the markup.</summary>
    private const string ExtensionSuffix = "Extension";

    /// <summary>The message used when a key cannot be written.</summary>
    private static readonly CompositeFormat UnserializableKeyValueMessage =
        CompositeFormat.Parse("Key value of type '{0}' cannot be serialized. Keys can only be a string, a type, or an enumeration value.");

    /// <summary>The message used when a nested public type is written.</summary>
    private static readonly CompositeFormat NestedPublicTypeMessage = CompositeFormat.Parse("Cannot serialize a nested public type '{0}'.");

    /// <summary>The message used when a non-public type is written.</summary>
    private static readonly CompositeFormat NonPublicTypeMessage = CompositeFormat.Parse("Cannot serialize a non-public type '{0}'.");

    /// <summary>The message used when a generic type is written.</summary>
    private static readonly CompositeFormat GenericTypeMessage = CompositeFormat.Parse("Cannot serialize a generic type '{0}'.");

    /// <summary>The attribute that marks collection properties whose default value is null.</summary>
    private static readonly DefaultValueAttribute NullDefaultValueAttribute = new(null);

    /// <summary>The destination writer.</summary>
    private XmlWriter _writer;

    /// <summary>The destination writer when it is an <see cref="XmlTextWriter"/>, whose formatting must follow xml:space.</summary>
    private XmlTextWriter _xmlTextWriter;

    /// <summary>Initializes a new instance of the <see cref="MarkupWriter"/> class.</summary>
    /// <param name="writer">The destination writer.</param>
    internal MarkupWriter(XmlWriter writer)
    {
        _writer = writer;
        _xmlTextWriter = writer as XmlTextWriter;
    }

    /// <summary>Gets the markup object that describes an instance.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <returns>The markup object, using expression mode.</returns>
    public static MarkupObject GetMarkupObjectFor(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        var manager = new XamlDesignerSerializationManager(null)
        {
            XamlWriterMode = XamlWriterMode.Expression,
        };
        return new ElementMarkupObject(instance, manager);
    }

    /// <summary>Gets the markup object that describes an instance.</summary>
    /// <param name="instance">The object to describe.</param>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>The markup object.</returns>
    public static MarkupObject GetMarkupObjectFor(object instance, XamlDesignerSerializationManager manager)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(manager);
        return new ElementMarkupObject(instance, manager);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The writer holds no resources.
    }

    /// <summary>Writes an object graph.</summary>
    /// <param name="writer">The destination writer.</param>
    /// <param name="instance">The root object.</param>
    internal static void SaveAsXml(XmlWriter writer, object instance)
    {
        ArgumentNullException.ThrowIfNull(writer);
        SaveAsXml(writer, GetMarkupObjectFor(instance));
    }

    /// <summary>Writes an object graph using a serialization manager.</summary>
    /// <param name="writer">The destination writer.</param>
    /// <param name="instance">The root object.</param>
    /// <param name="manager">The serialization manager.</param>
    internal static void SaveAsXml(XmlWriter writer, object instance, XamlDesignerSerializationManager manager)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(manager);
        manager.ClearXmlWriter();
        SaveAsXml(writer, GetMarkupObjectFor(instance, manager));
    }

    /// <summary>Writes a markup object.</summary>
    /// <param name="writer">The destination writer.</param>
    /// <param name="item">The root markup object.</param>
    internal static void SaveAsXml(XmlWriter writer, MarkupObject item)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(item);
        try
        {
            using var markupWriter = new MarkupWriter(writer);
            markupWriter.WriteItem(item);
        }
        finally
        {
            writer.Flush();
        }
    }

    /// <summary>Throws when a type cannot be written because it is nested, non-public or generic.</summary>
    /// <param name="type">The type to check.</param>
    internal static void VerifyTypeIsSerializable(Type type)
    {
        var format = GetSerializabilityMessage(type);
        if (format is null)
        {
            return;
        }

        throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, format, type));
    }

    /// <summary>Gets the element name of a type, leaving the Extension suffix out of markup extensions.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The element name.</returns>
    internal static string GetElementName(Type type)
    {
        var name = type.Name;
        return typeof(MarkupExtension).IsAssignableFrom(type) && name.EndsWith(ExtensionSuffix, StringComparison.Ordinal)
            ? name[..^ExtensionLength]
            : name;
    }

    /// <summary>Writes a root item, declaring all namespaces on its element.</summary>
    /// <param name="item">The root markup object.</param>
    internal void WriteItem(MarkupObject item)
    {
        // The type is checked here and again in WriteItem(item, scope), because the item is wrapped
        // in an ExtensionSimplifierMarkupObject whose type is the one checked later.
        VerifyTypeIsSerializable(item.ObjectType);
        var scope = new MarkupScope(null);
        scope.RecordMapping(string.Empty, MarkupNamespaceCache.GetNamespaceUriFor(item.ObjectType));

        // Make every namespace visible at the top of the document.
        _ = RecordNamespaces(scope, item, new MarkupWriterContext(scope), false);
        item = new ExtensionSimplifierMarkupObject(item, null);
        WriteItem(item, scope);
        _writer = null;
    }

    /// <summary>Gets the message that says why a type cannot be written.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The message format, or null when the type can be written.</returns>
    private static CompositeFormat GetSerializabilityMessage(Type type)
    {
        if (type.IsNestedPublic)
        {
            return NestedPublicTypeMessage;
        }

        if (!type.IsPublic)
        {
            return NonPublicTypeMessage;
        }

        return type.IsGenericType ? GenericTypeMessage : null;
    }

    /// <summary>Gets a value indicating whether a type is written as a collection.</summary>
    /// <param name="type">The type.</param>
    /// <returns>True for enumerable types and arrays.</returns>
    private static bool IsCollectionType(Type type) => typeof(IEnumerable).IsAssignableFrom(type) || typeof(Array).IsAssignableFrom(type);

    /// <summary>Gets a value indicating whether an item has properties other than its string value.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True when the item has a property that is not its value as a string.</returns>
    private static bool HasNonValueProperties(MarkupObject item)
    {
        foreach (var property in item.Properties)
        {
            if (!property.IsValueAsString)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the text of an item that is written as a string.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The text, or null when the item does not start with its string value.</returns>
    private static string TextValue(MarkupObject item)
    {
        using var enumerator = item.Properties.GetEnumerator();
        return enumerator.MoveNext() && enumerator.Current.IsValueAsString ? enumerator.Current.StringValue : null;
    }

    /// <summary>Records the namespaces an item and its properties need in a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="item">The item.</param>
    /// <param name="context">The context assigned to the item.</param>
    /// <param name="lastWasString">Whether the previous sibling was written as a string.</param>
    /// <returns>True when the item is written as a plain string.</returns>
    private bool RecordNamespaces(MarkupScope scope, MarkupObject item, IValueSerializerContext context, bool lastWasString)
    {
        // Strings written as content need no xmlns declaration: <Button>Hello</Button> should not
        // bring in the System namespace, but <Button><s:String>Hello</s:String></Button> should.
        var result = true;
        if (lastWasString || item.ObjectType != typeof(string) || HasNonValueProperties(item))
        {
            _ = scope.MakeAddressable(item.ObjectType);
            result = false;
        }

        item.AssignRootContext(context);
        lastWasString = false;
        foreach (var property in item.Properties)
        {
            lastWasString = RecordPropertyNamespaces(scope, property, context, lastWasString);
        }

        return result;
    }

    /// <summary>Records the namespaces one property needs in a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="property">The property.</param>
    /// <param name="context">The context assigned to the items.</param>
    /// <param name="lastWasString">Whether the previous item was written as a string.</param>
    /// <returns>Whether the last item of the property was written as a string.</returns>
    private bool RecordPropertyNamespaces(MarkupScope scope, MarkupProperty property, IValueSerializerContext context, bool lastWasString)
    {
        if (property.IsComposite)
        {
            var isCollection = IsCollectionType(property.PropertyType);
            foreach (var subItem in property.Items)
            {
                lastWasString = RecordNamespaces(scope, subItem, context, lastWasString || isCollection);
            }
        }
        else
        {
            scope.MakeAddressable(property.TypeReferences);
        }

        if (property.DependencyProperty is not null)
        {
            _ = scope.MakeAddressable(property.DependencyProperty.OwnerType);
        }

        if (property.IsKey)
        {
            _ = scope.MakeAddressable(MarkupNamespaceCache.XamlNamespace);
        }

        return lastWasString;
    }
}
