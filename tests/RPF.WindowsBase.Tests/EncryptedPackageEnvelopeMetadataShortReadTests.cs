// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks short caller reads while valid data-space metadata is being consumed.</summary>
public sealed class EncryptedPackageEnvelopeMetadataShortReadTests
{
    /// <summary>Short metadata reads are retried in the same sequence as native WPF.</summary>
    /// <param name="maximum">Maximum bytes returned by each metadata read.</param>
    /// <param name="expectedCalls">The native number of metadata read callbacks.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(1, 84)]
    [Arguments(8, 11)]
    [Arguments(63, 3)]
    [Arguments(64, 3)]
    [Arguments(511, 2)]
    public async Task ShortMetadataReadsMatchNativeCallbacks(int maximum, int expectedCalls)
    {
        const long nativePosition = 2696;
        const string encoded = "H4sIAAAAAAAACu2WQUoDMRSGv2m11F3dSOlKPEBPULpRdxZEwX2oowyFydDJxuN4BE+iR9CD2MgLSSltoRlBijQfZIbJ4v3zkuGbfLyffr6+Db5YY0ybhT2hszKX+eHoQds/L6y1Ydom/hXf1tqW38MwEofDHRqN4ZxrSgxzXmjCGcdZqLV0ww6O5CIfHdDhCoVBcU+FYkpO3SC/T+bypZz4KIZVX0nXU9d1hSHnkVv3FjMUz+Q7a13QWvYvNM1/IGdOTYGmpDk9ny9rGpsv3Pj75upPUFTR+YNf9C971Y1OSPwl4f+dvH+YjIAJhXOgpkbzhGHIpfORmKGgdI4abjV1OBPGun+d5AH2yg+Rr2GPAAwAAA==";
        await using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        await using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        await using var decoded = new MemoryStream();
        await gzip.CopyToAsync(decoded);
        await using var stream = new ShortReadStream(decoded.ToArray(), maximum);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.Position).IsEqualTo(nativePosition);
        await Assert.That(stream.MetadataCalls).IsEqualTo(expectedCalls);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Limits reads in the independently generated fixture's root mini stream.</summary>
    /// <param name="data">The compound file bytes.</param>
    /// <param name="maximum">The maximum number of bytes returned per metadata callback.</param>
    private sealed class ShortReadStream(byte[] data, int maximum) : MemoryStream(data, writable: false)
    {
        /// <summary>The offset at which the fixture's metadata payload begins.</summary>
        private const int MetadataOffset = 2560;

        /// <summary>Gets the number of metadata callbacks.</summary>
        internal int MetadataCalls { get; private set; }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (Position >= MetadataOffset)
            {
                MetadataCalls++;
                count = Math.Min(count, maximum);
            }

            return base.Read(buffer, offset, count);
        }

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            if (Position >= MetadataOffset)
            {
                MetadataCalls++;
                buffer = buffer[..Math.Min(buffer.Length, maximum)];
            }

            return base.Read(buffer);
        }
    }
}
