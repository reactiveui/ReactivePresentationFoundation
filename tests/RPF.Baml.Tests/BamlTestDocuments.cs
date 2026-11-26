// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml.Tests;

/// <summary>Creates the documents that the record tests read and write.</summary>
internal static class BamlTestDocuments
{
    /// <summary>The full name of the type of the button.</summary>
    internal const string ButtonType = "System.Windows.Controls.Button";

    /// <summary>The full name of the type of the resource dictionary.</summary>
    private const string DictionaryType = "System.Windows.ResourceDictionary";

    /// <summary>The identifier of the assembly of the test document.</summary>
    private const long AssemblyId = 3;

    /// <summary>The identifier of the first type of the test document.</summary>
    private const long TypeId = 7;

    /// <summary>The identifier of the type with a serializer of the test document.</summary>
    private const long SerializerTypeId = 8;

    /// <summary>The identifier of the serializer.</summary>
    private const long SerializerId = 9;

    /// <summary>The identifier of the attribute of the test document.</summary>
    private const long AttributeId = 5;

    /// <summary>The identifier of the string of the test document.</summary>
    private const long StringId = 4;

    /// <summary>The identifier of the static resource of the test document.</summary>
    private const long ResourceId = 2;

    /// <summary>The second field of the type with a serializer: the assembly and the flags.</summary>
    private const long AssemblyAndFlags = 0x3003;

    /// <summary>The serializer of the custom property with the flag of a type identifier.</summary>
    private const long CustomSerializer = 0x4005;

    /// <summary>The extension of the property with extension, with the flag of a type extension.</summary>
    private const long ExtensionWithFlag = 0x4100;

    /// <summary>The connection identifier.</summary>
    private const long Connection = 42;

    /// <summary>The line number.</summary>
    private const long Line = 12;

    /// <summary>The line position.</summary>
    private const long Position = 56;

    /// <summary>The line position that follows a line number.</summary>
    private const long NumberedPosition = 34;

    /// <summary>The payload of the custom property.</summary>
    private static readonly byte[] s_payload = [1, 2, 3, 4];

    /// <summary>Creates a document that has a record of every supported type with distinctive field values.</summary>
    /// <returns>The document.</returns>
    internal static BamlDocument AllRecordTypes()
    {
        var builder = new BamlTestDocument().Start();
        _ = builder.Add(BamlRecordType.AssemblyInfo, [AssemblyId], "Contoso.Widgets, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null");
        _ = builder.Add(BamlRecordType.TypeInfo, [TypeId, AssemblyId], "Contoso.Widgets.Gauge");
        _ = builder.Add(BamlRecordType.TypeSerializerInfo, [SerializerTypeId, AssemblyAndFlags, SerializerId], "Contoso.Widgets.Dial");
        _ = builder.Add(BamlRecordType.AttributeInfo, [AttributeId, TypeId, ResourceId], "Reading");
        _ = builder.Add(BamlRecordType.StringInfo, [StringId], "A string of the table");
        _ = builder.Add(BamlRecordType.PIMapping, [AssemblyId], "http://contoso.example/widgets", "Contoso.Widgets");
        builder.Add(BamlRecordType.XmlnsProperty, [], "w", "http://contoso.example/widgets").SetIds([(short)AssemblyId, (short)StringId]);
        AddElements(builder);
        AddProperties(builder);
        AddContent(builder);
        AddScopes(builder);
        AddKeys(builder);
        _ = builder.Add(BamlRecordType.ElementEnd, []);
        _ = builder.Add(BamlRecordType.DeferableContentStart, [0]);
        _ = builder.Add(BamlRecordType.ElementEnd, []);
        return new(BamlDocument.CreateVersion(), builder.End().Records);
    }

    /// <summary>
    /// Creates a dictionary with deferred content: two keys that point at their values, which follow the keys.
    /// The offsets of the records are set by the writer.
    /// </summary>
    /// <returns>The document.</returns>
    internal static BamlDocument DeferredDictionary()
    {
        var builder = new BamlTestDocument().Start();
        _ = builder.Add(BamlRecordType.StringInfo, [0], "first");
        _ = builder.Add(BamlRecordType.StringInfo, [1], "second");
        _ = builder.Add(BamlRecordType.ElementStart, [BamlTestDocument.KnownType(DictionaryType), 0]);
        var content = builder.Add(BamlRecordType.DeferableContentStart, [0]);
        var firstKey = builder.Add(BamlRecordType.DefAttributeKeyString, [0, 0, 1, 1]);
        var secondKey = builder.Add(BamlRecordType.DefAttributeKeyString, [1, 0, 1, 1]);
        var firstValue = builder.Add(BamlRecordType.ElementStart, [BamlTestDocument.KnownType(ButtonType), 0]);
        _ = builder.Add(BamlRecordType.Property, [BamlTestDocument.KnownProperty("ContentControl_Content")], "one");
        _ = builder.Add(BamlRecordType.ElementEnd, []);
        var secondValue = builder.Add(BamlRecordType.ElementStart, [BamlTestDocument.KnownType(ButtonType), 0]);
        _ = builder.Add(BamlRecordType.Text, [], "two");
        _ = builder.Add(BamlRecordType.ElementEnd, []);
        var end = builder.Add(BamlRecordType.ElementEnd, []);
        _ = builder.End();
        content.AnchorBase = content;
        content.Anchor = end;
        firstKey.AnchorBase = firstValue;
        firstKey.Anchor = firstValue;
        secondKey.AnchorBase = firstValue;
        secondKey.Anchor = secondValue;
        return new(BamlDocument.CreateVersion(), builder.Records);
    }

