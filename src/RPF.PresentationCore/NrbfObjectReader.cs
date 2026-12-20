// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/winforms v11.0.0, src/System.Private.Windows.Core/src/System/Private/Windows/Nrbf/SerializationRecordExtensions.cs.
using System.Collections;
using System.Drawing;
using System.Formats.Nrbf;
using System.Reflection.Metadata;
using System.Text;
using DrawingPoint = System.Drawing.Point;
using DrawingSize = System.Drawing.Size;

namespace System.Windows.Nrbf;

/// <summary>Reads the objects that the clipboard and drag and drop carry in the .NET remoting binary format without <c>BinaryFormatter</c>.</summary>
internal static class NrbfObjectReader
{
    /// <summary>The name of the member that holds the value of a primitive.</summary>
    private const string ValueMember = "m_value";

    /// <summary>The name of the member that holds the items of a list.</summary>
    private const string ItemsMember = "_items";

    /// <summary>The name of the member that holds the number of items of a list.</summary>
    private const string SizeMember = "_size";

    /// <summary>The name of the member that holds the horizontal coordinate.</summary>
    private const string XMember = "x";

    /// <summary>The name of the member that holds the vertical coordinate.</summary>
    private const string YMember = "y";

    /// <summary>The name of the member that holds the width.</summary>
    private const string WidthMember = "width";

    /// <summary>The name of the member that holds the height.</summary>
    private const string HeightMember = "height";

    /// <summary>The name of the member that holds the name of a color.</summary>
    private const string NameMember = "name";

    /// <summary>The name of the member that holds the ARGB value of a color.</summary>
    private const string ColorValueMember = "value";

    /// <summary>The name of the member that holds the known color of a color.</summary>
    private const string KnownColorMember = "knownColor";

    /// <summary>The name of the member that holds the state flags of a color.</summary>
    private const string StateMember = "state";

    /// <summary>The full name of the generic list class.</summary>
    private const string ListDefinition = "System.Collections.Generic.List`1";

    /// <summary>The readers of the classes that wrap a primitive, by class name.</summary>
    private static readonly Dictionary<string, Func<ClassRecord, object?>> ClassReaders = new(StringComparer.Ordinal)
    {
        ["System.Boolean"] = static record => record.GetBoolean(ValueMember),
        ["System.Byte"] = static record => record.GetByte(ValueMember),
        ["System.SByte"] = static record => record.GetSByte(ValueMember),
        ["System.Char"] = static record => record.GetChar(ValueMember),
        ["System.Int16"] = static record => record.GetInt16(ValueMember),
        ["System.UInt16"] = static record => record.GetUInt16(ValueMember),
        ["System.Int32"] = static record => record.GetInt32(ValueMember),
        ["System.UInt32"] = static record => record.GetUInt32(ValueMember),
        ["System.Int64"] = static record => record.GetInt64(ValueMember),
        ["System.UInt64"] = static record => record.GetUInt64(ValueMember),
        ["System.Single"] = static record => record.GetSingle(ValueMember),
        ["System.Double"] = static record => record.GetDouble(ValueMember),
        ["System.Decimal"] = static record => ReadDecimal(record),
        ["System.DateTime"] = static record => ReadDateTime(record),
        ["System.TimeSpan"] = static record => new TimeSpan(record.GetInt64("_ticks")),
        ["System.IntPtr"] = static record => (nint)record.GetInt64("value"),
        ["System.UIntPtr"] = static record => (nuint)record.GetUInt64("value"),
        ["System.NotSupportedException"] = static record => new NotSupportedException(record.GetString("Message")),
        ["System.Collections.ArrayList"] = ReadArrayList,
        ["System.Collections.Hashtable"] = ReadHashtable,
        ["System.Drawing.Point"] = static record => new DrawingPoint(record.GetInt32(XMember), record.GetInt32(YMember)),
        ["System.Drawing.Size"] = static record => new DrawingSize(record.GetInt32(WidthMember), record.GetInt32(HeightMember)),
        ["System.Drawing.PointF"] = static record => new PointF(record.GetSingle(XMember), record.GetSingle(YMember)),
        ["System.Drawing.SizeF"] = static record => new SizeF(record.GetSingle(WidthMember), record.GetSingle(HeightMember)),
        ["System.Drawing.Rectangle"] = static record =>
            new Rectangle(record.GetInt32(XMember), record.GetInt32(YMember), record.GetInt32(WidthMember), record.GetInt32(HeightMember)),
        ["System.Drawing.RectangleF"] = static record =>
            new RectangleF(record.GetSingle(XMember), record.GetSingle(YMember), record.GetSingle(WidthMember), record.GetSingle(HeightMember)),
        ["System.Drawing.Color"] = static record => ReadColor(record),
    };

