// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/winforms v11.0.0, src/System.Private.Windows.Core/src/System/Private/Windows/BinaryFormat/BinaryFormatWriter.cs.
using System.Collections;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Windows.Ole;
using DrawingPoint = System.Drawing.Point;
using DrawingSize = System.Drawing.Size;

namespace System.Windows.Nrbf;

/// <summary>
/// Writes the objects that the clipboard and drag and drop carry in the .NET remoting binary format without <c>BinaryFormatter</c>: primitives, strings,
/// arrays and lists of them, hash tables and array lists of primitives, drawing primitives, an exception that carries a message, and JSON data.
/// </summary>
internal static class NrbfObjectWriter
{
    /// <summary>The id of the object that the stream describes.</summary>
    private const int RootId = 1;

    /// <summary>The id of the library that a record of a class of a library refers to.</summary>
    private const int LibraryId = 2;

    /// <summary>The id of the array that holds the items of a list.</summary>
    private const int ItemsId = 2;

    /// <summary>The id of the array that holds the values of a hash table.</summary>
    private const int ValuesId = 3;

    /// <summary>The id of the array that holds the bytes of JSON data.</summary>
    private const int JsonBytesId = 3;

    /// <summary>The id of the string that holds the type name of JSON data.</summary>
    private const int JsonTypeNameId = 4;

    /// <summary>The load factor that a hash table is written with.</summary>
    private const float DefaultLoadFactor = 1.0F;

    /// <summary>The smallest odd number that can divide a composite number, and the smallest size of the buckets of a hash table.</summary>
    private const int FirstOddDivisor = 3;

    /// <summary>The distance between two odd numbers.</summary>
    private const int OddStep = 2;

    /// <summary>The number of members of an exception that are null before the stack trace index: data, inner exception, help link and both stack traces.</summary>
    private const int LeadingNullMembers = 5;

    /// <summary>The first id of a string that is written inside a collection.</summary>
    private const int FirstElementId = 4;

    /// <summary>The name of the core library that the types of the format are bound to.</summary>
    private const string CoreLibrary = "mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";

    /// <summary>The name of the library of the drawing primitives.</summary>
    private const string DrawingLibrary = "System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a";

    /// <summary>The name of the member that holds the value of a primitive.</summary>
    private const string ValueMember = "m_value";

    /// <summary>The name of the class of a hash table.</summary>
    private const string HashtableClass = "System.Collections.Hashtable";

    /// <summary>The name of the class of the exception that carries the reason a value could not be serialized.</summary>
    private const string NotSupportedClass = "System.NotSupportedException";

    /// <summary>The primitive types of the format by the types that are written as such.</summary>
    private static readonly Dictionary<Type, NrbfPrimitiveType> Primitives = new()
    {
        [typeof(bool)] = NrbfPrimitiveType.Boolean,
        [typeof(byte)] = NrbfPrimitiveType.Byte,
        [typeof(char)] = NrbfPrimitiveType.Char,
        [typeof(decimal)] = NrbfPrimitiveType.Decimal,
        [typeof(double)] = NrbfPrimitiveType.Double,
        [typeof(short)] = NrbfPrimitiveType.Int16,
        [typeof(int)] = NrbfPrimitiveType.Int32,
        [typeof(long)] = NrbfPrimitiveType.Int64,
        [typeof(sbyte)] = NrbfPrimitiveType.SByte,
        [typeof(float)] = NrbfPrimitiveType.Single,
        [typeof(TimeSpan)] = NrbfPrimitiveType.TimeSpan,
        [typeof(DateTime)] = NrbfPrimitiveType.DateTime,
        [typeof(ushort)] = NrbfPrimitiveType.UInt16,
        [typeof(uint)] = NrbfPrimitiveType.UInt32,
        [typeof(ulong)] = NrbfPrimitiveType.UInt64,
    };