    /// <summary>Adds the element records.</summary>
    /// <param name="builder">The builder.</param>
    private static void AddElements(BamlTestDocument builder)
    {
        _ = builder.Add(BamlRecordType.ElementStart, [TypeId, AssemblyId]);
        _ = builder.Add(BamlRecordType.StaticResourceStart, [TypeId, 1]);
        _ = builder.Add(BamlRecordType.StaticResourceEnd, []);
        _ = builder.Add(BamlRecordType.NamedElementStart, [TypeId], "gauge1");
        _ = builder.Add(BamlRecordType.DefAttribute, [BamlMapTable.UidStringId], "Gauge_1");
        _ = builder.Add(BamlRecordType.PresentationOptionsAttribute, [StringId], "Freeze");
    }

    /// <summary>Adds the property records.</summary>
    /// <param name="builder">The builder.</param>
    private static void AddProperties(BamlTestDocument builder)
    {
        _ = builder.Add(BamlRecordType.Property, [AttributeId], "Value");
        _ = builder.Add(BamlRecordType.PropertyWithConverter, [AttributeId, SerializerTypeId], "1,2");
        builder.Add(BamlRecordType.PropertyCustom, [AttributeId, CustomSerializer]).SetData(s_payload);
        _ = builder.Add(BamlRecordType.PropertyStringReference, [AttributeId, StringId]);
        _ = builder.Add(BamlRecordType.PropertyTypeReference, [AttributeId, TypeId]);
        _ = builder.Add(BamlRecordType.PropertyWithExtension, [AttributeId, ExtensionWithFlag, StringId]);
        _ = builder.Add(BamlRecordType.PropertyWithStaticResourceId, [AttributeId, ResourceId]);
        _ = builder.Add(BamlRecordType.RoutedEvent, [AttributeId], "OnReadingChanged");
        _ = builder.Add(BamlRecordType.ContentProperty, [AttributeId]);
        _ = builder.Add(BamlRecordType.ConnectionId, [Connection]);
        _ = builder.Add(BamlRecordType.LineNumberAndPosition, [Line, NumberedPosition]);
        _ = builder.Add(BamlRecordType.LinePosition, [Position]);
    }

    /// <summary>Adds the text records.</summary>
    /// <param name="builder">The builder.</param>
    private static void AddContent(BamlTestDocument builder)
    {
        _ = builder.Add(BamlRecordType.PropertyComplexStart, [AttributeId]);
        _ = builder.Add(BamlRecordType.Text, [], "A text");
        _ = builder.Add(BamlRecordType.TextWithConverter, [SerializerTypeId], "A converted text");
        _ = builder.Add(BamlRecordType.TextWithId, [StringId]);
        _ = builder.Add(BamlRecordType.LiteralContent, [0, 0], "<b>literal</b>");
        _ = builder.Add(BamlRecordType.PropertyComplexEnd, []);
    }

    /// <summary>Adds the records that open and close scopes.</summary>
    /// <param name="builder">The builder.</param>
    private static void AddScopes(BamlTestDocument builder)
    {
        _ = builder.Add(BamlRecordType.PropertyArrayStart, [AttributeId]);
        _ = builder.Add(BamlRecordType.PropertyArrayEnd, []);
        _ = builder.Add(BamlRecordType.PropertyIListStart, [AttributeId]);
        _ = builder.Add(BamlRecordType.PropertyIListEnd, []);
        _ = builder.Add(BamlRecordType.PropertyIDictionaryStart, [AttributeId]);
        _ = builder.Add(BamlRecordType.PropertyIDictionaryEnd, []);
        _ = builder.Add(BamlRecordType.ConstructorParametersStart, []);
        _ = builder.Add(BamlRecordType.ConstructorParameterType, [TypeId]);
        _ = builder.Add(BamlRecordType.ConstructorParametersEnd, []);
    }

    /// <summary>Adds the key and static resource records.</summary>
    /// <param name="builder">The builder.</param>
    private static void AddKeys(BamlTestDocument builder)
    {
        _ = builder.Add(BamlRecordType.StaticResourceId, [ResourceId]);
        _ = builder.Add(BamlRecordType.OptimizedStaticResource, [1, StringId]);
        _ = builder.Add(BamlRecordType.KeyElementStart, [TypeId, 0, 0, 1, 1]);
        _ = builder.Add(BamlRecordType.KeyElementEnd, []);
        _ = builder.Add(BamlRecordType.DefAttributeKeyType, [TypeId, 0, 0, 1, 0]);
        _ = builder.Add(BamlRecordType.DefAttributeKeyString, [StringId, 0, 0, 1]);
    }
}
