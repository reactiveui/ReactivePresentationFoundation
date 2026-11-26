// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>Describes the field layout of every BAML record type that the record reader and writer support.</summary>
internal static class BamlRecordLayout
{
    /// <summary>The number of record type slots.</summary>
    private const int SlotCount = (int)BamlRecordType.LastRecordType;

    /// <summary>The index of the position field among the numeric fields of a key that starts with a type and flags.</summary>
    private const int TypeKeyPositionIndex = 2;

    /// <summary>The fields of each record type, or null when the type is not supported.</summary>
    private static readonly BamlFieldKind[]?[] s_fields = new BamlFieldKind[SlotCount][];

    /// <summary>Whether each record type carries a record size.</summary>
    private static readonly bool[] s_variable = new bool[SlotCount];

    /// <summary>The index among the numeric fields of the field that holds a stream position, or -1.</summary>
    private static readonly int[] s_position = CreatePositionIndexes();

    /// <summary>Registers the layouts.</summary>
    static BamlRecordLayout()
    {
        RegisterStructure();
        RegisterProperties();
        RegisterValues();
        RegisterTables();
    }

    /// <summary>Determines whether a record type can be read and written.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the type is supported.</returns>
    internal static bool IsSupported(BamlRecordType type) => (int)type is > 0 and < SlotCount && s_fields[(int)type] is not null;

    /// <summary>Determines whether a record type defines an entry of a map table.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record defines an assembly, type, attribute or string.</returns>
    internal static bool IsTable(BamlRecordType type) =>
        type is BamlRecordType.AssemblyInfo or BamlRecordType.TypeInfo or BamlRecordType.TypeSerializerInfo
            or BamlRecordType.AttributeInfo or BamlRecordType.StringInfo;

    /// <summary>Determines whether a record type carries a record size.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record is variable sized.</returns>
    internal static bool IsVariable(BamlRecordType type) => s_variable[(int)type];

    /// <summary>Gets the fields of a record type.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>The fields in stream order.</returns>
    internal static BamlFieldKind[] Fields(BamlRecordType type) => s_fields[(int)type] ?? [];

    /// <summary>Gets the index among the numeric fields of the field that holds a stream position.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>The index, or -1 when the record holds no position.</returns>
    internal static int PositionIndex(BamlRecordType type) => s_position[(int)type];

    /// <summary>Creates the table of position field indexes.</summary>
    /// <returns>The table.</returns>
    private static int[] CreatePositionIndexes()
    {
        var table = new int[SlotCount];
        Array.Fill(table, -1);
        table[(int)BamlRecordType.DeferableContentStart] = 0;
        table[(int)BamlRecordType.DefAttributeKeyString] = 1;
        table[(int)BamlRecordType.DefAttributeKeyType] = TypeKeyPositionIndex;
        table[(int)BamlRecordType.KeyElementStart] = TypeKeyPositionIndex;
        return table;
    }

    /// <summary>Registers the layout of one record type.</summary>
    /// <param name="type">The record type.</param>
    /// <param name="variable">Whether the record carries a record size.</param>
    /// <param name="fields">The fields in stream order.</param>
    private static void Define(BamlRecordType type, bool variable, params BamlFieldKind[] fields)
    {
        s_fields[(int)type] = fields;
        s_variable[(int)type] = variable;
    }

    /// <summary>Registers the document, element and constructor records.</summary>
    private static void RegisterStructure()
    {
        Define(BamlRecordType.DocumentStart, false, BamlFieldKind.Bool, BamlFieldKind.Int, BamlFieldKind.Bool);
        Define(BamlRecordType.DocumentEnd, false);
        Define(BamlRecordType.ElementStart, false, BamlFieldKind.Short, BamlFieldKind.Byte);
        Define(BamlRecordType.StaticResourceStart, false, BamlFieldKind.Short, BamlFieldKind.Byte);
        Define(BamlRecordType.NamedElementStart, true, BamlFieldKind.Short, BamlFieldKind.String);
        Define(BamlRecordType.ElementEnd, false);
        Define(BamlRecordType.StaticResourceEnd, false);
        Define(BamlRecordType.KeyElementEnd, false);
        Define(BamlRecordType.ConstructorParametersStart, false);
        Define(BamlRecordType.ConstructorParametersEnd, false);
        Define(BamlRecordType.ConstructorParameterType, false, BamlFieldKind.Short);
        Define(BamlRecordType.ConnectionId, false, BamlFieldKind.Int);
        Define(BamlRecordType.LineNumberAndPosition, false, BamlFieldKind.Int, BamlFieldKind.Int);
        Define(BamlRecordType.LinePosition, false, BamlFieldKind.Int);
        Define(BamlRecordType.DeferableContentStart, false, BamlFieldKind.Int);
    }

