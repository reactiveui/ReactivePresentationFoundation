// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Text;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes native property-set origin header handling.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Checks native writes for a Macintosh origin header.</summary>
    /// <param name="codePage">The property-set codepage.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments(437)]
    [Arguments(936)]
    [Arguments(1250)]
    [Arguments(9_999)]
    [Arguments(65_000)]
    public Task MacintoshOriginCodepage(int codePage) => VerifyOriginCodepage(codePage, 0x00010000);

    /// <summary>Checks native writes for a zero origin header.</summary>
    /// <param name="codePage">The property-set codepage.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments(437)]
    [Arguments(936)]
    [Arguments(1250)]
    [Arguments(9_999)]
    [Arguments(65_000)]
    public Task ZeroOriginCodepage(int codePage) => VerifyOriginCodepage(codePage, 0);

    /// <summary>Checks insertion and replacement under a selected origin header.</summary>
    /// <param name="codePage">The source codepage.</param>
    /// <param name="origin">The input SystemIdentifier.</param>
    /// <returns>The asynchronous observation.</returns>
    private static async Task VerifyOriginCodepage(int codePage, uint origin)
    {
        const string summary = "\u0005SummaryInformation";
        const uint opaqueStringId = 100;
        var report = new StringBuilder();
        foreach (var existing in new[] { false, true })
        {
            foreach (var value in new[] { "ASCII", "é", "日本語", "A\0B" })
            {
                var fixture = CreateAlternateCodepageFixture(codePage);
                BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(DwordSize), origin);
                if (!existing)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(fixture.AsSpan(FirstPropertyOffset + EntrySize), opaqueStringId);
                }

                await using var target = new MemoryStream();
                target.Write(CreateOpenFixture(RootStream, [FirstTransform]));
                using (var seed = EncryptedPackageEnvelope.Open(target))
                {
                    await using var stream = seed.StorageInfo.CreateStream(summary).GetStream();
                    await stream.WriteAsync(fixture);
                }

                var expected = value switch { "é" => "�", "A\0B" => "A", _ => value };
                using (var envelope = EncryptedPackageEnvelope.Open(target))
                {
                    await Assert.That(envelope.PackageProperties.Title).IsEqualTo(existing ? "A" : null);
                    envelope.PackageProperties.Title = value;
                    await Assert.That(envelope.PackageProperties.Title).IsEqualTo(expected);
                }

                using (var reopened = EncryptedPackageEnvelope.Open(target))
                {
                    await Assert.That(reopened.PackageProperties.Title).IsEqualTo(expected);
                }

                await RecordOriginImage(target, codePage, origin, existing, value, report);
            }
        }

        await File.WriteAllTextAsync(Path.Combine(AppContext.BaseDirectory, $"codepage-origin-{origin:X8}-{codePage}.txt"), report.ToString());
    }

    /// <summary>Records and verifies the native serialized image.</summary>
    /// <param name="target">The saved envelope.</param>
    /// <param name="codePage">The expected codepage.</param>
    /// <param name="origin">The expected origin header.</param>
    /// <param name="existing">Whether the title existed.</param>
    /// <param name="value">The written title.</param>
    /// <param name="report">The observation report.</param>
    /// <returns>The asynchronous verification.</returns>
    private static async Task RecordOriginImage(Stream target, int codePage, uint origin, bool existing, string value, StringBuilder report)
    {
        using var reopened = EncryptedPackageEnvelope.Open(target);
        await using var raw = reopened.StorageInfo.GetStreamInfo("\u0005SummaryInformation").GetStream(FileMode.Open, FileAccess.Read);
        await using var copy = new MemoryStream();
        await raw.CopyToAsync(copy);
        var image = copy.ToArray();
        var section = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(SectionPointerOffset));
        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(section + DwordSize));
        var actualOrigin = BinaryPrimitives.ReadUInt32LittleEndian(image.AsSpan(DwordSize));
        _ = report.AppendLine(CultureInfo.InvariantCulture, $"existing={existing} value={Convert.ToHexString(Encoding.Unicode.GetBytes(value))} origin={actualOrigin:X8}");
        _ = report.AppendLine(CultureInfo.InvariantCulture, $"sha256={Convert.ToHexString(SHA256.HashData(image))} raw={Convert.ToHexString(image)}");
        await Assert.That(actualOrigin).IsEqualTo(origin);
        await VerifyWriteImage(image, section, count, codePage);
        await VerifyAnsiTitleImage(image, section, count, value);
    }
}
