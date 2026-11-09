// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native serialized string writes.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Captures persisted title bytes and unrelated properties.</summary>
    /// <param name="codePage">The input property-set codepage.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments(932)]
    [Arguments(1200)]
    [Arguments(1251)]
    [Arguments(65_001)]
    public async Task CodepageWriteBytes(int codePage)
    {
        const string summary = "\u0005SummaryInformation";
        var report = new StringBuilder();
        foreach (var value in new[] { "ASCII", "Привет", "replacement Ω", string.Empty, "é", "€", "A\0B", "A\uD800B", "日本語", "ｶﾅ", "😀" })
        {
            await using var target = new MemoryStream();
            target.Write(CreateOpenFixture(RootStream, [FirstTransform]));
            using (var seed = EncryptedPackageEnvelope.Open(target))
            {
                await using var raw = seed.StorageInfo.CreateStream(summary).GetStream();
                await raw.WriteAsync(CreateAlternateCodepageFixture(codePage));
            }

            string? immediate;
            using (var envelope = EncryptedPackageEnvelope.Open(target))
            {
                envelope.PackageProperties.Title = value;
                immediate = envelope.PackageProperties.Title;
            }

            string? persisted;
            using (var reader = EncryptedPackageEnvelope.Open(target))
            {
                persisted = reader.PackageProperties.Title;
            }

            using var reopened = EncryptedPackageEnvelope.Open(target);
            await using var copy = new MemoryStream();
            await using (var read = reopened.StorageInfo.GetStreamInfo(summary).GetStream(FileMode.Open, FileAccess.Read))
            {
                await read.CopyToAsync(copy);
            }

            var image = copy.ToArray();
            var section = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(SectionPointerOffset));
            var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(section + DwordSize));
            var inputHex = Convert.ToHexString(Encoding.Unicode.GetBytes(value));
            var immediateHex = Convert.ToHexString(Encoding.Unicode.GetBytes(immediate ?? "<null>"));
            var persistedHex = Convert.ToHexString(Encoding.Unicode.GetBytes(persisted ?? "<null>"));
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"input={inputHex} immediate={immediateHex} persisted={persistedHex}");
            _ = report.AppendLine(CultureInfo.InvariantCulture, $"image-sha256={Convert.ToHexString(SHA256.HashData(image))} raw={Convert.ToHexString(image)}");
            await VerifyWriteImage(image, section, count, codePage);
            if (codePage != UnicodeCodepage)
            {
                await VerifyAnsiTitleImage(image, section, count, value);
            }

            var expected = value switch { "é" or "€" => "\uFFFD", "A\0B" => "A", "A\uD800B" => "A\uFFFDB", _ => value };
            await Assert.That(immediate).IsEqualTo(expected);
            await Assert.That(persisted).IsEqualTo(expected);
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, $"codepage-write-{codePage}.txt"), report.ToString());
    }

    /// <summary>Checks native string writes for additional codepages.</summary>
    /// <param name="codePage">The existing property-set codepage.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(437)]
    [Arguments(850)]
    [Arguments(936)]
    [Arguments(949)]
    [Arguments(950)]
    [Arguments(1250)]
    [Arguments(1253)]
    [Arguments(1254)]
    [Arguments(1255)]
    [Arguments(1256)]
    [Arguments(1257)]
    [Arguments(1258)]
    [Arguments(9_999)]
    [Arguments(28_591)]
    [Arguments(65_000)]
    public Task AdditionalCodepageWriteBytes(int codePage) => CodepageWriteBytes(codePage);

    /// <summary>Verifies native non-Unicode codepage title bytes including the terminator.</summary>
    /// <param name="image">The serialized property set.</param>
    /// <param name="section">The section offset.</param>
    /// <param name="count">The property count.</param>
    /// <param name="value">The written title.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyAnsiTitleImage(byte[] image, int section, int count, string value)
    {
        var expected = value switch
        {
            "ASCII" => "415343494900",
            "Привет" => "D09FD180D0B8D0B2D0B5D18200",
            "replacement Ω" => "7265706C6163656D656E7420CEA900",
            "" => "00",
            "é" => "E900",
            "€" => "8000",
            "A\0B" => "4100",
            "A\uD800B" => "41EFBFBD4200",
            "日本語" => "E697A5E69CACE8AA9E00",
            "ｶﾅ" => "EFBDB6EFBE8500",
            "😀" => "F09F988000",
            _ => throw new ArgumentOutOfRangeException(nameof(value)),
        };
        var found = false;
        for (var index = 0; index < count; index++)
        {
            var entry = section + EntrySize + (index * EntrySize);
            if (BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry)) != WideCharacterBytes)
            {
                continue;
            }

            found = true;
            var offset = section + (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry + DwordSize));
            var length = BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(offset + DwordSize));
            await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(offset))).IsEqualTo(AnsiVariant);
            await Assert.That(Convert.ToHexString(image.AsSpan(offset + EntrySize, length))).IsEqualTo(expected);
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Checks codepage and unrelated integer in the serialized property set.</summary>
    /// <param name="image">The serialized bytes.</param>
    /// <param name="section">The section offset.</param>
    /// <param name="count">The property count.</param>
    /// <param name="codePage">The expected codepage.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyWriteImage(byte[] image, int section, int count, int codePage)
    {
        var foundOpaque = false;
        var foundCodePage = false;
        for (var index = 0; index < count; index++)
        {
            var entry = section + EntrySize + (index * EntrySize);
            var id = BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry));
            var offset = section + (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(entry + DwordSize));
            if (id == 1)
            {
                foundCodePage = true;
                await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(image.AsSpan(offset + DwordSize))).IsEqualTo(codePage);
            }

            if (id == OpaquePropertyId)
            {
                foundOpaque = true;
                await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(image.AsSpan(offset + DwordSize))).IsEqualTo(0x12345678);
            }
        }

        await Assert.That(foundOpaque).IsTrue();
        await Assert.That(foundCodePage).IsTrue();
    }
}
