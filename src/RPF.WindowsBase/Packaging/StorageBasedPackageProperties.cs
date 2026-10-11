// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.Versioning;
using System.Text;
using MS.Internal;
using MS.Internal.WindowsBase;

namespace System.IO.Packaging;

/// <summary>Exposes the standard OLE metadata stored outside an encrypted package.</summary>
internal sealed class StorageBasedPackageProperties : PackageProperties
{
    /// <summary>The portable Windows ANSI code page.</summary>
    private const int PortableAnsiCodePage = 1252;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint TitleId = 2;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint SubjectId = 3;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint CreatorId = 4;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint KeywordsId = 5;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint DescriptionId = 6;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint LastModifiedById = 8;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint RevisionId = 9;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint LastPrintedId = 11;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint CreatedId = 12;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint ModifiedId = 13;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint IdentifierId = 18;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint ContentTypeId = 26;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint LanguageId = 27;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint VersionId = 28;

    /// <summary>The standard OLE property identifier.</summary>
    private const uint ContentStatusId = 29;

    /// <summary>The document category identifier.</summary>
    private const uint CategoryId = 2;

    /// <summary>The ANSI string variant type.</summary>
    private const uint StringVariant = 30;

    /// <summary>The FILETIME variant type.</summary>
    private const uint FileTimeVariant = 64;

    /// <summary>The string payload offset.</summary>
    private const int StringHeaderSize = 8;

    /// <summary>The timestamp payload size.</summary>
    private const int FileTimeSize = 12;

    /// <summary>The envelope's storage and lifetime.</summary>
    private readonly CompoundFileContainer _container;

    /// <summary>Whether the metadata handle has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="StorageBasedPackageProperties"/> class.</summary>
    /// <param name="container">The owning envelope storage.</param>
    internal StorageBasedPackageProperties(CompoundFileContainer container)
    {
        _container = container;
        _ = OlePackagePropertySet.Load(container, false);
        _ = OlePackagePropertySet.Load(container, true);
    }

    /// <inheritdoc/>
    public override string? Title
    {
        get => GetString(false, TitleId);
        set => Set(false, TitleId, value);
    }

    /// <inheritdoc/>
    public override string? Subject
    {
        get => GetString(false, SubjectId);
        set => Set(false, SubjectId, value);
    }

    /// <inheritdoc/>
    public override string? Creator
    {
        get => GetString(false, CreatorId);
        set => Set(false, CreatorId, value);
    }

    /// <inheritdoc/>
    public override string? Keywords
    {
        get => GetString(false, KeywordsId);
        set => Set(false, KeywordsId, value);
    }

    /// <inheritdoc/>
    public override string? Description
    {
        get => GetString(false, DescriptionId);
        set => Set(false, DescriptionId, value);
    }

    /// <inheritdoc/>
    public override string? LastModifiedBy
    {
        get => GetString(false, LastModifiedById);
        set => Set(false, LastModifiedById, value);
    }

    /// <inheritdoc/>
    public override string? Revision
    {
        get => GetString(false, RevisionId);
        set => Set(false, RevisionId, value);
    }

    /// <inheritdoc/>
    public override DateTime? LastPrinted
    {
        get => GetDate(false, LastPrintedId);
        set => Set(false, LastPrintedId, value);
    }

    /// <inheritdoc/>
    public override DateTime? Created
    {
        get => GetDate(false, CreatedId);
        set => Set(false, CreatedId, value);
    }

    /// <inheritdoc/>
    public override DateTime? Modified
    {
        get => GetDate(false, ModifiedId);
        set => Set(false, ModifiedId, value);
    }

    /// <inheritdoc/>
    public override string? Category
    {
        get => GetString(true, CategoryId);
        set => Set(true, CategoryId, value);
    }

    /// <inheritdoc/>
    public override string? Identifier
    {
        get => GetString(true, IdentifierId);
        set => Set(true, IdentifierId, value);
    }

    /// <inheritdoc/>
    public override string? Language
    {
        get => GetString(true, LanguageId);
        set => Set(true, LanguageId, value);
    }

