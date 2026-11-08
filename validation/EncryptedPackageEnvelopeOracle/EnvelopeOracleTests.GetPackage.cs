// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;

namespace EncryptedPackageEnvelopeOracle;

/// <summary>Observes package access before rights-management initialization.</summary>
public sealed partial class EnvelopeOracleTests
{
    /// <summary>Observes cached package stream invalidation after its directory entry is deleted.</summary>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    public async Task GetPackageAfterMarkerDeletion()
    {
        await using var stream = new MemoryStream();
        await stream.WriteAsync(CreateOpenFixture(RootStream, [FirstTransform]));
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        envelope.StorageInfo.DeleteStream(MarkerDirectoryName.TrimEnd('\0'));
        await Assert.That(envelope.StorageInfo.StreamExists(MarkerDirectoryName.TrimEnd('\0'))).IsFalse();
        var failure = await Assert.That(envelope.GetPackage).ThrowsExactly<FileFormatException>();
        await Assert.That(failure!.Message).IsEqualTo("Document does not contain a package.");
        await Assert.That(failure.HResult).IsEqualTo(unchecked((int)0x80131537));
        await Assert.That(failure.InnerException).IsNull();
        string[] observations =
        [
            $"type={failure!.GetType().FullName}",
            $"message={failure.Message}",
            FormattableString.Invariant($"hresult={failure.HResult:X8}"),
            $"inner={failure.InnerException}",
            $"readable={stream.CanRead}; writable={stream.CanWrite}",
        ];
        await File.WriteAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "get-package-deleted-observations.txt"), observations);
        envelope.Close();
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.CanWrite).IsTrue();
    }

    /// <summary>Repeated failed package access leaves envelope metadata and caller stream usable.</summary>
    /// <param name="writable">Whether the caller provides write access.</param>
    /// <returns>The asynchronous verification.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GetPackageWithoutProviderCanRepeatAndClose(bool writable)
    {
        const int attemptCount = 3;
        var bytes = CreateOpenFixture(RootStream, [FirstTransform]);
        await using var stream = new MemoryStream(bytes, writable);
        stream.Position = InitialPosition;
        using var envelope = EncryptedPackageEnvelope.Open(stream);
        var storage = envelope.StorageInfo;
        var rights = envelope.RightsManagementInformation;
        var observations = new List<string>();
        for (var attempt = 0; attempt < attemptCount; attempt++)
        {
            stream.Position = InitialPosition;
            var failure = await Assert.That(envelope.GetPackage).ThrowsExactly<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo("Stream transformation failed due to uninitialized data transform objects.");
            await Assert.That(failure.HResult).IsEqualTo(unchecked((int)0x80131509));
            await Assert.That(failure.InnerException).IsNull();
            observations.Add(FormattableString.Invariant($"attempt={attempt}; position={stream.Position}; length={stream.Length}; bytesEqual={bytes.AsSpan().SequenceEqual(stream.ToArray())}"));
            await Assert.That(stream.Position).IsEqualTo(InitialPosition);
            await Assert.That(stream.Length).IsEqualTo((long)bytes.Length);
            await Assert.That(bytes.AsSpan().SequenceEqual(stream.ToArray())).IsTrue();
            await Assert.That(rights.CryptoProvider).IsNull();
            await Assert.That(ReferenceEquals(storage, envelope.StorageInfo)).IsTrue();
            await Assert.That(storage.StreamExists(VisibleStream)).IsTrue();
            await Assert.That(envelope.FileOpenAccess).IsEqualTo(writable ? FileAccess.ReadWrite : FileAccess.Read);
            envelope.Flush();
        }

        envelope.Close();
        observations.Add(FormattableString.Invariant($"closed; position={stream.Position}; length={stream.Length}; bytesEqual={bytes.AsSpan().SequenceEqual(stream.ToArray())}"));
        await Assert.That(stream.Position).IsEqualTo(InitialPosition);
        await Assert.That(bytes.AsSpan().SequenceEqual(stream.ToArray())).IsTrue();
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.CanWrite).IsEqualTo(writable);
        var disposed = await Assert.That(envelope.GetPackage).ThrowsExactly<ObjectDisposedException>();
        await Assert.That(disposed!.Message).IsEqualTo("EncryptedPackageEnvelope object was disposed.");
        await Assert.That(disposed.ObjectName).IsEqualTo(string.Empty);
        await Assert.That(disposed.InnerException).IsNull();
        var output = Path.Combine(AppContext.BaseDirectory, $"get-package-{writable}-observations.txt");
        await File.WriteAllLinesAsync(output, observations);
    }
}
