// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Packaging;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Independent serialized non-ANSI OLE property-set observations.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>The title write operation.</summary>
    private const string WriteTitleOperation = "title";

    /// <summary>The title deletion operation.</summary>
    private const string DeleteTitleOperation = "delete-title";

    /// <summary>The serialized FirstPropertyOffset value.</summary>
    private const int FirstPropertyOffset = 56;

    /// <summary>The serialized AlignmentMask value.</summary>
    private const int AlignmentMask = 3;

    /// <summary>The serialized FileTimeValueSize value.</summary>
    private const int FileTimeValueSize = 12;

    /// <summary>The serialized OpaquePropertyId value.</summary>
    private const int OpaquePropertyId = 99;

    /// <summary>The serialized PropertyCountOffset value.</summary>
    private const int PropertyCountOffset = 52;

    /// <summary>The serialized FileTimeVariant value.</summary>
    private const int FileTimeVariant = 64;

    /// <summary>The serialized SectionCountOffset value.</summary>
    private const int SectionCountOffset = 24;

    /// <summary>The serialized SectionPointerOffset value.</summary>
    private const int SectionPointerOffset = 44;

    /// <summary>The serialized FormatOffset value.</summary>
    private const int FormatOffset = 28;

    /// <summary>The serialized DwordSize value.</summary>
    private const int DwordSize = 4;

    /// <summary>The serialized UnicodeCodepage value.</summary>
    private const int UnicodeCodepage = 1200;

    /// <summary>The serialized SectionStart value.</summary>
    private const int SectionStart = 48;

    /// <summary>The serialized OperationCount value.</summary>
    private const int OperationCount = 6;

    /// <summary>The serialized FirstValuePointerOffset value.</summary>
    private const int FirstValuePointerOffset = 60;

    /// <summary>The serialized WideCharacterBytes value.</summary>
    private const int WideCharacterBytes = 2;

    /// <summary>The serialized EntrySize value.</summary>
    private const int EntrySize = 8;

    /// <summary>The serialized AnsiVariant value.</summary>
    private const int AnsiVariant = 30;

    /// <summary>The serialized LetterA value.</summary>
    private const int LetterA = 65;

    /// <summary>Observes native mutation of existing alternate-codepage property sets.</summary>
    /// <param name="codePage">The serialized codepage.</param>
    /// <param name="readOnly">Whether storage is read only.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments(UnicodeCodepage, false)]
    [Arguments(1251, false)]
    [Arguments(65_001, false)]
    [Arguments(UnicodeCodepage, true)]
    [Arguments(1251, true)]
    [Arguments(65_001, true)]
    public async Task PackagePropertiesAlternateCodepageObservations(int codePage, bool readOnly)
    {
        const string summaryName = "\u0005SummaryInformation";
        var report = new List<string>();
        foreach (var operation in new[] { "read", WriteTitleOperation, "date", DeleteTitleOperation, "delete-date", "delete-absent" })
        {
            await using var initial = new MemoryStream();
            initial.Write(CreateOpenFixture(RootStream, [FirstTransform]));
            using (var seed = EncryptedPackageEnvelope.Open(initial))
            {
                await using var propertyStream = seed.StorageInfo.CreateStream(summaryName).GetStream();
                propertyStream.Write(CreateAlternateCodepageFixture(codePage));
            }

            await using var target = new MemoryStream();
            target.Write(initial.ToArray());
            await using var readOnlyTarget = new MemoryStream(target.ToArray(), writable: false);
            using (var envelope = EncryptedPackageEnvelope.Open(readOnly ? readOnlyTarget : target))
            {
                try
                {
                    var properties = envelope.PackageProperties;
                    ApplyAlternateOperation(properties, operation);

                    await Assert.That(readOnly && operation != "read").IsFalse();
                    await Assert.That(properties.Title).IsEqualTo(operation switch { WriteTitleOperation => "replacement Ω", DeleteTitleOperation => null, _ => "A" });
                    report.Add($"{operation}: success title={properties.Title ?? "<null>"} created={properties.Created:O}");
                }
                catch (Exception exception)
                {
                    await Assert.That(readOnly).IsTrue();
                    await Assert.That(exception.GetType()).IsEqualTo(typeof(System.Runtime.InteropServices.COMException));
                    await Assert.That(exception.HResult).IsEqualTo(unchecked((int)0x80030005));
                    report.Add($"{operation}: {exception.GetType().FullName} HRESULT={exception.HResult:X8} {exception.Message}");
                }
            }

            if (!readOnly)
            {
                await VerifyAlternateOpaqueAsync(target);
            }
        }

        var path = Path.Combine(AppContext.BaseDirectory, $"nonansi-{codePage}-{readOnly}-observations.txt");
        await File.WriteAllLinesAsync(path, report);
        await Assert.That(report.Count).IsEqualTo(OperationCount);
    }

    /// <summary>Applies one native mutation without reflection exception wrapping.</summary>
    /// <param name="properties">The native properties.</param>
    /// <param name="operation">The operation name.</param>
    private static void ApplyAlternateOperation(PackageProperties properties, string operation)
    {
        const long fractionalTicks = 1_234_567;
        var operations = new Dictionary<string, Action>
        {
            ["read"] = static () => { },
            [WriteTitleOperation] = () => properties.Title = "replacement Ω",
            ["date"] = () => properties.Created = new DateTime(2026, 11, 8, 12, 30, 15, DateTimeKind.Utc).AddTicks(fractionalTicks),
            [DeleteTitleOperation] = () => properties.Title = null,
            ["delete-date"] = () => properties.Created = null,
            ["delete-absent"] = () => properties.Subject = null,
        };
        operations[operation]();
    }

    /// <summary>Checks the unrelated opaque property after mutation.</summary>
    /// <param name="target">The serialized envelope.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyAlternateOpaqueAsync(Stream target)
    {
        using var reopened = EncryptedPackageEnvelope.Open(target);
        await using var raw = reopened.StorageInfo.GetStreamInfo("\u0005SummaryInformation").GetStream(FileMode.Open, FileAccess.Read);
        await using var bytes = new MemoryStream();
        await raw.CopyToAsync(bytes);
        var image = bytes.ToArray();
        var section = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(SectionPointerOffset)));
        var count = BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(section + DwordSize));
        var found = false;
        for (var index = 0; index < count; index++)
        {
            var entry = section + EntrySize + (index * EntrySize);
            var id = BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry));
            var offset = section + checked((int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry + DwordSize)));
            if (id == OpaquePropertyId)
            {
                found = true;
                await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(offset + DwordSize))).IsEqualTo(0x12345678);
            }
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Constructs a single-section OLE stream without an RPF serializer.</summary>
    /// <param name="codePage">The codepage.</param>
    /// <returns>The serialized stream.</returns>
    private static byte[] CreateAlternateCodepageFixture(int codePage)
    {
        var title = codePage == UnicodeCodepage ? Encoding.Unicode.GetBytes("A\0") : new byte[] { LetterA, 0 };
        var stringValue = new byte[(EntrySize + title.Length + AlignmentMask) & ~AlignmentMask];
        BinaryPrimitives.WriteUInt32LittleEndian(stringValue, AnsiVariant);
        BinaryPrimitives.WriteInt32LittleEndian(stringValue.AsSpan(DwordSize), title.Length);
        title.CopyTo(stringValue, EntrySize);
        var dateValue = new byte[FileTimeValueSize];
        BinaryPrimitives.WriteUInt32LittleEndian(dateValue, FileTimeVariant);
        BinaryPrimitives.WriteInt64LittleEndian(dateValue.AsSpan(DwordSize), new DateTime(2020, 1, WideCharacterBytes, AlignmentMask, DwordSize, 5, DateTimeKind.Utc).ToFileTimeUtc());
        var codePageValue = new byte[EntrySize];
        BinaryPrimitives.WriteUInt32LittleEndian(codePageValue, WideCharacterBytes);
        BinaryPrimitives.WriteUInt16LittleEndian(codePageValue.AsSpan(DwordSize), (ushort)codePage);
        var values = new (uint Id, byte[] Value)[]
        {
            (1, codePageValue),
            (WideCharacterBytes, stringValue),
            (FileTimeValueSize, dateValue),
            (OpaquePropertyId, [AlignmentMask, 0, 0, 0, 0x78, 0x56, 0x34, 0x12]),
        };
        var sectionLength = EntrySize + (values.Length * EntrySize);
        foreach (var value in values)
        {
            sectionLength += value.Value.Length;
        }

        var image = new byte[SectionStart + sectionLength];
        BinaryPrimitives.WriteUInt16LittleEndian(image, 0xfffe);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(DwordSize), 0x00020006);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(SectionCountOffset), 1);
        _ = new Guid("f29f85e0-4ff9-1068-ab91-08002b27b3d9").TryWriteBytes(image.AsSpan(FormatOffset));
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(SectionPointerOffset), SectionStart);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(SectionStart), sectionLength);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(PropertyCountOffset), values.Length);
        var offset = EntrySize + (values.Length * EntrySize);
        for (var index = 0; index < values.Length; index++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(FirstPropertyOffset + (index * EntrySize)), values[index].Id);
            BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(FirstValuePointerOffset + (index * EntrySize)), offset);
            values[index].Value.CopyTo(image, SectionStart + offset);
            offset += values[index].Value.Length;
        }

        return image;
    }
}