    /// <inheritdoc/>
    public override string? Version
    {
        get => GetString(true, VersionId);
        set => Set(true, VersionId, value);
    }

    /// <inheritdoc/>
    public override string? ContentStatus
    {
        get => GetString(true, ContentStatusId);
        set => Set(true, ContentStatusId, value);
    }

    /// <inheritdoc/>
    public override string? ContentType
    {
        get
        {
            var value = GetString(true, ContentTypeId);
            return value is null ? null : new ContentType(value).ToString();
        }

        set => Set(true, ContentTypeId, value is null ? null : new ContentType(value).ToString());
    }

    /// <summary>Gets the code page that converts between ANSI strings and UTF-16 as the system does: the system ANSI code page on Windows, else the portable one.</summary>
    private static int AnsiCodePage => OperatingSystem.IsWindows() ? checked((int)NativeMethods.GetACP()) : PortableAnsiCodePage;

    /// <summary>Resolves Windows ANSI code pages, including the built-in UTF-8 system locale.</summary>
    /// <param name="codePage">The Windows ANSI code page number.</param>
    /// <returns>The matching encoder.</returns>
    internal static Encoding GetAnsiEncoding(int codePage) => CodePagesEncodingProvider.Instance.GetEncoding(codePage) ?? Encoding.GetEncoding(codePage);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        _disposed = true;
        base.Dispose(disposing);
    }

    /// <summary>Serializes a string or FILETIME before attempting to write an existing property set.</summary>
    /// <param name="value">The string, timestamp, or null for deletion.</param>
    /// <param name="unicodeCodePage">Whether the property set uses UTF-16 storage.</param>
    /// <returns>The serialized value.</returns>
    private static byte[]? EncodeValue(object? value, bool unicodeCodePage)
    {
        byte[]? encoded = null;
        if (value is string text)
        {
            var bytes = EncodeString(text);
            var terminator = bytes.AsSpan().IndexOf((byte)0);
            if (terminator >= 0)
            {
                bytes = bytes.AsSpan(0, terminator).ToArray();
            }

            if (unicodeCodePage)
            {
                bytes = Encoding.Unicode.GetBytes(GetAnsiEncoding(AnsiCodePage).GetString(bytes));
            }

            var terminatorSize = unicodeCodePage ? sizeof(char) : 1;
            encoded = new byte[checked(StringHeaderSize + terminatorSize + bytes.Length)];
            BinaryPrimitives.WriteUInt32LittleEndian(encoded, StringVariant);
            BinaryPrimitives.WriteUInt32LittleEndian(encoded.AsSpan(sizeof(uint)), checked((uint)(bytes.Length + terminatorSize)));
            bytes.CopyTo(encoded, LastModifiedById);
        }
        else if (value is DateTime date)
        {
            encoded = new byte[FileTimeSize];
            BinaryPrimitives.WriteUInt32LittleEndian(encoded, FileTimeVariant);
            BinaryPrimitives.WriteInt64LittleEndian(encoded.AsSpan(sizeof(uint)), date.ToFileTime());
        }

        return encoded;
    }

    /// <summary>Encodes strings using the Windows ANSI code page, falling back to UTF-8 when needed.</summary>
    /// <param name="text">The complete input string, including any embedded null.</param>
    /// <returns>The serialized bytes.</returns>
    /// <remarks>Linux and macOS use code page 1252 as the documented portable default.</remarks>
    private static byte[] EncodeString(string text)
    {
        var encoding = GetAnsiEncoding(AnsiCodePage);
        var bytes = encoding.GetBytes(text);
        var terminator = bytes.AsSpan().IndexOf((byte)0);
        var converted = encoding.GetString(terminator < 0 ? bytes : bytes.AsSpan(0, terminator));
        return string.Equals(text, converted, StringComparison.Ordinal) ? bytes : Encoding.UTF8.GetBytes(text);
    }

    /// <summary>Reverses native CP1200 storage conversion within the portable exact CP1252 subset.</summary>
    /// <param name="value">The serialized property.</param>
    /// <param name="length">The byte count including the UTF-16 terminator.</param>
    /// <returns>The UTF-8 interpretation of the recovered ANSI bytes.</returns>
    private static string DecodeUnicodeString(byte[] value, uint length)
    {
        if (length < sizeof(char) || (length & 1) != 0 || length > value.Length - StringHeaderSize ||
            BinaryPrimitives.ReadUInt16LittleEndian(value.AsSpan(StringHeaderSize + (int)length - sizeof(char))) != 0)
        {
            throw new NotSupportedException("Malformed CP1200 OLE string properties are not supported.");
        }

        var characters = Encoding.Unicode.GetString(value, StringHeaderSize, (int)length - sizeof(char));
        var terminator = characters.IndexOf('\0');
        if (terminator >= 0)
        {
            characters = characters[..terminator];
        }

        var encoding = GetAnsiEncoding(AnsiCodePage);
        var bytes = encoding.GetBytes(characters);
        if (!string.Equals(encoding.GetString(bytes), characters, StringComparison.Ordinal))
        {
            if (TryConvertBestFit(characters, out var bestFit))
            {
                return Encoding.UTF8.GetString(bestFit);
            }

            throw new NotSupportedException("Reading CP1200 OLE strings requiring Windows CP1252 best-fit conversion is not supported.");
        }

        return Encoding.UTF8.GetString(bytes);
    }

    /// <summary>Converts text to the portable ANSI code page with the best-fit mapping of the Windows code page tables.</summary>
    /// <param name="characters">The UTF-16 text.</param>
    /// <param name="bytes">Receives the converted bytes when every character mapped.</param>
    /// <returns>Whether the conversion succeeded without a default replacement character.</returns>
    private static bool TryConvertBestFit(string characters, out byte[] bytes) =>
        OperatingSystem.IsWindows() ? TryConvertNativeBestFit(characters, out bytes) : TryConvertManagedBestFit(characters, out bytes);

    /// <summary>Converts text to the portable ANSI code page through the code page tables of the runtime, whose best-fit mapping comes from the Windows tables.</summary>
    /// <param name="characters">The UTF-16 text.</param>
    /// <param name="bytes">Receives the converted bytes when every character mapped.</param>
    /// <returns>Whether the conversion succeeded without a default replacement character; false for a character with no best fit and for a surrogate.</returns>
    private static bool TryConvertManagedBestFit(string characters, out byte[] bytes)
    {
        const char defaultCharacter = '?';
        var encoding = GetAnsiEncoding(AnsiCodePage);
        bytes = [];
        Span<char> single = stackalloc char[1];
        Span<byte> mapped = stackalloc byte[sizeof(char)];
        foreach (var character in characters)
        {
            single[0] = character;
            var count = char.IsSurrogate(character) ? 0 : encoding.GetBytes(single, mapped);
            if (count == 0 || (character != defaultCharacter && mapped[0] == defaultCharacter))
            {
                return false;
            }
        }

        bytes = encoding.GetBytes(characters);
        return true;
    }

    /// <summary>Converts text to the portable ANSI code page through the system.</summary>
    /// <param name="characters">The UTF-16 text.</param>
    /// <param name="bytes">Receives the converted bytes when every character mapped.</param>
    /// <returns>Whether the conversion succeeded without a default replacement character.</returns>
    [SupportedOSPlatform("windows")]
    private static unsafe bool TryConvertNativeBestFit(string characters, out byte[] bytes)
    {
        bytes = [];
        fixed (char* wide = characters)
        {
            var needed = NativeMethods.WideCharToMultiByte((uint)AnsiCodePage, 0U, wide, characters.Length, null, 0, 0, out _);
            if (needed <= 0)
            {
                return false;
            }

            var converted = new byte[needed];
            fixed (byte* narrow = converted)
            {
                var written = NativeMethods.WideCharToMultiByte((uint)AnsiCodePage, 0U, wide, characters.Length, narrow, needed, 0, out var usedDefault);
                if (written != needed || usedDefault != 0)
                {
                    return false;
                }
            }

            bytes = converted;
            return true;
        }
    }

    /// <summary>Reads a UTF-8 string from a VT_LPSTR property.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="id">The property identifier.</param>
    /// <returns>The string or null when absent.</returns>
    private string? GetString(bool document, uint id)
    {
        var value = Read(document, id, StringVariant, out var set);
        if (value is null)
        {
            return null;
        }

        if (value.Length < StringHeaderSize)
        {
            throw new FileFormatException("The OLE string property is truncated.");
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(value.AsSpan(sizeof(uint)));
        if (set!.HasUnicodeCodePage)
        {
            return DecodeUnicodeString(value, length);
        }

        if (length == 0 || length > value.Length - StringHeaderSize || value[StringHeaderSize - 1 + (int)length] != 0)
        {
            throw new FileFormatException("The OLE string property has an invalid length or terminator.");
        }

        var bytes = value.AsSpan(StringHeaderSize, (int)length - 1);
        var terminator = bytes.IndexOf((byte)0);
        return Encoding.UTF8.GetString(terminator < 0 ? bytes : bytes[..terminator]);
    }

    /// <summary>Reads a FILETIME property using WPF's local DateTime conversion.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="id">The property identifier.</param>
    /// <returns>The timestamp or null when absent.</returns>
    private DateTime? GetDate(bool document, uint id)
    {
        var value = Read(document, id, FileTimeVariant);
        if (value is null)
        {
            return null;
        }

        if (value.Length < FileTimeSize)
        {
            throw new FileFormatException("The OLE FILETIME property is truncated.");
        }

        return DateTime.FromFileTime(BinaryPrimitives.ReadInt64LittleEndian(value.AsSpan(sizeof(uint))));
    }

    /// <summary>Reads and checks a typed property.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="id">The property identifier.</param>
    /// <param name="expected">The required variant type.</param>
    /// <returns>The serialized value or null when absent.</returns>
    private byte[]? Read(bool document, uint id, uint expected) => Read(document, id, expected, out _);

    /// <summary>Reads a typed property and its metadata from one storage snapshot.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="id">The property identifier.</param>
    /// <param name="expected">The required variant type.</param>
    /// <param name="set">The loaded property set, or null when absent.</param>
    /// <returns>The serialized value or null when absent.</returns>
    private byte[]? Read(bool document, uint id, uint expected, out OlePackagePropertySet? set)
    {
        CheckDisposed();
        set = OlePackagePropertySet.Load(_container, document);
        var value = set?.Get(id);
        if (value is not null)
        {
            if (value.Length < sizeof(uint))
            {
                throw new FileFormatException("The OLE variant property is truncated.");
            }

            var actual = BinaryPrimitives.ReadUInt32LittleEndian(value);
            if (actual != expected)
            {
                var format = OlePackagePropertySet.GetFormat(document);
                throw new FileFormatException(SR.Format(SR.WrongDocumentPropertyVariantType, id, format.ToString(), actual, expected));
            }
        }

        return value;
    }

    /// <summary>Writes or deletes a property after validating access and serializing the value.</summary>
    /// <param name="document">Whether to use document summary information.</param>
    /// <param name="id">The property identifier.</param>
    /// <param name="value">The string, timestamp, or null for deletion.</param>
    private void Set(bool document, uint id, object? value)
    {
        CheckDisposed();
        var set = OlePackagePropertySet.Load(_container, document);
        if (set is null && value is null)
        {
            return;
        }

        if (set is null && _container.OpenAccess == FileAccess.Read)
        {
            throw EncryptedPackageEnvelope.CreateStorageFailure(unchecked((int)0x800300FF));
        }

        var encoded = EncodeValue(value, set?.HasUnicodeCodePage == true);

        if (_container.OpenAccess == FileAccess.Read)
        {
            throw EncryptedPackageEnvelope.CreateStorageFailure(unchecked((int)0x80030005));
        }

        (set ?? OlePackagePropertySet.Create(document)).Set(_container, id, encoded);
    }

    /// <summary>Checks the metadata handle and owning storage lifetime.</summary>
    private void CheckDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _container.CheckRootDisposedStatus();
    }
}
