// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace System.Windows.Nrbf;

/// <summary>Writes the records of the .NET remoting binary format (MS-NRBF) that <c>BinaryFormatter</c> produced, as the clipboard and drag and drop formats of WPF carry them.</summary>
internal sealed class NrbfRecordWriter : IDisposable
{
    /// <summary>The object id of the root of the stream.</summary>
    private const int HeaderRootId = 1;

    /// <summary>The header id of a stream without header objects.</summary>
    private const int HeaderNoId = -1;

    /// <summary>The major version of the format.</summary>
    private const int MajorVersion = 1;

    /// <summary>The number of bits that hold the kind of a date and time.</summary>
    private const int DateKindShift = 62;

    /// <summary>The writers of the primitive types, which write the value of the type without its type.</summary>
    private static readonly Dictionary<NrbfPrimitiveType, Action<BinaryWriter, object>> PrimitiveWriters = new()
    {
        [NrbfPrimitiveType.Boolean] = static (writer, value) => writer.Write((bool)value),
        [NrbfPrimitiveType.Byte] = static (writer, value) => writer.Write((byte)value),
        [NrbfPrimitiveType.Char] = static (writer, value) => writer.Write((char)value),
        [NrbfPrimitiveType.Decimal] = static (writer, value) => writer.Write(((decimal)value).ToString(CultureInfo.InvariantCulture)),
        [NrbfPrimitiveType.Double] = static (writer, value) => writer.Write((double)value),
        [NrbfPrimitiveType.Int16] = static (writer, value) => writer.Write((short)value),
        [NrbfPrimitiveType.Int32] = static (writer, value) => writer.Write((int)value),
        [NrbfPrimitiveType.Int64] = static (writer, value) => writer.Write((long)value),
        [NrbfPrimitiveType.SByte] = static (writer, value) => writer.Write((sbyte)value),
        [NrbfPrimitiveType.Single] = static (writer, value) => writer.Write((float)value),
        [NrbfPrimitiveType.TimeSpan] = static (writer, value) => writer.Write(((TimeSpan)value).Ticks),
        [NrbfPrimitiveType.DateTime] = static (writer, value) => writer.Write(DateTimeData((DateTime)value)),
        [NrbfPrimitiveType.UInt16] = static (writer, value) => writer.Write((ushort)value),
        [NrbfPrimitiveType.UInt32] = static (writer, value) => writer.Write((uint)value),
        [NrbfPrimitiveType.UInt64] = static (writer, value) => writer.Write((ulong)value),
    };

    /// <summary>The binary writer over the stream.</summary>
    private readonly BinaryWriter _writer;

    /// <summary>Initializes a new instance of the <see cref="NrbfRecordWriter"/> class and writes the header record.</summary>
    /// <param name="stream">The stream to write to, which stays open.</param>
    internal NrbfRecordWriter(Stream stream)
    {
        _writer = new(stream, new UTF8Encoding(false), leaveOpen: true);
        _writer.Write((byte)NrbfRecordType.SerializedStreamHeader);
        _writer.Write(HeaderRootId);
        _writer.Write(HeaderNoId);
        _writer.Write(MajorVersion);
        _writer.Write(0);
    }

    /// <summary>Gets the binary writer for the values of a record.</summary>
    internal BinaryWriter Writer => _writer;

    /// <summary>Writes the end record and flushes the stream.</summary>
    public void Dispose()
    {
        _writer.Write((byte)NrbfRecordType.MessageEnd);
        _writer.Dispose();
    }

    /// <summary>Gets the representation of a date and time in the format: the ticks and the kind in the two highest bits.</summary>
    /// <param name="value">The date and time.</param>
    /// <returns>The 64 bit value.</returns>
    internal static long DateTimeData(DateTime value) => value.Ticks | ((long)value.Kind << DateKindShift);

    /// <summary>Writes a library record.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="name">The assembly name.</param>
    internal void WriteLibrary(int libraryId, string name)
    {
        _writer.Write((byte)NrbfRecordType.BinaryLibrary);
        _writer.Write(libraryId);
        _writer.Write(name);
    }

    /// <summary>Writes the header of a class of the core library, which the values of its members follow.</summary>
    /// <param name="objectId">The id of the object.</param>
    /// <param name="className">The name of the class.</param>
    /// <param name="memberNames">The names of the members.</param>
    /// <param name="types">The types of the members.</param>
    internal void WriteSystemClass(int objectId, string className, string[] memberNames, NrbfMemberType[] types)
    {
        _writer.Write((byte)NrbfRecordType.SystemClassWithMembersAndTypes);
        WriteClassInfo(objectId, className, memberNames);
        WriteMemberTypes(types);
    }

    /// <summary>Writes the header of a class of a library, which the values of its members follow.</summary>
    /// <param name="objectId">The id of the object.</param>
    /// <param name="className">The name of the class.</param>
    /// <param name="memberNames">The names of the members.</param>
    /// <param name="types">The types of the members.</param>
    /// <param name="libraryId">The id of the library record.</param>
    internal void WriteClass(int objectId, string className, string[] memberNames, NrbfMemberType[] types, int libraryId)
    {
        _writer.Write((byte)NrbfRecordType.ClassWithMembersAndTypes);
        WriteClassInfo(objectId, className, memberNames);
        WriteMemberTypes(types);
        _writer.Write(libraryId);
    }