    /// <summary>The readers of lists, by the full name of the element type.</summary>
    private static readonly Dictionary<string, Func<ClassRecord, object>> ListReaders = new(StringComparer.Ordinal)
    {
        ["System.Boolean"] = ReadList<bool>,
        ["System.Byte"] = ReadList<byte>,
        ["System.SByte"] = ReadList<sbyte>,
        ["System.Char"] = ReadList<char>,
        ["System.Int16"] = ReadList<short>,
        ["System.UInt16"] = ReadList<ushort>,
        ["System.Int32"] = ReadList<int>,
        ["System.UInt32"] = ReadList<uint>,
        ["System.Int64"] = ReadList<long>,
        ["System.UInt64"] = ReadList<ulong>,
        ["System.Single"] = ReadList<float>,
        ["System.Double"] = ReadList<double>,
        ["System.Decimal"] = ReadList<decimal>,
        ["System.DateTime"] = ReadList<DateTime>,
        ["System.TimeSpan"] = ReadList<TimeSpan>,
        ["System.String"] = ReadList<string>,
    };

    /// <summary>The types that are known by their full name, with lists and arrays by their closed names.</summary>
    private static readonly Dictionary<string, Type> KnownTypes = CreateKnownTypes();

    /// <summary>Tries to read the object of a record when it is one of the supported types.</summary>
    /// <param name="record">The root record.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object was read.</returns>
    internal static bool TryGetObject(SerializationRecord record, out object? value)
    {
        value = null;
        if (record is PrimitiveTypeRecord primitive)
        {
            value = primitive.Value;
            return true;
        }

        try
        {
            value = record is ClassRecord classRecord ? ReadClass(classRecord) : ReadArray(record);
        }
        catch (Exception exception) when (exception is InvalidCastException or KeyNotFoundException or ArgumentException or InvalidOperationException)
        {
            value = null;
        }

        return value is not null;
    }

    /// <summary>Tries to find the type that a type name stands for, ignoring the assembly.</summary>
    /// <param name="typeName">The type name of a record.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when the type is one that is written and read without <c>BinaryFormatter</c>.</returns>
    internal static bool TryBindToType(TypeName typeName, out Type? type) => KnownTypes.TryGetValue(Normalize(typeName), out type);

    /// <summary>Gets whether the reader reads every instance of a type, so that the type never falls through to <c>BinaryFormatter</c>.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when the type is fully supported; hash tables, array lists and the exception are not.</returns>
    internal static bool IsFullySupportedType(Type type) =>
        type != typeof(Hashtable) && type != typeof(ArrayList) && type != typeof(NotSupportedException) && KnownTypes.ContainsValue(type);

