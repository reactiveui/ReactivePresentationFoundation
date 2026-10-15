// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Checks bounded native library headers for desktop target architectures.</summary>
public static class NativeBinaryHeader
{
    /// <summary>Checks the native asset header and target architecture.</summary>
    /// <param name = "path">The native asset or repository-relative path.</param>
    /// <param name = "rid">The native runtime identifier.</param>
    public static void Validate(string path, string rid)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        _ = ServoAdapterProvenance.LibraryName(rid);
        const int HeaderSize = 64;
        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[HeaderSize];
        if (stream.Read(header) != HeaderSize)
        {
            throw new InvalidDataException($"Native asset has an incomplete binary header: {path}");
        }

        var arm = rid.EndsWith("arm64", StringComparison.Ordinal);
        if (rid.StartsWith("win-", StringComparison.Ordinal))
        {
            ValidatePe(stream, header, arm, path);
            return;
        }

        if (rid.StartsWith("linux-", StringComparison.Ordinal))
        {
            ValidateElf(header, arm, path);
            return;
        }

        ValidateMachO(header, arm, path);
    }

    /// <summary>Checks Windows PE signatures and machine identifiers.</summary>
    /// <param name = "stream">The native asset stream.</param>
    /// <param name = "header">The native binary header.</param>
    /// <param name = "arm">Whether the target architecture is ARM64.</param>
    /// <param name = "path">The native asset or repository-relative path.</param>
    private static void ValidatePe(FileStream stream, ReadOnlySpan<byte> header, bool arm, string path)
    {
        const int HeaderSize = 64;
        const int PeOffsetPosition = 60;
        const int PeHeaderSize = 6;
        const int PeSignatureSize = 4;
        if (header[0] != 'M' || header[1] != 'Z')
        {
            throw new InvalidDataException($"Invalid PE signature: {path}");
        }

        var offset = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(header[PeOffsetPosition..]);
        if (offset < HeaderSize || offset > stream.Length - PeHeaderSize)
        {
            throw new InvalidDataException($"Invalid PE header: {path}");
        }

        stream.Position = offset;
        Span<byte> pe = stackalloc byte[PeHeaderSize];
        stream.ReadExactly(pe);
        var machine = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(pe[PeSignatureSize..]);
        if (pe[..PeSignatureSize].SequenceEqual("PE\0\0"u8) && machine == (arm ? 0xaa64 : 0x8664))
        {
            return;
        }

        throw new InvalidDataException($"Native PE architecture does not match {path}.");
    }

    /// <summary>Checks ELF format, byte order, and machine identifiers.</summary>
    /// <param name = "header">The native binary header.</param>
    /// <param name = "arm">Whether the target architecture is ARM64.</param>
    /// <param name = "path">The native asset or repository-relative path.</param>
    private static void ValidateElf(ReadOnlySpan<byte> header, bool arm, string path)
    {
        const int SignatureSize = 4;
        const int ClassOffset = 4;
        const int EncodingOffset = 5;
        const int MachineOffset = 18;
        const int Elf64Class = 2;
        const int Arm64Machine = 183;
        const int X64Machine = 62;
        if (!header[..SignatureSize].SequenceEqual("\u007fELF"u8))
        {
            throw new InvalidDataException($"Invalid ELF signature: {path}");
        }

        var machine = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(header[MachineOffset..]);
        if (header[ClassOffset] == Elf64Class && header[EncodingOffset] == 1 && machine == (arm ? Arm64Machine : X64Machine))
        {
            return;
        }

        throw new InvalidDataException($"Native ELF architecture does not match {path}.");
    }

    /// <summary>Checks the thin Mach-O format and machine identifier.</summary>
    /// <param name = "header">The native binary header.</param>
    /// <param name = "arm">Whether the target architecture is ARM64.</param>
    /// <param name = "path">The native asset or repository-relative path.</param>
    private static void ValidateMachO(ReadOnlySpan<byte> header, bool arm, string path)
    {
        const int MachineOffset = 4;
        if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header) != 0xfeedfacf)
        {
            throw new InvalidDataException($"Expected a thin little-endian 64-bit Mach-O library: {path}");
        }

        if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header[MachineOffset..]) == (arm ? 0x0100000cU : 0x01000007U))
        {
            return;
        }

        throw new InvalidDataException($"Native Mach-O architecture does not match {path}.");
    }
}