    /// <summary>Writes a string record.</summary>
    /// <param name="objectId">The id of the string.</param>
    /// <param name="value">The text.</param>
    internal void WriteString(int objectId, string value)
    {
        _writer.Write((byte)NrbfRecordType.BinaryObjectString);
        _writer.Write(objectId);
        _writer.Write(value);
    }

    /// <summary>Writes a reference to an object that is written elsewhere.</summary>
    /// <param name="objectId">The id of the object.</param>
    internal void WriteReference(int objectId)
    {
        _writer.Write((byte)NrbfRecordType.MemberReference);
        _writer.Write(objectId);
    }

    /// <summary>Writes a null record.</summary>
    internal void WriteNull() => _writer.Write((byte)NrbfRecordType.ObjectNull);

    /// <summary>Writes a primitive value with its type, as an element of an array of objects.</summary>
    /// <param name="type">The primitive type.</param>
    /// <param name="value">The value, which has the type.</param>
    internal void WriteTypedPrimitive(NrbfPrimitiveType type, object value)
    {
        _writer.Write((byte)NrbfRecordType.MemberPrimitiveTyped);
        _writer.Write((byte)type);
        WritePrimitive(type, value);
    }

    /// <summary>Writes the header of an array of primitives, which the values follow.</summary>
    /// <param name="objectId">The id of the array.</param>
    /// <param name="length">The number of elements.</param>
    /// <param name="type">The primitive type of the elements.</param>
    internal void WritePrimitiveArrayHeader(int objectId, int length, NrbfPrimitiveType type)
    {
        _writer.Write((byte)NrbfRecordType.ArraySinglePrimitive);
        _writer.Write(objectId);
        _writer.Write(length);
        _writer.Write((byte)type);
    }

    /// <summary>Writes the header of an array of strings, which the records of the elements follow.</summary>
    /// <param name="objectId">The id of the array.</param>
    /// <param name="length">The number of elements.</param>
    internal void WriteStringArrayHeader(int objectId, int length)
    {
        _writer.Write((byte)NrbfRecordType.ArraySingleString);
        _writer.Write(objectId);
        _writer.Write(length);
    }

    /// <summary>Writes the header of an array of objects, which the records of the elements follow.</summary>
    /// <param name="objectId">The id of the array.</param>
    /// <param name="length">The number of elements.</param>
    internal void WriteObjectArrayHeader(int objectId, int length)
    {
        _writer.Write((byte)NrbfRecordType.ArraySingleObject);
        _writer.Write(objectId);
        _writer.Write(length);
    }

    /// <summary>Writes the values of an array of primitives.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="values">The values.</param>
    internal void WriteValues<T>(ReadOnlySpan<T> values)
        where T : unmanaged
    {
        if (BitConverter.IsLittleEndian && IsBlittable<T>())
        {
            _writer.Write(MemoryMarshal.AsBytes(values));
            return;
        }

        for (var index = 0; index < values.Length; index++)
        {
            WriteBoxed(values[index]);
        }
    }

    /// <summary>Writes one primitive value without its type.</summary>
    /// <param name="type">The primitive type.</param>
    /// <param name="value">The value, which has the type.</param>
    internal void WritePrimitive(NrbfPrimitiveType type, object value)
    {
        if (!PrimitiveWriters.TryGetValue(type, out var write))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        write(_writer, value);
    }

    /// <summary>Gets whether the in-memory layout of an element type is the layout of the format.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <returns><see langword="true"/> when the values can be copied as they are.</returns>
    private static bool IsBlittable<T>()
        where T : unmanaged =>
        typeof(T) != typeof(char) && typeof(T) != typeof(decimal) && typeof(T) != typeof(DateTime);

    /// <summary>Writes one element of an array that cannot be copied as it is.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="value">The element.</param>
    private void WriteBoxed<T>(T value)
        where T : unmanaged
    {
        if (typeof(T) == typeof(char))
        {
            _writer.Write((char)(object)value);
        }
        else if (typeof(T) == typeof(decimal))
        {
            _writer.Write(((decimal)(object)value).ToString(CultureInfo.InvariantCulture));
        }
        else if (typeof(T) == typeof(DateTime))
        {
            _writer.Write(DateTimeData((DateTime)(object)value));
        }
    }

    /// <summary>Writes the identity of a class.</summary>
    /// <param name="objectId">The id of the object.</param>
    /// <param name="className">The name of the class.</param>
    /// <param name="memberNames">The names of the members.</param>
    private void WriteClassInfo(int objectId, string className, string[] memberNames)
    {
        _writer.Write(objectId);
        _writer.Write(className);
        _writer.Write(memberNames.Length);
        for (var index = 0; index < memberNames.Length; index++)
        {
            _writer.Write(memberNames[index]);
        }
    }

    /// <summary>Writes the types of the members of a class.</summary>
    /// <param name="types">The types of the members.</param>
    private void WriteMemberTypes(NrbfMemberType[] types)
    {
        for (var index = 0; index < types.Length; index++)
        {
            _writer.Write((byte)types[index].Type);
        }

        for (var index = 0; index < types.Length; index++)
        {
            var type = types[index];
            if (type.Type is NrbfBinaryType.Primitive or NrbfBinaryType.PrimitiveArray)
            {
                _writer.Write((byte)type.Primitive);
            }
            else if (type.Type == NrbfBinaryType.SystemClass)
            {
                _writer.Write(type.ClassName ?? string.Empty);
            }
        }
    }
}
