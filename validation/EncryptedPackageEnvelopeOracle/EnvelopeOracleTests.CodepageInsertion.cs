// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using System.Security.Cryptography;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native writes to existing CP932 property sets.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>The Windows Japanese codepage.</summary>
    private const int JapaneseCodepage = 932;

    /// <summary>Records title and category creation and replacement inside an existing property set.</summary>
    /// <param name="document">Whether the document summary category is tested.</param>
    /// <param name="existing">Whether the property is already present.</param>
    /// <param name="value">The title or category to write.</param>
    /// <param name="expected">The native value on this Windows host.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false, false, "日本語", "日本語")]
    [Arguments(false, false, "é", "�")]
    [Arguments(true, false, "日本語", "日本語")]
    [Arguments(true, false, "é", "�")]
    [Arguments(true, true, "日本語", "日本語")]
    [Arguments(true, true, "é", "�")]
    public Task CodepageInsertionAndCategory(bool document, bool existing, string value, string expected) => VerifyInsertionAndCategory(JapaneseCodepage, document, existing, value, expected);

    /// <summary>Checks insertion in both property sets for representative codepages.</summary>
    /// <param name="codePage">The property-set codepage.</param>
    /// <param name="document">Whether the document summary category is tested.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(437, false)]
    [Arguments(437, true)]
    [Arguments(936, false)]
    [Arguments(936, true)]
    [Arguments(1250, false)]
    [Arguments(1250, true)]
    [Arguments(9_999, false)]
    [Arguments(9_999, true)]
    [Arguments(28_591, false)]
    [Arguments(28_591, true)]
    [Arguments(65_000, false)]
    [Arguments(65_000, true)]
    public async Task AdditionalCodepageInsertion(int codePage, bool document)
    {
        await VerifyInsertionAndCategory(codePage, document, false, "日本語", "日本語");
        await VerifyInsertionAndCategory(codePage, document, false, "é", "�");
    }

    /// <summary>Verifies a selected property write and preserved metadata.</summary>
    /// <param name="codePage">The property-set codepage.</param>
    /// <param name="document">Whether the document summary category is tested.</param>
    /// <param name="existing">Whether the property already exists.</param>
    /// <param name="value">The value to write.</param>
    /// <param name="expected">The expected native readback.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyInsertionAndCategory(int codePage, bool document, bool existing, string value, string expected)
    {
        const uint unrelatedPropertyId = 100;
        const uint unsignedVariant = 19;
        var name = document ? "\u0005DocumentSummaryInformation" : "\u0005SummaryInformation";
        var fixture = CreateAlternateCodepageFixture(codePage);
        if (document)
        {
            var format = new Guid("d5cdd502-2e9c-101b-9397-08002b2cf9ae");
            _ = format.TryWriteBytes(fixture.AsSpan(FormatOffset));
            _ = format.TryWriteBytes(fixture.AsSpan(EntrySize));
            BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(FirstPropertyOffset + (WideCharacterBytes * EntrySize)), 0x80000000);
            var localeOffset = SectionStart + (int)BinaryPrimitives.ReadUInt32LittleEndian(fixture.AsSpan(FirstValuePointerOffset + (WideCharacterBytes * EntrySize)));
            BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(localeOffset), unsignedVariant);
            BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(localeOffset + DwordSize), 0x809);
        }

        if (!existing)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(FirstPropertyOffset + EntrySize), unrelatedPropertyId);
        }

        await using var initial = new MemoryStream();
        initial.Write(CreateOpenFixture(RootStream, [FirstTransform]));
        await SeedInsertion(initial, document, name, fixture);

        await using var target = new MemoryStream();
        target.Write(initial.ToArray());
        using (var envelope = EncryptedPackageEnvelope.Open(target))
        {
            var properties = envelope.PackageProperties;
            await Assert.That(document ? properties.Category : properties.Title).IsEqualTo(existing ? "A" : null);
            if (document)
            {
                properties.Category = value;
            }
            else
            {
                properties.Title = value;
            }

            await Assert.That(document ? properties.Category : properties.Title).IsEqualTo(expected);
        }

        using (var reopened = EncryptedPackageEnvelope.Open(target))
        {
            await Assert.That(document ? reopened.PackageProperties.Category : reopened.PackageProperties.Title).IsEqualTo(expected);
        }

        await VerifyInsertionImage(target, name, codePage, existing, value);
    }

    /// <summary>Seeds the compound property stream with independent bytes.</summary>
    /// <param name="initial">The compound file.</param>
    /// <param name="document">Whether to initialize a document summary set.</param>
    /// <param name="name">The property-set stream name.</param>
    /// <param name="fixture">The serialized property set.</param>
    /// <returns>The asynchronous operation.</returns>
    private static async Task SeedInsertion(Stream initial, bool document, string name, byte[] fixture)
    {
        if (document)
        {
            using var initialize = EncryptedPackageEnvelope.Open(initial);
            initialize.PackageProperties.Title = "seed";
            initialize.PackageProperties.Category = "seed";
        }

        using var seed = EncryptedPackageEnvelope.Open(initial);
        await using var raw = document ? seed.StorageInfo.GetStreamInfo(name).GetStream(FileMode.Create, FileAccess.ReadWrite) : seed.StorageInfo.CreateStream(name).GetStream();
        await raw.WriteAsync(fixture);
    }

    /// <summary>Checks serialized category/title bytes, codepage and opaque property.</summary>
    /// <param name="target">The saved envelope.</param>
    /// <param name="name">The property-set stream name.</param>
    /// <param name="codePage">The expected property-set codepage.</param>
    /// <param name="existing">Whether the property existed before writing.</param>
    /// <param name="value">The written string.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task VerifyInsertionImage(Stream target, string name, int codePage, bool existing, string value)
    {
        using var reopened = EncryptedPackageEnvelope.Open(target);
        await using var raw = reopened.StorageInfo.GetStreamInfo(name).GetStream(FileMode.Open, FileAccess.Read);
        await using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);
        var image = copy.ToArray();
        var section = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(SectionPointerOffset));
        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(section + DwordSize));
        await VerifyWriteImage(image, section, count, codePage);
        await VerifyAnsiTitleImage(image, section, count, value);
        var label = value == "é" ? "accent" : "japanese";
        var path = Path.Combine(AppContext.BaseDirectory, $"cp{codePage}-insertion-{(name.Contains("Document", StringComparison.Ordinal) ? "category" : "title")}-{existing}-{label}.txt");
        var report = string.Create(CultureInfo.InvariantCulture, $"sha256={Convert.ToHexString(SHA256.HashData(image))}\nraw={Convert.ToHexString(image)}\n");
        await File.WriteAllTextAsync(path, report);
    }
}
