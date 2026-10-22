// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

namespace RPF.Signing.Tests;

/// <summary>Checks ZIP signature integrity and archive preservation.</summary>
public sealed class JetBrainsZipSignatureTests
{
    /// <summary>Small stored payload size.</summary>
    private const int SmallPayloadSize = 100;

    /// <summary>Stored payload offset.</summary>
    private const int PayloadOffset = 41;

    /// <summary>Directory offset distance from end.</summary>
    private const int DirectoryOffsetFromEnd = 6;

    /// <summary>Signing footer size.</summary>
    private const int BlockFooterSize = 24;

    /// <summary>Signing header size.</summary>
    private const int BlockHeaderSize = 8;

    /// <summary>Checks the signature behavior described by the test name.</summary>
    /// <returns>The test task.</returns>
    /// <param name="length">Payload length.</param>
    [Test]
    [Arguments(23)]
    [Arguments(1_048_577)]
    public async Task SignAsyncRoundTripPreservesContent(int length)
    {
        using var fixture = new ArchiveFixture(length);
        using var provider = new FixtureSigningProvider();
        var certificate = await provider.GetCertificateAsync(CancellationToken.None);
        await JetBrainsZipSignature.SignAsync(fixture.Input, fixture.Output, provider, certificate);
        JetBrainsZipSignature.Verify(fixture.Output, certificate.Certificate);
        await using var zip = await ZipFile.OpenReadAsync(fixture.Output);
        await using var stream = await zip.GetEntry("payload.bin")!.OpenAsync();
        await using var content = new MemoryStream();
        await stream.CopyToAsync(content);
        await Assert.That(content.ToArray().SequenceEqual(fixture.Payload)).IsTrue();
    }

    /// <summary>Checks the signature behavior described by the test name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task VerifyWrongCertificateRejectsArchive()
    {
        using var fixture = new ArchiveFixture(SmallPayloadSize);
        using var provider = new FixtureSigningProvider();
        using var other = new FixtureSigningProvider();
        var certificate = await provider.GetCertificateAsync(CancellationToken.None);
        var otherCertificate = await other.GetCertificateAsync(CancellationToken.None);
        await JetBrainsZipSignature.SignAsync(fixture.Input, fixture.Output, provider, certificate);
        await Assert.That(() => JetBrainsZipSignature.Verify(fixture.Output, otherCertificate.Certificate)).Throws<CryptographicException>();
    }

    /// <summary>Checks the signature behavior described by the test name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task VerifyUnsignedArchiveRejectsArchive()
    {
        using var fixture = new ArchiveFixture(SmallPayloadSize);
        using var provider = new FixtureSigningProvider();
        var certificate = await provider.GetCertificateAsync(CancellationToken.None);
        await Assert.That(() => JetBrainsZipSignature.Verify(fixture.Input, certificate.Certificate)).Throws<CryptographicException>();
    }

    /// <summary>Checks the signature behavior described by the test name.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task VerifyAlteredPayloadRejectsArchive()
    {
        using var fixture = new ArchiveFixture(SmallPayloadSize);
        using var provider = new FixtureSigningProvider();
        var certificate = await provider.GetCertificateAsync(CancellationToken.None);
        await JetBrainsZipSignature.SignAsync(fixture.Input, fixture.Output, provider, certificate);
        var bytes = await File.ReadAllBytesAsync(fixture.Output);
        bytes[PayloadOffset] ^= 1; // Stored payload begins after the 30-byte header and 11-byte filename.
        await File.WriteAllBytesAsync(fixture.Output, bytes);
        await Assert.That(() => JetBrainsZipSignature.Verify(fixture.Output, certificate.Certificate)).Throws<CryptographicException>();
    }

    /// <summary>Checks the signature behavior described by the test name.</summary>
    /// <returns>The test task.</returns>
    /// <param name="footer">Whether to corrupt the footer.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VerifyInvalidBlockLengthRejectsArchive(bool footer)
    {
        using var fixture = new ArchiveFixture(SmallPayloadSize);
        using var provider = new FixtureSigningProvider();
        var certificate = await provider.GetCertificateAsync(CancellationToken.None);
        await JetBrainsZipSignature.SignAsync(fixture.Input, fixture.Output, provider, certificate);
        var bytes = await File.ReadAllBytesAsync(fixture.Output);
        var central = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(bytes.Length - DirectoryOffsetFromEnd)));
        var length = BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(central - BlockFooterSize));
        var offset = footer ? central - BlockFooterSize : central - checked((int)length) - BlockHeaderSize;
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(offset), long.MaxValue);
        await File.WriteAllBytesAsync(fixture.Output, bytes);
        await Assert.That(() => JetBrainsZipSignature.Verify(fixture.Output, certificate.Certificate)).Throws<InvalidDataException>();
    }

    /// <summary>Appends a second signer while retaining the first signature.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task SignAsyncAppendPreservesBothSignatures()
    {
        using var fixture = new ArchiveFixture(SmallPayloadSize);
        using var first = new FixtureSigningProvider();
        using var second = new FixtureSigningProvider();
        var firstCertificate = await first.GetCertificateAsync(CancellationToken.None);
        var secondCertificate = await second.GetCertificateAsync(CancellationToken.None);
        await JetBrainsZipSignature.SignAsync(fixture.Input, fixture.Output, first, firstCertificate);
        var appended = Path.ChangeExtension(fixture.Output, ".appended.zip");
        await JetBrainsZipSignature.SignAsync(fixture.Output, appended, second, secondCertificate);
        JetBrainsZipSignature.Verify(appended, firstCertificate.Certificate);
        JetBrainsZipSignature.Verify(appended, secondCertificate.Certificate);
        await Assert.That(new FileInfo(appended).Length).IsGreaterThan(new FileInfo(fixture.Output).Length);
    }

    /// <summary>Owns isolated archive files.</summary>
    private sealed class ArchiveFixture : IDisposable
    {
        /// <summary>Owns isolated archive fixture data.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"RpfZipTests-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="ArchiveFixture"/> class.</summary>
        /// <param name="length">Payload length.</param>
        public ArchiveFixture(int length)
        {
            _ = Directory.CreateDirectory(_directory);
            Payload = new byte[length];
            RandomNumberGenerator.Fill(Payload);
            using var zip = ZipFile.Open(Input, ZipArchiveMode.Create);
            using var stream = zip.CreateEntry("payload.bin", CompressionLevel.NoCompression).Open();
            stream.Write(Payload);
        }

        /// <summary>Gets the archive fixture data.</summary>
        public string Input => Path.Combine(_directory, "input.zip");

        /// <summary>Gets the archive fixture data.</summary>
        public string Output => Path.Combine(_directory, "signed.zip");

        /// <summary>Gets the archive fixture data.</summary>
        public byte[] Payload { get; }

        /// <summary>Owns isolated archive fixture data.</summary>
        public void Dispose()
        {
            var root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var target = Path.GetFullPath(_directory);
            if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(target).StartsWith("RpfZipTests-", StringComparison.Ordinal))
            {
                return;
            }

            Directory.Delete(target, recursive: true);
        }
    }
}