    /// <summary>Registers the property records.</summary>
    private static void RegisterProperties()
    {
        Define(BamlRecordType.Property, true, BamlFieldKind.Short, BamlFieldKind.String);
        Define(BamlRecordType.PropertyWithConverter, true, BamlFieldKind.Short, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyCustom, true, BamlFieldKind.Short, BamlFieldKind.Short);
        Define(BamlRecordType.RoutedEvent, true, BamlFieldKind.Short, BamlFieldKind.String);
        Define(BamlRecordType.PropertyComplexStart, false, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyArrayStart, false, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyIListStart, false, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyIDictionaryStart, false, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyComplexEnd, false);
        Define(BamlRecordType.PropertyArrayEnd, false);
        Define(BamlRecordType.PropertyIListEnd, false);
        Define(BamlRecordType.PropertyIDictionaryEnd, false);
        Define(BamlRecordType.PropertyStringReference, false, BamlFieldKind.Short, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyTypeReference, false, BamlFieldKind.Short, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyWithExtension, false, BamlFieldKind.Short, BamlFieldKind.Short, BamlFieldKind.Short);
        Define(BamlRecordType.PropertyWithStaticResourceId, false, BamlFieldKind.Short, BamlFieldKind.Short);
        Define(BamlRecordType.ContentProperty, false, BamlFieldKind.Short);
    }

    /// <summary>Registers the value, key and resource records.</summary>
    private static void RegisterValues()
    {
        Define(BamlRecordType.Text, true, BamlFieldKind.String);
        Define(BamlRecordType.TextWithConverter, true, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.TextWithId, true, BamlFieldKind.Short);
        Define(BamlRecordType.LiteralContent, true, BamlFieldKind.String, BamlFieldKind.Int, BamlFieldKind.Int);
        Define(BamlRecordType.DefAttribute, true, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.PresentationOptionsAttribute, true, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.DefAttributeKeyString, true, BamlFieldKind.Short, BamlFieldKind.Int, BamlFieldKind.Bool, BamlFieldKind.Bool);
        Define(
            BamlRecordType.DefAttributeKeyType,
            false,
            BamlFieldKind.Short,
            BamlFieldKind.Byte,
            BamlFieldKind.Int,
            BamlFieldKind.Bool,
            BamlFieldKind.Bool);
        Define(
            BamlRecordType.KeyElementStart,
            false,
            BamlFieldKind.Short,
            BamlFieldKind.Byte,
            BamlFieldKind.Int,
            BamlFieldKind.Bool,
            BamlFieldKind.Bool);
        Define(BamlRecordType.StaticResourceId, false, BamlFieldKind.Short);
        Define(BamlRecordType.OptimizedStaticResource, false, BamlFieldKind.Byte, BamlFieldKind.Short);
    }

    /// <summary>Registers the namespace mapping and map table records.</summary>
    private static void RegisterTables()
    {
        Define(BamlRecordType.XmlnsProperty, true, BamlFieldKind.String, BamlFieldKind.String, BamlFieldKind.ShortList);
        Define(BamlRecordType.PIMapping, true, BamlFieldKind.String, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.AssemblyInfo, true, BamlFieldKind.Short, BamlFieldKind.String);
        Define(BamlRecordType.TypeInfo, true, BamlFieldKind.Short, BamlFieldKind.Short, BamlFieldKind.String);
        Define(BamlRecordType.TypeSerializerInfo, true, BamlFieldKind.Short, BamlFieldKind.Short, BamlFieldKind.String, BamlFieldKind.Short);
        Define(BamlRecordType.AttributeInfo, true, BamlFieldKind.Short, BamlFieldKind.Short, BamlFieldKind.Byte, BamlFieldKind.String);
        Define(BamlRecordType.StringInfo, true, BamlFieldKind.Short, BamlFieldKind.String);
    }
}