    /// <summary>The writers of the arrays of primitives by array type.</summary>
    private static readonly Dictionary<Type, Action<NrbfRecordWriter, Array>> ArrayWriters = new()
    {
        [typeof(bool[])] = static (writer, array) => WriteArray(writer, (bool[])array, NrbfPrimitiveType.Boolean),
        [typeof(byte[])] = static (writer, array) => WriteArray(writer, (byte[])array, NrbfPrimitiveType.Byte),
        [typeof(char[])] = static (writer, array) => WriteArray(writer, (char[])array, NrbfPrimitiveType.Char),
        [typeof(decimal[])] = static (writer, array) => WriteArray(writer, (decimal[])array, NrbfPrimitiveType.Decimal),
        [typeof(double[])] = static (writer, array) => WriteArray(writer, (double[])array, NrbfPrimitiveType.Double),
        [typeof(short[])] = static (writer, array) => WriteArray(writer, (short[])array, NrbfPrimitiveType.Int16),
        [typeof(int[])] = static (writer, array) => WriteArray(writer, (int[])array, NrbfPrimitiveType.Int32),
        [typeof(long[])] = static (writer, array) => WriteArray(writer, (long[])array, NrbfPrimitiveType.Int64),
        [typeof(sbyte[])] = static (writer, array) => WriteArray(writer, (sbyte[])array, NrbfPrimitiveType.SByte),
        [typeof(float[])] = static (writer, array) => WriteArray(writer, (float[])array, NrbfPrimitiveType.Single),
        [typeof(TimeSpan[])] = static (writer, array) => WriteArray(writer, (TimeSpan[])array, NrbfPrimitiveType.TimeSpan),
        [typeof(DateTime[])] = static (writer, array) => WriteArray(writer, (DateTime[])array, NrbfPrimitiveType.DateTime),
        [typeof(ushort[])] = static (writer, array) => WriteArray(writer, (ushort[])array, NrbfPrimitiveType.UInt16),
        [typeof(uint[])] = static (writer, array) => WriteArray(writer, (uint[])array, NrbfPrimitiveType.UInt32),
        [typeof(ulong[])] = static (writer, array) => WriteArray(writer, (ulong[])array, NrbfPrimitiveType.UInt64),
        [typeof(string[])] = static (writer, array) => WriteStrings(writer, (string?[])array),
    };

    /// <summary>The writers of the lists of primitives by list type.</summary>
    private static readonly Dictionary<Type, Action<NrbfRecordWriter, IList>> ListWriters = new()
    {
        [typeof(List<bool>)] = static (writer, list) => WriteList(writer, (List<bool>)list, NrbfPrimitiveType.Boolean),
        [typeof(List<byte>)] = static (writer, list) => WriteList(writer, (List<byte>)list, NrbfPrimitiveType.Byte),
        [typeof(List<char>)] = static (writer, list) => WriteList(writer, (List<char>)list, NrbfPrimitiveType.Char),
        [typeof(List<decimal>)] = static (writer, list) => WriteList(writer, (List<decimal>)list, NrbfPrimitiveType.Decimal),
        [typeof(List<double>)] = static (writer, list) => WriteList(writer, (List<double>)list, NrbfPrimitiveType.Double),
        [typeof(List<short>)] = static (writer, list) => WriteList(writer, (List<short>)list, NrbfPrimitiveType.Int16),
        [typeof(List<int>)] = static (writer, list) => WriteList(writer, (List<int>)list, NrbfPrimitiveType.Int32),
        [typeof(List<long>)] = static (writer, list) => WriteList(writer, (List<long>)list, NrbfPrimitiveType.Int64),
        [typeof(List<sbyte>)] = static (writer, list) => WriteList(writer, (List<sbyte>)list, NrbfPrimitiveType.SByte),
        [typeof(List<float>)] = static (writer, list) => WriteList(writer, (List<float>)list, NrbfPrimitiveType.Single),
        [typeof(List<TimeSpan>)] = static (writer, list) => WriteList(writer, (List<TimeSpan>)list, NrbfPrimitiveType.TimeSpan),
        [typeof(List<DateTime>)] = static (writer, list) => WriteList(writer, (List<DateTime>)list, NrbfPrimitiveType.DateTime),
        [typeof(List<ushort>)] = static (writer, list) => WriteList(writer, (List<ushort>)list, NrbfPrimitiveType.UInt16),
        [typeof(List<uint>)] = static (writer, list) => WriteList(writer, (List<uint>)list, NrbfPrimitiveType.UInt32),
        [typeof(List<ulong>)] = static (writer, list) => WriteList(writer, (List<ulong>)list, NrbfPrimitiveType.UInt64),
        [typeof(List<string>)] = static (writer, list) => WriteStringList(writer, (List<string>)list),
    };

