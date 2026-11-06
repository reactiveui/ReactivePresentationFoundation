// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.IO.Packaging;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native map-key comparison failures before encrypted-marker existence lookup.</summary>
public sealed class EncryptedPackageEnvelopeMapLookupTests
{
    /// <summary>The root storage reference fixture.</summary>
    private const string RootShape = "root";

    /// <summary>The single storage reference fixture.</summary>
    private const string StorageShape = "storage";

    /// <summary>The nested storage reference fixture.</summary>
    private const string NestedStorageShape = "nested-storage";

    /// <summary>The single path storage reference fixture.</summary>
    private const string StoragePathShape = "storage-path";

    /// <summary>Mixed reference kinds fail while the mapping is inserted.</summary>
    /// <param name="shape">The native entry order.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("mixed-storage-stream")]
    [Arguments("mixed-stream-storage")]
    public async Task MixedMapReferenceKindsPreserveNativeInsertionFailure(string shape)
    {
        await using var stream = new MemoryStream(NativeFixture(shape), writable: false);
        var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("Failed to compare two elements in the array.");
        await Assert.That(error.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(error.InnerException!.Message).IsEqualTo("Cannot compare different types.");
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Case-insensitive duplicate stream references overwrite rather than reject the entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateStreamReferencesAllowDetection()
    {
        await using var stream = new MemoryStream(NativeFixture("duplicate-stream"), writable: false);
        await Assert.That(EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Storage-reference keys fail comparison to the stream reference used by detection.</summary>
    /// <param name="shape">The independently generated native map shape.</param>
    /// <param name="position">The native final stream position.</param>
    /// <param name="markerPresent">Whether the root contains the encrypted marker.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(RootShape, 2100L, true)]
    [Arguments(StorageShape, 2128L, true)]
    [Arguments(NestedStorageShape, 2148L, true)]
    [Arguments(StoragePathShape, 2140L, true)]
    [Arguments(RootShape, 2100L, false)]
    [Arguments(StorageShape, 2128L, false)]
    [Arguments(NestedStorageShape, 2148L, false)]
    [Arguments(StoragePathShape, 2140L, false)]
    public async Task StorageMapKeysPreserveNativeComparisonFailure(string shape, long position, bool markerPresent)
    {
        var bytes = NativeFixture(shape);
        if (!markerPresent)
        {
            var offset = bytes.AsSpan().IndexOf(Encoding.Unicode.GetBytes("EncryptedPackage\0"));
            _ = Encoding.Unicode.GetBytes("OtherPackage0000\0", bytes.AsSpan(offset));
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        var error = await Assert.That(() => EncryptedPackageEnvelope.IsEncryptedPackageEnvelope(stream)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("Failed to compare two elements in the array.");
        await Assert.That(error.InnerException).IsTypeOf<ArgumentException>();
        await Assert.That(error.InnerException!.Message).IsEqualTo("Cannot compare different types.");
        await Assert.That(((ArgumentException)error.InnerException).ParamName).IsNull();
        await Assert.That(stream.Position).IsEqualTo(position);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Decodes native OLE fixtures containing independently serialized map references.</summary>
    /// <param name="shape">The reference path shape.</param>
    /// <returns>The native compound file bytes.</returns>
    private static byte[] NativeFixture(string shape)
    {
        var encoded = shape switch
        {
            "mixed-storage-stream" => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUZCisUdL7vm3WVkBjIPQIVAtiaDbS0A2p7KkMIQwJAIFMkGkulAPiGgxMDEyIRU7hDjZuTyio3BBWhTCRAHA10AsjmVoZgE/0sAS0CY3cw41Dw44QD2N8z/yHKYtvsC6QKi7ZcC+h85PonVtwSpTGeChskoGHmAAxr/Hkj1uxA4XeYDU2MpQy4wRYLKBVCeUABiX4ZMILsYSOYB8ydm6g1BaiMoEJG/iTFzFNAOAACo5pyuAAoAAA==",
            "mixed-stream-storage" => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUZCisUdL7vm3WVkBjIPQIVAtiaDbS0A2p7KkMIQwJAIFMkGkulAPiGgxMDEyIRU7hDjZuTyio3BBWhTCRAHA10AsjmVoZgE/0sAS0CY3cw41Hx47wD2N8z/yHKYtvsC6QKi7ZcC+h85PonVtwSpTGeChskoGHmAAxr/IUh1uwIR+RKkxpchE5hXioFkHlAMMyV7ILUZhMBpPR8oXsqQC5QDlTXFULsImTMKaAcAaMQskgAKAAA=",
            "duplicate-stream" => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUZCisUdL7vm3WVkBjIPQIVAtiaDbS0A2p7KkMIQwJAIFMkGkulAPiGgxMDEyIRU7hDjZuTyio3BBWhTCRAHA10AsjmVoZgE/0sAS0CY3cw41Dw44QD2N8z/yHKYtvsC6QKi7ZcC+h85PonVtwGpTGeChskoGHmAAxr/IUh1uwIR+RKkxpchE5hXioFkHlAMMyWjm5mKYWYByWaOAuoCAApk94cACgAA",
            RootShape => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUYCagVEHla75t1lZAayHaBiIFuTwbYWAG1PZUhhCGBIBIpkA8l0IJ8QUGJgYmRCKneIcTNyecXG4AK0qQSIg4EuANmcylBMgv8lgCUgzG5mHGo2aD4A+xvmf2Q5TNt9gXQB0fZLAf2PHJ/E6jNBCotRMHIBB7QO14GmBwUg9mXIBOaBYiCZB8yDmCl0FAwfAABrR7spAAoAAA==",
            StorageShape => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUYCag1cnlW75t1lZAayG6BiIFuTwbYWAG1PZUhhCGBIBIpkA8l0IJ8QUGJgYmRCKneIcTNyecXG4AK0qQSIg4EuANmcylBMgv8lgCUgzG5mAv6G0chymLb7AukCou2XAvofOT6J1ReAVKaP5vuRCzigacADqX4XAqfLfGBqLGXIBaZIULkAyhMKQOzLkAlkFwPJPGD+xEy9o2BoAQDkIOIZAAoAAA==",
            NestedStorageShape => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUYCagVEHla75t1lZAayG6BiIFuTwbYWAG1PZUhhCGBIBIpkA8l0IJ8QUGJgYmRCKneIcTNyecXG4AK0qQSIg4EuANmcylBMgv8lgCUgzG5mHGo2aD4A+xvmf2Q5TNt9gXQB0fZLAf2PHJ/E6ktBKtNH8/3IBRzQNBDDgKjPhcDpMh+YGksZcoEpElQuFEPluIA4AJo3QWIKQOzLkAlkFwPJPKA4ZooeBYMXAAClh4XmAAoAAA==",
            StoragePathShape => "H4sIAAAAAAACCrtwXvDBwo1SDxnQgB0DM8O//5wMbEhijFAMBgIMDExQ/r/////DhP+PgiEF/gLxPyQ8CkYWCGLIB8ISBgUGV4Y8IF3EUMlAChBjYIXneUYCagVEHla75t1lZAayG6BiIFuTwbYWAG1PZUhhCGBIBIpkA8l0IJ8QUGJgYmRCKneIcTNyecXG4AK0qQSIg4EuANmcylBMgv8lgCUgzG5mHGo2aD4A+xvmf2Q5TNt9gXQB0fZLAf2PHJ/E6otBKtNH8/3IBRzQNBCCVL/LgdNlPjA1ljLkAlMkqFwoBqaYAGieBOUPBSD2ZcgEsouBZB5QHDMlj4LBDwAY8un6AAoAAA==",
            _ => throw new ArgumentOutOfRangeException(nameof(shape)),
        };
        using var compressed = new MemoryStream(Convert.FromBase64String(encoded), writable: false);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        using var decoded = new MemoryStream();
        gzip.CopyTo(decoded);
        return decoded.ToArray();
    }
}