    /// <summary>Gets the name of a type without the assembly, with the arguments of a generic type in brackets.</summary>
    /// <param name="typeName">The type name.</param>
    /// <returns>The normalized name.</returns>
    private static string Normalize(TypeName typeName)
    {
        if (!typeName.IsConstructedGenericType)
        {
            return typeName.FullName;
        }

        var arguments = typeName.GetGenericArguments();
        StringBuilder text = new();
        _ = text.Append(typeName.GetGenericTypeDefinition().FullName).Append('[');
        for (var index = 0; index < arguments.Length; index++)
        {
            _ = text.Append(index == 0 ? string.Empty : ",").Append(Normalize(arguments[index]));
        }

        return text.Append(']').ToString();
    }

    /// <summary>Creates the table of the known types.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<string, Type> CreateKnownTypes()
    {
        Dictionary<string, Type> types = [with(comparer: StringComparer.Ordinal)];
        AddElement<bool>(types);
        AddElement<byte>(types);
        AddElement<sbyte>(types);
        AddElement<char>(types);
        AddElement<short>(types);
        AddElement<ushort>(types);
        AddElement<int>(types);
        AddElement<uint>(types);
        AddElement<long>(types);
        AddElement<ulong>(types);
        AddElement<float>(types);
        AddElement<double>(types);
        AddElement<decimal>(types);
        AddElement<DateTime>(types);
        AddElement<TimeSpan>(types);
        AddElement<string>(types);

        types[typeof(nint).FullName!] = typeof(nint);
        types[typeof(nuint).FullName!] = typeof(nuint);
        types[typeof(NotSupportedException).FullName!] = typeof(NotSupportedException);
        types[typeof(Hashtable).FullName!] = typeof(Hashtable);
        types[typeof(ArrayList).FullName!] = typeof(ArrayList);
        types[typeof(DrawingPoint).FullName!] = typeof(DrawingPoint);
        types[typeof(PointF).FullName!] = typeof(PointF);
        types[typeof(DrawingSize).FullName!] = typeof(DrawingSize);
        types[typeof(SizeF).FullName!] = typeof(SizeF);
        types[typeof(Rectangle).FullName!] = typeof(Rectangle);
        types[typeof(RectangleF).FullName!] = typeof(RectangleF);
        types[typeof(Color).FullName!] = typeof(Color);
        return types;
    }

    /// <summary>Adds an element type with its array and list.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="types">The table.</param>
    private static void AddElement<T>(Dictionary<string, Type> types)
    {
        types[typeof(T).FullName!] = typeof(T);
        types[$"{typeof(T).FullName}[]"] = typeof(T[]);
        types[$"{ListDefinition}[{typeof(T).FullName}]"] = typeof(List<T>);
    }

    /// <summary>Reads a color from its private state, when the record has every member of it.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The color, or null when a member is missing.</returns>
    private static Color? ReadColor(ClassRecord record) =>
        record.HasMember(NameMember) && record.HasMember(ColorValueMember) && record.HasMember(KnownColorMember) && record.HasMember(StateMember)
            ? ColorFields.Create(record.GetInt64(ColorValueMember), record.GetInt16(StateMember), record.GetString(NameMember), (KnownColor)record.GetInt16(KnownColorMember))
            : null;

    /// <summary>Reads a class record of a supported class.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The object, or null when the class is not supported.</returns>
    private static object? ReadClass(ClassRecord record)
    {
        var typeName = record.TypeName;
        if (typeName.IsConstructedGenericType)
        {
            var arguments = typeName.GetGenericArguments();
            return typeName.GetGenericTypeDefinition().FullName == ListDefinition && arguments.Length == 1 && ListReaders.TryGetValue(arguments[0].FullName, out var readList)
                ? readList(record)
                : null;
        }

        return ClassReaders.TryGetValue(typeName.FullName, out var read) ? read(record) : null;
    }