    /// <summary>The names of the members of a list.</summary>
    private static readonly string[] ListMembers = ["_items", "_size", "_version"];

    /// <summary>The names of the members of a hash table.</summary>
    private static readonly string[] HashtableMembers = ["LoadFactor", "Version", "Comparer", "HashCodeProvider", "HashSize", "Keys", "Values"];

    /// <summary>The names of the members of an exception.</summary>
    private static readonly string[] ExceptionMembers =
    [
        "ClassName", "Message", "Data", "InnerException", "HelpURL", "StackTraceString", "RemoteStackTraceString", "RemoteStackIndex", "ExceptionMethod", "HResult", "Source",
        "WatsonBuckets",
    ];

    /// <summary>The names of the members of a decimal number.</summary>
    private static readonly string[] DecimalMembers = ["flags", "hi", "lo", "mid"];

    /// <summary>The names of the members of a date and time.</summary>
    private static readonly string[] DateTimeMembers = ["ticks", "dateData"];

    /// <summary>The names of the members of a point or size.</summary>
    private static readonly string[] PointMembers = ["x", "y"];

    /// <summary>The names of the members of a size.</summary>
    private static readonly string[] SizeMembers = ["width", "height"];

    /// <summary>The names of the members of a rectangle.</summary>
    private static readonly string[] RectangleMembers = ["x", "y", "width", "height"];

    /// <summary>The member names of a color.</summary>
    private static readonly string[] ColorMembers = ["name", "value", "knownColor", "state"];

    /// <summary>The names of the members of JSON data.</summary>
    private static readonly string[] JsonMembers = ["<JsonBytes>k__BackingField", "<InnerTypeAssemblyQualifiedName>k__BackingField"];

    /// <summary>The name of the member of a time span and of a native integer.</summary>
    private static readonly string[] TicksMember = ["_ticks"];

    /// <summary>The name of the member of a native integer.</summary>
    private static readonly string[] NativeMember = ["value"];

    /// <summary>The name of the member of a primitive.</summary>
    private static readonly string[] PrimitiveMember = [ValueMember];

    /// <summary>Writes an object in the binary format.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object is of a supported type; otherwise nothing is left in the stream.</returns>
    internal static bool TryWriteObject(Stream stream, object value)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(value);
        var position = stream.Position;
        var success = false;
        try
        {
            using NrbfRecordWriter writer = new(stream);
            success = TryWriteFramework(writer, value) || TryWriteJson(writer, value) || TryWriteDrawing(writer, value);
        }
        catch (Exception exception) when (exception is ArgumentException or SerializationException or InvalidCastException or InvalidOperationException or OverflowException)
        {
            success = false;
        }

        if (!success)
        {
            stream.Position = position;
            stream.SetLength(position);
        }

