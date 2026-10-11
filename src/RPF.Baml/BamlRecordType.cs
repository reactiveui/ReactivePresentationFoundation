// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>Identifies Microsoft BAML protocol records.</summary>
internal enum BamlRecordType
{
    /// <summary>Identifies Unknown.</summary>
    Unknown = 0,

    /// <summary>Identifies DocumentStart.</summary>
    DocumentStart = 1,

    /// <summary>Identifies DocumentEnd.</summary>
    DocumentEnd = 2,

    /// <summary>Identifies ElementStart.</summary>
    ElementStart = 3,

    /// <summary>Identifies ElementEnd.</summary>
    ElementEnd = 4,

    /// <summary>Identifies Property.</summary>
    Property = 5,

    /// <summary>Identifies PropertyCustom.</summary>
    PropertyCustom = 6,

    /// <summary>Identifies PropertyComplexStart.</summary>
    PropertyComplexStart = 7,

    /// <summary>Identifies PropertyComplexEnd.</summary>
    PropertyComplexEnd = 8,

    /// <summary>Identifies PropertyArrayStart.</summary>
    PropertyArrayStart = 9,

    /// <summary>Identifies PropertyArrayEnd.</summary>
    PropertyArrayEnd = 10,

    /// <summary>Identifies PropertyIListStart.</summary>
    PropertyIListStart = 11,

    /// <summary>Identifies PropertyIListEnd.</summary>
    PropertyIListEnd = 12,

    /// <summary>Identifies PropertyIDictionaryStart.</summary>
    PropertyIDictionaryStart = 13,

    /// <summary>Identifies PropertyIDictionaryEnd.</summary>
    PropertyIDictionaryEnd = 14,

    /// <summary>Identifies LiteralContent.</summary>
    LiteralContent = 15,

    /// <summary>Identifies Text.</summary>
    Text = 16,

    /// <summary>Identifies TextWithConverter.</summary>
    TextWithConverter = 17,

    /// <summary>Identifies RoutedEvent.</summary>
    RoutedEvent = 18,

    /// <summary>Identifies ClrEvent.</summary>
    ClrEvent = 19,

    /// <summary>Identifies XmlnsProperty.</summary>
    XmlnsProperty = 20,

    /// <summary>Identifies XmlAttribute.</summary>
    XmlAttribute = 21,

    /// <summary>Identifies ProcessingInstruction.</summary>
    ProcessingInstruction = 22,

    /// <summary>Identifies Comment.</summary>
    Comment = 23,

    /// <summary>Identifies DefTag.</summary>
    DefTag = 24,

    /// <summary>Identifies DefAttribute.</summary>
    DefAttribute = 25,

    /// <summary>Identifies EndAttributes.</summary>
    EndAttributes = 26,

    /// <summary>Identifies PIMapping.</summary>
    PIMapping = 27,

    /// <summary>Identifies AssemblyInfo.</summary>
    AssemblyInfo = 28,

    /// <summary>Identifies TypeInfo.</summary>
    TypeInfo = 29,

    /// <summary>Identifies TypeSerializerInfo.</summary>
    TypeSerializerInfo = 30,

    /// <summary>Identifies AttributeInfo.</summary>
    AttributeInfo = 31,

    /// <summary>Identifies StringInfo.</summary>
    StringInfo = 32,

    /// <summary>Identifies PropertyStringReference.</summary>
    PropertyStringReference = 33,

    /// <summary>Identifies PropertyTypeReference.</summary>
    PropertyTypeReference = 34,

    /// <summary>Identifies PropertyWithExtension.</summary>
    PropertyWithExtension = 35,

    /// <summary>Identifies PropertyWithConverter.</summary>
    PropertyWithConverter = 36,

    /// <summary>Identifies DeferableContentStart.</summary>
    DeferableContentStart = 37,

    /// <summary>Identifies DefAttributeKeyString.</summary>
    DefAttributeKeyString = 38,

    /// <summary>Identifies DefAttributeKeyType.</summary>
    DefAttributeKeyType = 39,

    /// <summary>Identifies KeyElementStart.</summary>
    KeyElementStart = 40,

    /// <summary>Identifies KeyElementEnd.</summary>
    KeyElementEnd = 41,

    /// <summary>Identifies ConstructorParametersStart.</summary>
    ConstructorParametersStart = 42,

    /// <summary>Identifies ConstructorParametersEnd.</summary>
    ConstructorParametersEnd = 43,

    /// <summary>Identifies ConstructorParameterType.</summary>
    ConstructorParameterType = 44,

    /// <summary>Identifies ConnectionId.</summary>
    ConnectionId = 45,

    /// <summary>Identifies ContentProperty.</summary>
    ContentProperty = 46,

    /// <summary>Identifies NamedElementStart.</summary>
    NamedElementStart = 47,

    /// <summary>Identifies StaticResourceStart.</summary>
    StaticResourceStart = 48,

    /// <summary>Identifies StaticResourceEnd.</summary>
    StaticResourceEnd = 49,

    /// <summary>Identifies StaticResourceId.</summary>
    StaticResourceId = 50,

    /// <summary>Identifies TextWithId.</summary>
    TextWithId = 51,

    /// <summary>Identifies PresentationOptionsAttribute.</summary>
    PresentationOptionsAttribute = 52,

    /// <summary>Identifies LineNumberAndPosition.</summary>
    LineNumberAndPosition = 53,

    /// <summary>Identifies LinePosition.</summary>
    LinePosition = 54,

    /// <summary>Identifies OptimizedStaticResource.</summary>
    OptimizedStaticResource = 55,

    /// <summary>Identifies PropertyWithStaticResourceId.</summary>
    PropertyWithStaticResourceId = 56,

    /// <summary>Identifies LastRecordType.</summary>
    LastRecordType = 57,
}
