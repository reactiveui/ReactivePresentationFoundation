// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native enumeration failures for malformed nonempty metadata directory names.</summary>
public sealed class EncryptedPackageEnvelopeMetadataNameTests
{
    /// <summary>Definition names with an inconsistent short byte length fail during native enumeration.</summary>
    /// <param name="transform">Whether the definition is a transform storage.</param>
    /// <param name="length">The malformed name byte length including terminator.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false, 2)]
    [Arguments(false, 4)]
    [Arguments(true, 2)]
    [Arguments(true, 4)]
    public async Task MalformedShortMetadataNamesThrowNativeCorruption(bool transform, ushort length)
    {
        const int nameLengthOffset = 64;
        const int nativeHResult = unchecked((int)0x80030109);
        const long nativePosition = 2048;
        var bytes = NativeFixture(transform);
        var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes("Unused\0"));
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + nameLengthOffset), length);
        await using var stream = new MemoryStream(bytes, writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<COMException>();
        await Assert.That(exception!.HResult).IsEqualTo(nativeHResult);
        await Assert.That(exception.Message).IsEqualTo("The docfile has been corrupted. (0x80030109)");
        await Assert.That(exception.InnerException).IsNull();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Decodes independently native-generated metadata fixtures from the WPF oracle.</summary>
    /// <param name="transform">Whether to use the native transform-storage fixture.</param>
    /// <returns>The native compound file before name-field mutation.</returns>
    internal static byte[] NativeFixture(bool transform)
    {
        const string info = """
            H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMQPn//0FMGA0C/0fBkAJ/gZgJGoejYOSBIIZ8ICxhUGBwZcgD0kUMlQykADEGVnieZySg1sH+6hfOvLuMyOUFyNZksK0FQNtTGVIYAhgSgSLZQDIdyCcElBiYGJmQyh1i3IxsPxuDC9CmEiAOBroAZHMqQzEJ/pcAlogwu5lxqDGQgPgb5n9kOUzbPYEhkgaME+KADAMjI8x+FjLsDwXaVgr0MSjkyQF8wPBHTk+khj81AKn2UxsMZfsBp1TogwAIAAA=
            """;
        const string transforms = """
            H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMQPn//0FMGA0C/0fBkAJ/gZgJGoejYOSBIIZ8ICxhUGBwZcgD0kUMlQykADEGVnieZySg9sOba1848+4yIpcXIFuTwbYWAG1PZUhhCGBIBIpkA8l0IJ8QUGJgYmRCKneIcTOy/WwMLkCbSoA4GOgCkM2pDMUk+F8CWCLC7GYm4G8YjSwXAvR7IjAMihnSgPFQxJDL4AnkgdjEARkGRkaY/Sxk2B8KtK0UaDso5MkBfEj24wp/fPZTAxCyn9ZgKNsPAKLXENQACAAA
            """;
        using var compressed = new MemoryStream(Convert.FromBase64String(transform ? transforms : info), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }
}