        return success;
    }

    /// <summary>Gets the primitive type of the format that a type is written as.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The primitive type, or <see cref="NrbfPrimitiveType.None"/> when the type is not a primitive of the format.</returns>
    internal static NrbfPrimitiveType PrimitiveOf(Type type) => Primitives.TryGetValue(type, out var primitive) ? primitive : NrbfPrimitiveType.None;

    /// <summary>Gets the name of the class of a list of an element type.</summary>
    /// <param name="elementName">The full name of the element type.</param>
    /// <returns>The name of the closed generic class.</returns>
    private static string ListClass(string elementName) => $"System.Collections.Generic.List`1[[{elementName}, {CoreLibrary}]]";

    /// <summary>Writes an object of the core library.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object was written.</returns>
    private static bool TryWriteFramework(NrbfRecordWriter writer, object value)
    {
        var type = value.GetType();
        if (value is string text)
        {
            writer.WriteString(RootId, text);
            return true;
        }

        if (ArrayWriters.TryGetValue(type, out var writeArray))
        {
            return InvokeArray(writeArray, writer, (Array)value);
        }

        return ListWriters.TryGetValue(type, out var writeList)
            ? InvokeList(writeList, writer, (IList)value)
            : TryWritePrimitiveOrStructure(writer, value, type) || TryWriteCollection(writer, value);
    }

    /// <summary>Writes an array with its writer.</summary>
    /// <param name="write">The writer of the array type.</param>
    /// <param name="writer">The record writer.</param>
    /// <param name="array">The array.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool InvokeArray(Action<NrbfRecordWriter, Array> write, NrbfRecordWriter writer, Array array)
    {
        write(writer, array);
        return true;
    }

    /// <summary>Writes a list with its writer.</summary>
    /// <param name="write">The writer of the list type.</param>
    /// <param name="writer">The record writer.</param>
    /// <param name="list">The list.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool InvokeList(Action<NrbfRecordWriter, IList> write, NrbfRecordWriter writer, IList list)
    {
        write(writer, list);
        return true;
    }

    /// <summary>Writes a primitive, a decimal, a date and time, a time span, a native integer or a floating point drawing structure.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <param name="type">The type of the object.</param>
    /// <returns><see langword="true"/> when the object was written.</returns>
    private static bool TryWritePrimitiveOrStructure(NrbfRecordWriter writer, object value, Type type)
    {
        var int64 = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int64);
        if (value is decimal number)
        {
            WriteDecimal(writer, number);
        }
        else if (value is DateTime date)
        {
            writer.WriteSystemClass(RootId, typeof(DateTime).FullName!, DateTimeMembers, [int64, NrbfMemberType.OfPrimitive(NrbfPrimitiveType.UInt64)]);
            writer.Writer.Write(date.Ticks);
            writer.Writer.Write((ulong)NrbfRecordWriter.DateTimeData(date));
        }
        else if (value is TimeSpan span)
        {
            writer.WriteSystemClass(RootId, typeof(TimeSpan).FullName!, TicksMember, [int64]);
            writer.Writer.Write(span.Ticks);
        }
        else if (value is nint signed)
        {
            writer.WriteSystemClass(RootId, typeof(nint).FullName!, NativeMember, [int64]);
            writer.Writer.Write((long)signed);
        }
        else if (value is nuint unsigned)
        {
            writer.WriteSystemClass(RootId, typeof(nuint).FullName!, NativeMember, [NrbfMemberType.OfPrimitive(NrbfPrimitiveType.UInt64)]);
            writer.Writer.Write((ulong)unsigned);
        }
        else
        {
            return TryWritePrimitive(writer, value, type) || TryWriteFloatingDrawing(writer, value);
        }

        return true;
    }

    /// <summary>Writes a primitive as the class that wraps it.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The primitive.</param>
    /// <param name="type">The type of the primitive.</param>
    /// <returns><see langword="true"/> when the value is a primitive.</returns>
    private static bool TryWritePrimitive(NrbfRecordWriter writer, object value, Type type)
    {
        var primitive = PrimitiveOf(type);
        if (primitive == NrbfPrimitiveType.None)
        {
            return false;
        }

        writer.WriteSystemClass(RootId, type.FullName!, PrimitiveMember, [NrbfMemberType.OfPrimitive(primitive)]);
        writer.WritePrimitive(primitive, value);
        return true;
    }

    /// <summary>Writes a decimal number as the class that wraps its parts.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The number.</param>
    private static void WriteDecimal(NrbfRecordWriter writer, decimal value)
    {
        Span<int> parts = stackalloc int[4];
        _ = decimal.TryGetBits(value, parts, out _);
        var int32 = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32);
        writer.WriteSystemClass(RootId, typeof(decimal).FullName!, DecimalMembers, [int32, int32, int32, int32]);
        writer.Writer.Write(parts[3]);
        writer.Writer.Write(parts[2]);
        writer.Writer.Write(parts[0]);
        writer.Writer.Write(parts[1]);
    }

    /// <summary>Writes a hash table, an array list or an exception.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object was written.</returns>
    private static bool TryWriteCollection(NrbfRecordWriter writer, object value)
    {
        if (value is Hashtable table)
        {
            WriteHashtable(writer, table);
        }
        else if (value is ArrayList list)
        {
            WriteArrayList(writer, list);
        }
        else if (value is NotSupportedException exception)
        {
            WriteException(writer, exception);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Writes an array of primitives.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="writer">The record writer.</param>
    /// <param name="array">The array.</param>
    /// <param name="primitive">The primitive type of the elements.</param>
    private static void WriteArray<T>(NrbfRecordWriter writer, T[] array, NrbfPrimitiveType primitive)
        where T : unmanaged
    {
        writer.WritePrimitiveArrayHeader(RootId, array.Length, primitive);
        writer.WriteValues(array);
    }

    /// <summary>Writes an array of strings.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="array">The array.</param>
    private static void WriteStrings(NrbfRecordWriter writer, string?[] array)
    {
        writer.WriteStringArrayHeader(RootId, array.Length);
        WriteStringElements(writer, array, FirstElementId - 1);
    }

    /// <summary>Writes the string records of the elements of an array of strings.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="elements">The elements.</param>
    /// <param name="firstId">The id before the id of the first string.</param>
    private static void WriteStringElements(NrbfRecordWriter writer, IReadOnlyList<string?> elements, int firstId)
    {
        var id = firstId;
        for (var index = 0; index < elements.Count; index++)
        {
            if (elements[index] is { } text)
            {
                id++;
                writer.WriteString(id, text);
            }
            else
            {
                writer.WriteNull();
            }
        }
    }

    /// <summary>Writes a list of primitives.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="writer">The record writer.</param>
    /// <param name="list">The list.</param>
    /// <param name="primitive">The primitive type of the elements.</param>
    private static void WriteList<T>(NrbfRecordWriter writer, List<T> list, NrbfPrimitiveType primitive)
        where T : unmanaged
    {
        writer.WriteSystemClass(
            RootId,
            ListClass(typeof(T).FullName!),
            ListMembers,
            [NrbfMemberType.OfPrimitiveArray(primitive), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32)]);
        writer.WriteReference(ItemsId);
        writer.Writer.Write(list.Count);
        writer.Writer.Write(0);
        writer.WritePrimitiveArrayHeader(ItemsId, list.Count, primitive);
        writer.WriteValues(CollectionsMarshal.AsSpan(list));
    }

    /// <summary>Writes a list of strings.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="list">The list.</param>
    private static void WriteStringList(NrbfRecordWriter writer, List<string> list)
    {
        writer.WriteSystemClass(
            RootId,
            ListClass(typeof(string).FullName!),
            ListMembers,
            [NrbfMemberType.OfStringArray(), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32)]);
        writer.WriteReference(ItemsId);
        writer.Writer.Write(list.Count);
        writer.Writer.Write(0);
        writer.WriteStringArrayHeader(ItemsId, list.Count);
        WriteStringElements(writer, list, ItemsId);
    }

    /// <summary>Writes an array list whose items are primitives, strings or null.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="list">The array list.</param>
    private static void WriteArrayList(NrbfRecordWriter writer, ArrayList list)
    {
        writer.WriteSystemClass(
            RootId,
            typeof(ArrayList).FullName!,
            ListMembers,
            [NrbfMemberType.OfObjectArray(), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32)]);
        writer.WriteReference(ItemsId);
        writer.Writer.Write(list.Count);
        writer.Writer.Write(0);
        writer.WriteObjectArrayHeader(ItemsId, list.Count);
        var id = ItemsId;
        for (var index = 0; index < list.Count; index++)
        {
            WriteElement(writer, list[index], ref id);
        }
    }

    /// <summary>Writes a hash table whose keys are primitives or strings and whose values are primitives, strings or null.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="table">The hash table.</param>
    private static void WriteHashtable(NrbfRecordWriter writer, Hashtable table)
    {
        var count = table.Count;
        var keys = new object?[count];
        var values = new object?[count];
        var slot = 0;
        foreach (DictionaryEntry entry in table)
        {
            keys[slot] = entry.Key;
            values[slot] = entry.Value;
            slot++;
        }

        writer.WriteSystemClass(
            RootId,
            HashtableClass,
            HashtableMembers,
            [
                NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Single),
                NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32),
                NrbfMemberType.OfSystemClass("System.Collections.IComparer"),
                NrbfMemberType.OfSystemClass("System.Collections.IHashCodeProvider"),
                NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32),
                NrbfMemberType.OfObjectArray(),
                NrbfMemberType.OfObjectArray(),
            ]);
        writer.Writer.Write(DefaultLoadFactor);
        writer.Writer.Write(count);
        writer.WriteNull();
        writer.WriteNull();
        writer.Writer.Write(HashSize(count));
        writer.WriteReference(ItemsId);
        writer.WriteReference(ValuesId);
        var id = ValuesId;
        writer.WriteObjectArrayHeader(ItemsId, count);
        for (var index = 0; index < count; index++)
        {
            WriteElement(writer, keys[index], ref id);
        }

        writer.WriteObjectArrayHeader(ValuesId, count);
        for (var index = 0; index < count; index++)
        {
            WriteElement(writer, values[index], ref id);
        }
    }

    /// <summary>Gets the size of the bucket array that a hash table of a number of entries needs.</summary>
    /// <param name="count">The number of entries.</param>
    /// <returns>A prime number of at least the entries.</returns>
    private static int HashSize(int count)
    {
        var candidate = Math.Max(count, FirstOddDivisor) | 1;
        while (!IsPrime(candidate))
        {
            candidate += OddStep;
        }

        return candidate;
    }

    /// <summary>Gets whether an odd number is prime.</summary>
    /// <param name="number">The number.</param>
    /// <returns><see langword="true"/> when no odd number up to its root divides it.</returns>
    private static bool IsPrime(int number)
    {
        for (var divisor = FirstOddDivisor; divisor * divisor <= number; divisor += OddStep)
        {
            if (number % divisor == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes one element of an array of objects.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="element">The element, which is null, a string or a primitive.</param>
    /// <param name="id">The last id that was used for a string, which is advanced for each string.</param>
    private static void WriteElement(NrbfRecordWriter writer, object? element, ref int id)
    {
        if (element is null)
        {
            writer.WriteNull();
        }
        else if (element is string text)
        {
            id++;
            writer.WriteString(id, text);
        }
        else
        {
            var primitive = PrimitiveOf(element.GetType());
            if (primitive == NrbfPrimitiveType.None)
            {
                throw new ArgumentException("The element is not a primitive.", nameof(element));
            }

            writer.WriteTypedPrimitive(primitive, element);
        }
    }

    /// <summary>Writes an exception as its message only, so that no code is run when it is read.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="exception">The exception.</param>
    private static void WriteException(NrbfRecordWriter writer, NotSupportedException exception)
    {
        var text = NrbfMemberType.OfString();
        var integer = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32);
        writer.WriteSystemClass(
            RootId,
            NotSupportedClass,
            ExceptionMembers,
            [
                text,
                text,
                NrbfMemberType.OfSystemClass("System.Collections.IDictionary"),
                NrbfMemberType.OfSystemClass("System.Exception"),
                text,
                text,
                text,
                integer,
                text,
                integer,
                text,
                NrbfMemberType.OfPrimitiveArray(NrbfPrimitiveType.Byte),
            ]);
        writer.WriteString(ItemsId, NotSupportedClass);
        writer.WriteString(ValuesId, exception.Message);
        for (var index = 0; index < LeadingNullMembers; index++)
        {
            writer.WriteNull();
        }

        writer.Writer.Write(0);
        writer.WriteNull();
        writer.Writer.Write(exception.HResult);
        writer.WriteNull();
        writer.WriteNull();
    }

    /// <summary>Writes the single precision drawing structures.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object was written.</returns>
    private static bool TryWriteFloatingDrawing(NrbfRecordWriter writer, object value)
    {
        var single = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Single);
        if (value is PointF point)
        {
            WriteDrawing(writer, typeof(PointF), PointMembers, [single, single]);
            writer.Writer.Write(point.X);
            writer.Writer.Write(point.Y);
        }
        else if (value is RectangleF rectangle)
        {
            WriteDrawing(writer, typeof(RectangleF), RectangleMembers, [single, single, single, single]);
            writer.Writer.Write(rectangle.X);
            writer.Writer.Write(rectangle.Y);
            writer.Writer.Write(rectangle.Width);
            writer.Writer.Write(rectangle.Height);
        }
        else if (value is Color color)
        {
            WriteColor(writer, color);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Writes the integer drawing structures, <see cref="SizeF"/> and <see cref="Color"/>.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object was written.</returns>
    private static bool TryWriteDrawing(NrbfRecordWriter writer, object value)
    {
        var integer = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int32);
        var single = NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Single);
        if (value is DrawingPoint point)
        {
            WriteDrawing(writer, typeof(DrawingPoint), PointMembers, [integer, integer]);
            writer.Writer.Write(point.X);
            writer.Writer.Write(point.Y);
        }
        else if (value is DrawingSize size)
        {
            WriteDrawing(writer, typeof(DrawingSize), SizeMembers, [integer, integer]);
            writer.Writer.Write(size.Width);
            writer.Writer.Write(size.Height);
        }
        else if (value is SizeF sizeF)
        {
            WriteDrawing(writer, typeof(SizeF), SizeMembers, [single, single]);
            writer.Writer.Write(sizeF.Width);
            writer.Writer.Write(sizeF.Height);
        }
        else if (value is Rectangle rectangle)
        {
            WriteDrawing(writer, typeof(Rectangle), RectangleMembers, [integer, integer, integer, integer]);
            writer.Writer.Write(rectangle.X);
            writer.Writer.Write(rectangle.Y);
            writer.Writer.Write(rectangle.Width);
            writer.Writer.Write(rectangle.Height);
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Writes a color with its private state, as the drawing library serializes it.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="color">The color.</param>
    private static void WriteColor(NrbfRecordWriter writer, Color color)
    {
        WriteDrawing(
            writer,
            typeof(Color),
            ColorMembers,
            [NrbfMemberType.OfString(), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int64), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int16), NrbfMemberType.OfPrimitive(NrbfPrimitiveType.Int16)]);
        var name = ColorFields.Name(ref color);
        if (name is null)
        {
            writer.WriteNull();
        }
        else
        {
            writer.WriteString(LibraryId, name);
        }

        writer.Writer.Write(ColorFields.Value(ref color));
        writer.Writer.Write(ColorFields.KnownColor(ref color));
        writer.Writer.Write(ColorFields.State(ref color));
    }

    /// <summary>Writes the library and the class header of a drawing structure.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="type">The structure.</param>
    /// <param name="members">The member names.</param>
    /// <param name="types">The member types.</param>
    private static void WriteDrawing(NrbfRecordWriter writer, Type type, string[] members, NrbfMemberType[] types)
    {
        writer.WriteLibrary(LibraryId, DrawingLibrary);
        writer.WriteClass(RootId, type.FullName!, members, types, LibraryId);
    }

    /// <summary>Writes JSON data as a class of a library that only this format knows, so that apps without the type can still read the JSON.</summary>
    /// <param name="writer">The record writer.</param>
    /// <param name="value">The object.</param>
    /// <returns><see langword="true"/> when the object is JSON data.</returns>
    private static bool TryWriteJson(NrbfRecordWriter writer, object value)
    {
        if (value is not IJsonData json)
        {
            return false;
        }

        writer.WriteLibrary(LibraryId, IJsonData.CustomAssemblyName);
        writer.WriteClass(
            RootId,
            "System.Private.Windows.JsonData",
            JsonMembers,
            [NrbfMemberType.OfPrimitiveArray(NrbfPrimitiveType.Byte), NrbfMemberType.OfString()],
            LibraryId);
        writer.WriteReference(JsonBytesId);
        writer.WriteString(JsonTypeNameId, json.InnerTypeAssemblyQualifiedName);
        writer.WritePrimitiveArrayHeader(JsonBytesId, json.JsonBytes.Length, NrbfPrimitiveType.Byte);
        writer.WriteValues(json.JsonBytes);
        return true;
    }
}
