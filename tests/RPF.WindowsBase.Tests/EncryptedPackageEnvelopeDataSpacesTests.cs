// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks DataSpaces initialization against independently assembled CFB v3 fixtures verified with WPF 10.0.13.</summary>
public sealed class EncryptedPackageEnvelopeDataSpacesTests
{
    /// <summary>Unused version and transform metadata does not prevent detection.</summary>
    /// <param name="shape">The independent fixture.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments("empty")]
    [Arguments("version-empty")]
    [Arguments("version-garbage")]
    [Arguments("version-valid")]
    [Arguments("version-valid-trailing")]
    [Arguments("map-valid")]
    [Arguments("map-valid-trailing")]
    [Arguments("both-valid")]
    [Arguments("info-garbage")]
    [Arguments("transform-garbage")]
    public async Task UnusedMetadataAndEmptyMapAllowDetection(string shape)
    {
        await using var stream = new MemoryStream(Fixture(shape), writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>The data space map is parsed before marker detection, even without Version.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task EmptyMapThrowsEndOfStreamAndLeavesCallerStreamOpen()
    {
        await using var stream = new MemoryStream(Fixture("map-empty"), writable: false);
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<EndOfStreamException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>An invalid map header fails with the native corruption exception.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task InvalidMapHeaderThrowsFileFormatAndLeavesCallerStreamOpen()
    {
        await using var stream = new MemoryStream(Fixture("map-garbage"), writable: false);
        await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<FileFormatException>();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Every stored data space definition is parsed even when no map references it.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MalformedUnreferencedDataSpaceDefinitionThrows()
    {
        await using var stream = new MemoryStream(Fixture("nested-info"), writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<FileFormatException>();
        await Assert.That(exception!.Message).IsEqualTo("File contains corrupted data.");
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Every stored transform requires its primary stream even when no map references it.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task MissingUnreferencedTransformPrimaryThrows()
    {
        await using var stream = new MemoryStream(Fixture("nested-transform"), writable: false);
        var exception = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<IOException>();
        await Assert.That(exception!.Message).IsEqualTo("Cannot open data stream.");
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Caller failures during DataSpaces reads retain their native exception contract.</summary>
    /// <param name="seek">Whether seek rather than read fails.</param>
    /// <param name="kind">The exception kind.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, 1)]
    [Arguments(false, 2)]
    [Arguments(true, 0)]
    [Arguments(true, 1)]
    [Arguments(true, 2)]
    public async Task DataSpacesCallerFailuresEscapeDirectly(bool seek, int kind)
    {
        const int unsupportedKind = 2;
        Exception expected = kind switch
        {
            0 => new InvalidOperationException(),
            1 => new IOException(),
            unsupportedKind => new NotSupportedException(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        await using var stream = new MetadataFailureStream(Fixture("both-valid"), seek, expected);
        Exception? actual = null;
        try
        {
            _ = EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream);
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        await Assert.That(actual).IsNotNull();
        await Assert.That(actual!.GetType()).IsEqualTo(expected.GetType());
        await Assert.That(actual.Message).IsEqualTo(expected.Message);
        await Assert.That(actual.HResult).IsEqualTo(expected.HResult);
        await Assert.That(actual.InnerException).IsNull();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Decodes independent, compressed CFB fixtures; no RPF storage writer is involved.</summary>
    /// <param name="shape">The metadata shape.</param>
    /// <returns>The complete compound file.</returns>
    private static byte[] Fixture(string shape)
    {
        var encoded = shape switch
        {
            "both-valid" => "H4sIAAAAAAAACu2WQUoDMRSGv2m11F3dSOlKPEBPULpRdxZEwX2oowyFydDJxuN4BE+iR9CD2MgLSSltoRlBijQfZIbJ4v3zkuGbfLyffr6+Db5YY0ybhT2hszKX+eHoQds/L6y1Ydom/hXf1tqW38MwEofDHRqN4ZxrSgxzXmjCGcdZqLV0ww6O5CIfHdDhCoVBcU+FYkpO3SC/T+bypZz4KIZVX0nXU9d1hSHnkVv3FjMUz+Q7a13QWvYvNM1/IGdOTYGmpDk9ny9rGpsv3Pj75upPUFTR+YNf9C971Y1OSPwl4f+dvH+YjIAJhXOgpkbzhGHIpfORmKGgdI4abjV1OBPGun+d5AH2yg+Rr2GPAAwAAA==",
            "empty" => "H4sIAAAAAAAACu2UMQrCQBBFXxIM2GkjYiUexEp70ROEGCwEE3Qbj+MRPIkeQQ9iRnZJQrCJsVnFfTA77MD+2Q/DXC/92+k8uvPClIBcuoS1mleEoQd+cc9FpCyL46d4iEheC8d/sSQlRTFmzg7FniNtGNDxSq1qNzQQ6EMvDyBkRoQiYkVGREzCoUX/IZ7pr+V0fudNfV9p17FxnaFIWLMwv9gSsSFp1JrgV/4/6W8bCyPn+CJsz58DqzwBhz0zFgAKAAA=",
            "info-garbage" => "H4sIAAAAAAAACu3UMQrCMBTG8X9bLLjVRUQcxIM46eAmeoJQq4PQFs3icTyCJ9Ej6EFsJKUtQYe2btr+IIFkeC8fhHe79u7ny/DBmykOieriGndWtlIe2Nk5UUrl16r1U55KqcRYrWZZEREhGTMnRHLgRB19OlZeq5gNJRy96eEBuMwQSARrYgQ+Acca/QdYaX87r1uBOa90aj9NHSMJ2LBMX7FHsCMorTXBLvJrdft/pl8QsiWqmGX0RX/NM97Saq6q/6XFX3oBy+7LYAAKAAA=",
            "map-empty" => "H4sIAAAAAAAACu2UPQrCQBCFvyQYsNNGJJV4ECstBdETLDFYCCboNh7HI3gSPYIexKzskoSgRRIE8Wc/mIWdYt48GN751L0cjsGVB0Z4pKqNX+o5WRk64Gb/VCmVt5Xlq7gppdJSWf6LOTExkgETNki27GlCj5aTzyqyoQJPPzo8AJ8xAolgQYIgJGLXQL+PY/TdfG4NynmlXYfGdYIkYsnMbLFGsCKqnDXELfxrmuo/u58iSGo6geBF/TeemuUDqX1oFn6RO0ipiYIACgAA",
            "map-garbage" => "H4sIAAAAAAAACu3UMQrCMBTG8X9bLLjVRaSTeBAnHQXRE4RaHARbNIvH8QieRI+gB7GRhLYUHdq6afODBJLhvXwQ3u06uJ8v4YM3Uzwy1cev3Dn5MgJw83OmlCqulfVTnkqprLKsblmRkCAZM2eP5MCJNob0nKJWORtqeHrTwwPwmSGQCNakCCJiji36j3BMf7eo20B1XunUkUmdIonZsDSv2CHYEtfWmuCW+bW2/T/TLxCkDZNA+EV/Lai8xequxh/N4h+9AF0vWxwACgAA",
            "map-valid-trailing" => "H4sIAAAAAAAACu2UQQqCUBCGP5WkaFObCFfRQVrVMog6wcOkRZBSbjpOR+gkdYQ6iE48UZFaqO1KP5gHbxbzzw/Df78NH5er8+SNGRax9LALPSOthAGY6T8WkawtLT9FJCJxoVqaxRofn5AJCw6EHDlThxEdI5uVZ0MJln50eAA2cxQhig0BChePUw39MUaib2ZzK1DMK+3aTVwHhHhsWSVb7FHs8EpnTTFz/5q6+p/ulyiCik7A+UJf0y/s0tJcuukdSBxVvrkW/oYXpow/EgAKAAA=",
            "map-valid" => "H4sIAAAAAAAACu3UMQrCMBTG8X9bLLrpItJJPIiTjoLoCUItDoIWzeJxPIIn0SPoQWwkoSlBh7Zu0v4ggWR4Lx+Ed78NHpdr9OTDlIBM9QidOy9fRh/8/Jwppey1av2Vl1Iqc1arWVYcOCAZM2eP5MiZOoZ0PFurmA0lAr3p4QGEzBBIBGtSBDEJpxr9R3imv2/rVuDOK506NqlTJAkbluYVOwRbktJaE/wiv1a3/3f6BYK0YhKIfuivdZ23tJrL/oMWjfQG2t296QAKAAA=",
            "transform-garbage" => "H4sIAAAAAAAACu3UPQ6CMBiA4ReIJG64GGMcjAdx0sHNqBdoEB2MQIDF43gET6JH0INITRsgxAVwU3mSNm2H7ydpvtu1dz9fhg/eTLFIZRe79GZkS3PAzO6plDJ/lq2v8pRSpqXV+i8rAgISxszxSYg40USfjpHHKmZDBUttangANjMECYI1IQIXj7hB/gGGzm/mcWsozyvVtau7Dknw2LLUVRwQ7PEqY00wi/6Vpvk3RAh8YnYERBxZ4OtzPaMP8itOqZbW/6r7X1r8pBfSK93TAAoAAA==",
            "version-empty" => "H4sIAAAAAAAACu3UzQqCQBDA8b9KQje7RHSKHqRT3aOgu9gSEWjoXnqcHqEnqUeoB8kNFxXpYhZEH/uDWdg9zOzAMKdj57w/9C/cGeGQqjZu5c3KQ/PAzu+pUqp4VsZXuSql0koY/2VGRIRkwIQQScyOJrq0rCJXuRtqONmRLQ/AZYyPxGfOFp8AQdKgfg9L17eLvA+o7qus60B3vUUiWDLVv9jgs0LU5hpil/1nmtZfIIhJWBMR0pz3Yv03jprxgZ4YOYPfcQPueb5BAAoAAA==",
            "version-garbage" => "H4sIAAAAAAAACu3UTQqCQBiA4VcloZ1tIlpFB2lV+yhoLzZEBCrqpuN0hE5SR6iD5MRMatLGdFf6wAzMwHw/MHzXy+B2Oo/vfJhhkco+dunOyJbmgJmdUyllfi07P+UhpUxLq9MuKwICEiYs8EmIOFLHkJ6RxypmQwVLbWp4ADZzXBJc1oS4eAjiGvlHGDq/mcf9Qnleqa493XVIgmDLUldxwGWHqIw1xSz6V+rm3yCIiNkT4FOf0yD/6927lk57NfhyHf7HE/v/bN8ACgAA",
            "version-valid-trailing" => "H4sIAAAAAAAACu2WQYrCMBSGv1ZGcKcbGVyJB/AE4kZdDg4juC9apQiN2Gw8jkeYk+gRZg5inyQ0UkTQuhGxH7yEZPH+PHjvJ4d942/32/rngj4VUqlRzd15WVjq4GfnVETctZS8FEcRSXNR8l78oFBo2oyI0WzYUoQmH57LdfaGG1TMYswDqDIkQBMwYU3AjJCkgP4nntX3Xd47yPuVqXpmq16jCZnzbV+xImBJeDNXB/9cv6Go/pSQDQkRipji1B/QN4yz3fl3yXvSA76I7AwoEhQLNF0Gth/NXEbEtke7VyfV/QlMSHp8oINLeCInMY/BVgAKAAA=",
            "version-valid" => "H4sIAAAAAAAACu2WQQrCMBBFXysK7nQj4ko8gCcQN+pOQRTcF61ShEZsNh7HI3gSPYIexEYSGikiaF0p9sEkJIv5GZj55HSsnveHxoUHuhSIVZlS6s5JwlABNznHSil7rXJ+iqtSKk5Fzn8xQSCQNBkQItmyIws1io7NdfeGFxT0os0DKNHHQ+IxZYPHHJ8og34dx+i7Nu8bpP1KVz03VW+Q+CwYm1es8Vjhv8zVwr3Xr8mqP8NnS0SAICQ7lQ/0NcNkt/6d8590gBGBmQFBhGCJpE3P9KOey4DQ9Gj76aTaP8G7s5/DV3EDem46YAAKAAA=",
            "nested-info" => "H4sIAAAAAAAACu2UOwrCQBRFT4wKNhIbEbEQF2IhWtiJriBotAgkIaZxOS7BlegSdCFmZIYkiBb5YCOZA29gpnh37nzu7dq7ny/DBx9MMYlFh/bbmpGUwgIzmcdCiHRZaP6KpxCikdxhWpr6sMbHJ2LMAo+IkBNl6NMy0l5ZNuTQlIN8dECbOTYRNhsCbLY4HEvoDzCUvmwn86gI73klXW+V64AIhx0rtQsXmwNObq8Jjcy/pKz+t/slHnv8gl5GiX+JOteS+jNCfFwcPKrQreBfYlVS0/wanff1Rv8oas0LWwq3XAAMAAA=",
            "nested-transform" => "H4sIAAAAAAAACu3UTQ7BQBjG8X99NLERNiJiIQ5iISzsBBeYVFmIVqobx3EEJ+EIHISRmbTS2FS78BHzS6ZpZ/E+ffvxno718/7QuvCkR5GbrGAn9qxoaTUoRtc3KWW8LY2fcpVSFqJ3GC/jf0zw8QnpMMQjJGBHFg3KVlzrMRtSlNRBfXSAzQBBiGDKBoGDyzZDfhNL56tyah69IjmvVNeO7npDiMucsb6LFYIlbmqtLoVH/0rW/BkBAo8tC3wC1ozw9Plr2lH/in6uGfP7BPiscPHIo5rIz9O/8VnvmTLGtzL/H3/tDvMQRjgADAAA",
            _ => throw new ArgumentException("Unknown fixture.", nameof(shape)),
        };
        using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }

    /// <summary>Injects failures only after the compound header and initial directory have been read.</summary>
    /// <param name="bytes">The complete metadata fixture.</param>
    /// <param name="failSeek">Whether seeking fails.</param>
    /// <param name="failure">The callback exception.</param>
    private sealed class MetadataFailureStream(byte[] bytes, bool failSeek, Exception failure) : Stream
    {
        /// <summary>The root mini stream payload after both directory sectors and the mini FAT.</summary>
        private const long MetadataOffset = 2560;

        /// <summary>The caller-owned bytes.</summary>
        private readonly MemoryStream _inner = new(bytes, writable: false);

        /// <inheritdoc/>
        public override bool CanRead => _inner.CanRead;

        /// <inheritdoc/>
        public override bool CanSeek => _inner.CanSeek;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => _inner.Length;

        /// <inheritdoc/>
        public override long Position { get => _inner.Position; set => _ = Seek(value, SeekOrigin.Begin); }

        /// <inheritdoc/>
        public override void Flush() => _inner.Flush();

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (!failSeek && _inner.Position >= MetadataOffset)
            {
                throw failure;
            }

            return _inner.Read(buffer, offset, count);
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin)
        {
            var target = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _inner.Position + offset,
                SeekOrigin.End => _inner.Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin)),
            };
            if (failSeek && target >= MetadataOffset)
            {
                throw failure;
            }

            return _inner.Seek(offset, origin);
        }

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
