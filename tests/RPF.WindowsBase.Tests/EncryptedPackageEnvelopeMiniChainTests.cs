// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Packaging;
using System.Runtime.InteropServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native metadata behavior when a mini-sector allocation link is malformed.</summary>
public sealed class EncryptedPackageEnvelopeMiniChainTests
{
    /// <summary>Malformed mini-sector links expose the native parser errors and positions.</summary>
    /// <param name="nextSector">The first version-stream mini-sector link.</param>
    /// <param name="expectedPosition">The native caller stream position.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(0, 2572L)]
    [Arguments(100, 2624L)]
    [Arguments(-1, 2624L)]
    public async Task MalformedMiniSectorLinkMatchesNativeError(int nextSector, long expectedPosition)
    {
        var bytes = Fixture();
        SetNext(bytes, nextSector);
        await using var stream = new MemoryStream(bytes, writable: false);
        if (nextSector == 0)
        {
            var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<FileFormatException>();
            await Assert.That(error!.Message).IsEqualTo("File contains data in format version (60,0), but the software can only read that data in format version (1,0) or lower.");
        }
        else if (nextSector > 0)
        {
            var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<EndOfStreamException>();
            await Assert.That(error!.Message).IsEqualTo("Unable to read beyond the end of the stream.");
        }
        else
        {
            var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<COMException>();
            await Assert.That(error!.HResult).IsEqualTo(unchecked((int)0x80030109));
        }

        await Assert.That(stream.Position).IsEqualTo(expectedPosition);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>An early end marker causes native WPF to read the next physical mini sector.</summary>
    /// <param name="poison">Whether to replace that sector with invalid version data.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EarlyEndUsesFollowingPhysicalMiniSector(bool poison)
    {
        const int endOfChain = -2;
        const int nextSectorOffset = 2624;
        const int miniSectorSize = 64;
        const long poisonedPosition = 2636;
        const long validPosition = 2696;
        var bytes = Fixture();
        SetNext(bytes, endOfChain);
        if (poison)
        {
            bytes.AsSpan(nextSectorOffset, miniSectorSize).Fill(byte.MaxValue);
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        if (poison)
        {
            var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(error!.ParamName).IsEqualTo("major");
            await Assert.That(stream.Position).IsEqualTo(poisonedPosition);
        }
        else
        {
            await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
            await Assert.That(stream.Position).IsEqualTo(validPosition);
        }

        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Changes the first mini FAT entry in the independent fixture.</summary>
    /// <param name="bytes">The compound file bytes.</param>
    /// <param name="sector">The replacement next-sector value.</param>
    private static void SetNext(byte[] bytes, int sector)
    {
        const int miniFatOffset = 2048;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(miniFatOffset), sector);
    }

    /// <summary>Decodes the independently constructed valid metadata fixture.</summary>
    /// <returns>The compound file bytes.</returns>
    private static byte[] Fixture()
    {
        const string encoded = "H4sIAAAAAAAACu2WQUoDMRSGv2m11F3dSOlKPEBPULpRdxZEwX2oowyFydDJxuN4BE+iR9CD2MgLSSltoRlBijQfZIbJ4v3zkuGbfLyffr6+Db5YY0ybhT2hszKX+eHoQds/L6y1Ydom/hXf1tqW38MwEofDHRqN4ZxrSgxzXmjCGcdZqLV0ww6O5CIfHdDhCoVBcU+FYkpO3SC/T+bypZz4KIZVX0nXU9d1hSHnkVv3FjMUz+Q7a13QWvYvNM1/IGdOTYGmpDk9ny9rGpsv3Pj75upPUFTR+YNf9C971Y1OSPwl4f+dvH+YjIAJhXOgpkbzhGHIpfORmKGgdI4abjV1OBPGun+d5AH2yg+Rr2GPAAwAAA==";
        using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }
}
