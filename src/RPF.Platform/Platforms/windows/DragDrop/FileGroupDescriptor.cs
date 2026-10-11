// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace RPF.Platform.Windows;

/// <summary>Builds and reads the <c>FileGroupDescriptorW</c> format: a count followed by <c>FILEDESCRIPTORW</c> entries, as the shell reads it for virtual files.</summary>
internal static class FileGroupDescriptor
{
    /// <summary>The bytes of the count at the start of the structure.</summary>
    internal const int HeaderSize = 4;

    /// <summary>The bytes of one <c>FILEDESCRIPTORW</c>.</summary>
    internal const int DescriptorSize = 592;

    /// <summary>The number of UTF-16 characters of a file name, including the terminator.</summary>
    internal const int NameCharacters = 260;

    /// <summary>The <c>FD_ATTRIBUTES</c> flag: the file attributes are valid.</summary>
    internal const uint FlagAttributes = 0x00000004;

    /// <summary>The <c>FD_WRITESTIME</c> flag: the last write time is valid.</summary>
    internal const uint FlagWriteTime = 0x00000020;

    /// <summary>The <c>FD_FILESIZE</c> flag: the size is valid.</summary>
    internal const uint FlagFileSize = 0x00000040;

    /// <summary>The <c>FD_PROGRESSUI</c> flag: the shell shows progress while the contents are read.</summary>
    internal const uint FlagProgress = 0x00004000;

    /// <summary>The offset of the flags in a descriptor.</summary>
    private const int FlagsOffset = 0;

    /// <summary>The offset of the file attributes in a descriptor.</summary>
    private const int AttributesOffset = 36;

    /// <summary>The offset of the last write time in a descriptor.</summary>
    private const int WriteTimeOffset = 56;

    /// <summary>The offset of the high half of the size in a descriptor.</summary>
    private const int SizeHighOffset = 64;

    /// <summary>The offset of the low half of the size in a descriptor.</summary>
    private const int SizeLowOffset = 68;

    /// <summary>The offset of the name in a descriptor.</summary>
    private const int NameOffset = 72;

    /// <summary>The number of bits of a half of the size.</summary>
    private const int HalfBits = 32;

    /// <summary>Builds the format for a list of files; the shell asks for the contents of each by index.</summary>
    /// <param name="files">The files.</param>
    /// <returns>The bytes of the structure.</returns>
    internal static byte[] Build(IReadOnlyList<FileDescriptor> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var result = new byte[HeaderSize + (files.Count * DescriptorSize)];
        BinaryPrimitives.WriteUInt32LittleEndian(result, (uint)files.Count);
        for (var index = 0; index < files.Count; index++)
        {
            Write(files[index], result.AsSpan(HeaderSize + (index * DescriptorSize), DescriptorSize));
        }

        return result;
    }

    /// <summary>Gets the number of files that a structure holds, as far as its bytes reach.</summary>
    /// <param name="descriptor">The bytes of the structure.</param>
    /// <returns>The count, limited to the entries that fit in the bytes.</returns>
    internal static int Count(ReadOnlySpan<byte> descriptor)
    {
        if (descriptor.Length < HeaderSize)
        {
            return 0;
        }

        var stated = BinaryPrimitives.ReadUInt32LittleEndian(descriptor);
        var fitting = (descriptor.Length - HeaderSize) / DescriptorSize;
        return (int)Math.Min(stated, (uint)fitting);
    }

    /// <summary>Reads the files of a structure.</summary>
    /// <param name="descriptor">The bytes of the structure.</param>
    /// <returns>The files; empty when the bytes are not a structure.</returns>
    internal static List<FileDescriptor> Read(ReadOnlySpan<byte> descriptor)
    {
        var count = Count(descriptor);
        List<FileDescriptor> files = [with(capacity: count)];
        for (var index = 0; index < count; index++)
        {
            files.Add(ReadOne(descriptor.Slice(HeaderSize + (index * DescriptorSize), DescriptorSize)));
        }

        return files;
    }

    /// <summary>Writes one descriptor.</summary>
    /// <param name="file">The file.</param>
    /// <param name="entry">The bytes of the descriptor, which are zero.</param>
    private static void Write(in FileDescriptor file, Span<byte> entry)
    {
        uint flags = FlagProgress;
        if (file.Attributes is { } attributes)
        {
            flags |= FlagAttributes;
            BinaryPrimitives.WriteUInt32LittleEndian(entry[AttributesOffset..], attributes);
        }

        if (file.LastWriteUtc is { } written)
        {
            flags |= FlagWriteTime;
            BinaryPrimitives.WriteInt64LittleEndian(entry[WriteTimeOffset..], written.ToFileTimeUtc());
        }

        if (file.Length is { } length)
        {
            flags |= FlagFileSize;
            BinaryPrimitives.WriteUInt32LittleEndian(entry[SizeHighOffset..], (uint)((ulong)length >> HalfBits));
            BinaryPrimitives.WriteUInt32LittleEndian(entry[SizeLowOffset..], (uint)length);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(entry[FlagsOffset..], flags);
        var name = file.Name.Length >= NameCharacters ? file.Name[..(NameCharacters - 1)] : file.Name;
        for (var character = 0; character < name.Length; character++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(entry[(NameOffset + (character * sizeof(char)))..], name[character]);
        }
    }

    /// <summary>Reads one descriptor.</summary>
    /// <param name="entry">The bytes of the descriptor.</param>
    /// <returns>The file.</returns>
    private static FileDescriptor ReadOne(ReadOnlySpan<byte> entry)
    {
        var flags = BinaryPrimitives.ReadUInt32LittleEndian(entry[FlagsOffset..]);
        var nameBytes = entry.Slice(NameOffset, NameCharacters * sizeof(char));
        var name = MemoryMarshal.Cast<byte, char>(nameBytes);
        var end = name.IndexOf('\0');
        long? length = (flags & FlagFileSize) == 0
            ? null
            : (long)(((ulong)BinaryPrimitives.ReadUInt32LittleEndian(entry[SizeHighOffset..]) << HalfBits) | BinaryPrimitives.ReadUInt32LittleEndian(entry[SizeLowOffset..]));
        DateTime? written = (flags & FlagWriteTime) == 0 ? null : DateTime.FromFileTimeUtc(BinaryPrimitives.ReadInt64LittleEndian(entry[WriteTimeOffset..]));
        uint? attributes = (flags & FlagAttributes) == 0 ? null : BinaryPrimitives.ReadUInt32LittleEndian(entry[AttributesOffset..]);
        return new(new(end < 0 ? name : name[..end]), length, written, attributes);
    }
}
