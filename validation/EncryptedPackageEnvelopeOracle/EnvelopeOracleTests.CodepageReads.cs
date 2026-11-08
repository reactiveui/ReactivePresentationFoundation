// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using System.Runtime.InteropServices;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes reads of serialized native property-set strings.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Captures Unicode-codepage LPSTR reads without using WPF to create the property bytes.</summary>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    public async Task UnicodeCodepageExistingStrings()
    {
        var cases = new (string Name, byte[] Bytes, string? Expected)[]
        {
            ("cyrillic", Encoding.Unicode.GetBytes("Привет\0"), "??????"),
            ("omega", Encoding.Unicode.GetBytes("Ω\0"), "O"),
            ("surrogate-pair", Encoding.Unicode.GetBytes("😀\0"), "??"),
            ("embedded-null", Encoding.Unicode.GetBytes("A\0B\0"), "A"),
            ("odd-length", [0x41, 0, 0x42], null),
        };
        var report = new StringBuilder();
        foreach (var (name, value, expected) in cases)
        {
            await using var seedBytes = new MemoryStream();
            seedBytes.Write(CreateOpenFixture(RootStream, [FirstTransform]));
            using (var seed = EncryptedPackageEnvelope.Open(seedBytes))
            {
                await using var raw = seed.StorageInfo.CreateStream("\u0005SummaryInformation").GetStream();
                await raw.WriteAsync(CreateUnicodeReadFixture(value));
            }

            await using var target = new MemoryStream(seedBytes.ToArray());
            try
            {
                using var envelope = EncryptedPackageEnvelope.Open(target);
                var result = envelope.PackageProperties.Title;
                await Assert.That(expected).IsNotNull();
                await Assert.That(result).IsEqualTo(expected);
                var codeUnits = result is null ? "<null>" : Convert.ToHexString(Encoding.Unicode.GetBytes(result));
                _ = report.AppendLine(CultureInfo.InvariantCulture, $"{name} input={Convert.ToHexString(value)} result={codeUnits}");
            }
            catch (COMException exception)
            {
                await Assert.That(expected).IsNull();
                await Assert.That(exception.HResult).IsEqualTo(unchecked((int)0x8007000D));
                _ = report.AppendLine(CultureInfo.InvariantCulture, $"{name} input={Convert.ToHexString(value)} exception={exception.GetType().FullName} HRESULT={exception.HResult:X8}");
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, "codepage-1200-reads.txt"), report.ToString());
        await Assert.That(report.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length).IsEqualTo(cases.Length);
    }

    /// <summary>Replaces the fixture title with a caller-supplied LPSTR byte sequence.</summary>
    /// <param name="value">The serialized payload including any terminator.</param>
    /// <returns>The independent property-set bytes.</returns>
    private static byte[] CreateUnicodeReadFixture(byte[] value)
    {
        const int titleStart = 96;
        const int oldTitleSize = 12;
        const int dateOffsetEntry = 76;
        const int opaqueOffsetEntry = 84;
        var source = CreateAlternateCodepageFixture(UnicodeCodepage);
        var titleSize = (EntrySize + value.Length + AlignmentMask) & ~AlignmentMask;
        var delta = titleSize - oldTitleSize;
        var image = new byte[source.Length + delta];
        source.AsSpan(0, titleStart).CopyTo(image);
        source.AsSpan(titleStart + oldTitleSize).CopyTo(image.AsSpan(titleStart + titleSize));
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(SectionStart), image.Length - SectionStart);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(dateOffsetEntry), BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(dateOffsetEntry)) + delta);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(opaqueOffsetEntry), BinaryPrimitives.ReadInt32LittleEndian(source.AsSpan(opaqueOffsetEntry)) + delta);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(titleStart), AnsiVariant);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(titleStart + DwordSize), value.Length);
        value.CopyTo(image, titleStart + EntrySize);
        return image;
    }
}