    /// <summary>Reads an array record of a supported array.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The array, or null when the array is not supported.</returns>
    private static object? ReadArray(SerializationRecord record) => record switch
    {
        SZArrayRecord<byte> array => array.GetArray(),
        SZArrayRecord<sbyte> array => array.GetArray(),
        SZArrayRecord<short> array => array.GetArray(),
        SZArrayRecord<ushort> array => array.GetArray(),
        SZArrayRecord<int> array => array.GetArray(),
        SZArrayRecord<uint> array => array.GetArray(),
        SZArrayRecord<long> array => array.GetArray(),
        SZArrayRecord<ulong> array => array.GetArray(),
        _ => ReadOtherArray(record),
    };

    /// <summary>Reads an array record of floating point, text, boolean or time elements.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The array, or null when the array is not supported.</returns>
    private static object? ReadOtherArray(SerializationRecord record) => record switch
    {
        SZArrayRecord<float> array => array.GetArray(),
        SZArrayRecord<double> array => array.GetArray(),
        SZArrayRecord<char> array => array.GetArray(),
        SZArrayRecord<bool> array => array.GetArray(),
        SZArrayRecord<string> array => array.GetArray(),
        SZArrayRecord<decimal> array => array.GetArray(),
        SZArrayRecord<DateTime> array => array.GetArray(),
        SZArrayRecord<TimeSpan> array => array.GetArray(),
        _ => null,
    };

    /// <summary>Reads a decimal number from its parts.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The number.</returns>
    private static decimal ReadDecimal(ClassRecord record) =>
        new([record.GetInt32("lo"), record.GetInt32("mid"), record.GetInt32("hi"), record.GetInt32("flags")]);

    /// <summary>Reads a date and time from its ticks and kind.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The date and time.</returns>
    private static DateTime ReadDateTime(ClassRecord record)
    {
        const ulong TicksMask = 0x3FFFFFFFFFFFFFFF;
        const int KindShift = 62;
        var data = record.GetUInt64("dateData");
        return new((long)(data & TicksMask), (DateTimeKind)(int)(data >> KindShift));
    }

    /// <summary>Reads a list of one element type.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="record">The record.</param>
    /// <returns>The list.</returns>
    private static List<T?> ReadList<T>(ClassRecord record)
    {
        var size = record.GetInt32(SizeMember);
        var array = (record.GetSerializationRecord(ItemsMember) as SZArrayRecord<T>)?.GetArray() ?? [];
        List<T?> list = [with(capacity: size)];
        for (var index = 0; index < size; index++)
        {
            list.Add(array[index]);
        }

        return list;
    }

    /// <summary>Reads an array list of primitives and strings.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The list.</returns>
    private static ArrayList ReadArrayList(ClassRecord record)
    {
        var size = record.GetInt32(SizeMember);
        var items = (SZArrayRecord<SerializationRecord>)record.GetSerializationRecord(ItemsMember)!;
        var array = items.GetArray();
        ArrayList list = new(size);
        for (var index = 0; index < size; index++)
        {
            _ = list.Add(ReadElement(array[index]));
        }

        return list;
    }

    /// <summary>Reads a hash table of primitives and strings.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The table.</returns>
    private static Hashtable ReadHashtable(ClassRecord record)
    {
        var keys = ((SZArrayRecord<SerializationRecord>)record.GetSerializationRecord("Keys")!).GetArray();
        var values = ((SZArrayRecord<SerializationRecord>)record.GetSerializationRecord("Values")!).GetArray();
        if (keys.Length != values.Length)
        {
            throw new InvalidOperationException();
        }

        Hashtable table = new(keys.Length);
        for (var index = 0; index < keys.Length; index++)
        {
            table.Add(ReadElement(keys[index]) ?? throw new InvalidOperationException(), ReadElement(values[index]));
        }

        return table;
    }

    /// <summary>Reads an element of a collection, which is a primitive, a string or null.</summary>
    /// <param name="element">The record of the element.</param>
    /// <returns>The value.</returns>
    private static object? ReadElement(SerializationRecord? element) => element switch
    {
        null => null,
        PrimitiveTypeRecord primitive => primitive.Value,
        _ => throw new InvalidOperationException(),
    };
}
