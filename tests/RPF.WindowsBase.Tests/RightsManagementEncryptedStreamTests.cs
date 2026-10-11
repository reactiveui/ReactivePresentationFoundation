// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Security.RightsManagement;
using MS.Internal.IO.Packaging.CompoundFile;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the decrypting stream over a base stream that holds a length prefix and encrypted blocks.</summary>
public sealed class RightsManagementEncryptedStreamTests
{
    /// <summary>The multiplier of the test pattern.</summary>
    private const int PatternStep = 31;

    /// <summary>The offset of the test pattern.</summary>
    private const int PatternOffset = 7;

    /// <summary>A length that crosses several windows.</summary>
    private const int LargeLength = 10_000;

    /// <summary>A length that crosses one window boundary.</summary>
    private const int MediumLength = 5000;

    /// <summary>The extra room of a read buffer.</summary>
    private const int Spare = 10;

    /// <summary>The position of the patch.</summary>
    private const int PatchPosition = 4093;

    /// <summary>The first position that the read-back window covers.</summary>
    private const int WindowStart = 4090;

    /// <summary>The size of the read-back window.</summary>
    private const int WindowLength = 12;

    /// <summary>The length that the stream is written with and then cut to.</summary>
    private const int ShortenFrom = 100;

    /// <summary>The length that the stream is shortened to.</summary>
    private const int ShortenTo = 20;

    /// <summary>The number of blocks that the shortened length needs.</summary>
    private const int ShortenBlocks = 2;

    /// <summary>The offset of the patch inside the read-back window.</summary>
    private const int PatchInWindow = 3;

    /// <summary>The number of patch bytes.</summary>
    private const int PatchLength = 5;

    /// <summary>Written data is stored as a length prefix and encrypted blocks, and reads back in full.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrittenDataRoundTripsThroughTheBaseStream()
    {
        var data = Pattern(LargeLength);
        var storage = new MemoryStream();
        using var provider = CreateProvider(ContentRight.Owner);
        await using (var stream = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider))
        {
            stream.Write(data, 0, data.Length);
            await Assert.That(stream.Length).IsEqualTo(data.Length);
        }

        var blocks = (data.Length + RightsManagementFakeClient.FakeBlockSize - 1) / RightsManagementFakeClient.FakeBlockSize * RightsManagementFakeClient.FakeBlockSize;
        await Assert.That(storage.Length).IsEqualTo(RightsManagementEncryptedStream.PrefixLength + blocks);
        var raw = storage.ToArray();
        await Assert.That(BinaryPrimitives.ReadUInt64LittleEndian(raw)).IsEqualTo((ulong)data.Length);
        await Assert.That(raw[RightsManagementEncryptedStream.PrefixLength]).IsEqualTo((byte)(data[0] + RightsManagementFakeClient.FakeKey));

        storage.Position = 0;
        await using var reader = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider);
        var back = new byte[data.Length + Spare];
        var read = reader.ReadAtLeast(back, back.Length, throwOnEndOfStream: false);
        await Assert.That(read).IsEqualTo(data.Length);
        await Assert.That(back.AsSpan(0, read).ToArray()).IsEquivalentTo(data);
    }

    /// <summary>Overwriting the middle of a stream keeps the bytes around it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RandomAccessOverwriteKeepsNeighbours()
    {
        var data = Pattern(MediumLength);
        var storage = new MemoryStream();
        using var provider = CreateProvider(ContentRight.Owner);
        await using (var stream = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider))
        {
            stream.Write(data, 0, data.Length);
        }

        byte[] patch = [1, 2, 3, 4, 5];
        await using (var stream = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider))
        {
            stream.Position = PatchPosition;
            stream.Write(patch, 0, patch.Length);
            stream.Position = WindowStart;
            var window = new byte[WindowLength];
            await stream.ReadExactlyAsync(window);
            await Assert.That(window.AsSpan(PatchInWindow, PatchLength).ToArray()).IsEquivalentTo(patch);
            await Assert.That(window[0]).IsEqualTo(data[WindowStart]);
            await Assert.That(window[WindowLength - 1]).IsEqualTo(data[WindowStart + WindowLength - 1]);
        }

        Array.Copy(patch, 0, data, PatchPosition, patch.Length);
        storage.Position = 0;
        await using var reader = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider);
        var back = new byte[data.Length];
        await reader.ReadExactlyAsync(back);
        await Assert.That(back).IsEquivalentTo(data);
    }

    /// <summary>Shortening the stream trims the base stream to whole blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetLengthTrimsTheBaseStream()
    {
        var storage = new MemoryStream();
        using var provider = CreateProvider(ContentRight.Owner);
        await using (var stream = new RightsManagementEncryptedStream(new NonClosingStream(storage), provider))
        {
            stream.Write(Pattern(ShortenFrom), 0, ShortenFrom);
            stream.SetLength(ShortenTo);
            await Assert.That(stream.Length).IsEqualTo(ShortenTo);
        }

        await Assert.That(storage.Length).IsEqualTo(RightsManagementEncryptedStream.PrefixLength + (ShortenBlocks * RightsManagementFakeClient.FakeBlockSize));
        await Assert.That(BinaryPrimitives.ReadUInt64LittleEndian(storage.ToArray())).IsEqualTo((ulong)ShortenTo);
    }

    /// <summary>A base stream that ends inside the length prefix is corrupt, and an empty one is an empty stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrefixIsValidated()
    {
        using var provider = CreateProvider(ContentRight.Owner);
        await Assert.That(() => _ = new RightsManagementEncryptedStream(new MemoryStream(new byte[3]), provider)).ThrowsExactly<FileFormatException>();

        await using var empty = new RightsManagementEncryptedStream(new MemoryStream(), provider);
        await Assert.That(empty.Length).IsEqualTo(0);
        await Assert.That(empty.ReadByte()).IsEqualTo(-1);
    }

    /// <summary>A provider that cannot decrypt is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderMustDecrypt()
    {
        using var provider = CreateProvider();
        await Assert.That(() => _ = new RightsManagementEncryptedStream(new MemoryStream(), provider)).ThrowsExactly<ArgumentException>();
    }

    /// <summary>A provider that cannot encrypt gives a read-only stream.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ViewOnlyProviderGivesReadOnlyStream()
    {
        using var provider = CreateProvider(ContentRight.View);
        await using var stream = new RightsManagementEncryptedStream(new MemoryStream(), provider);
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(stream.CanWrite).IsFalse();
        await Assert.That(() => stream.WriteByte(1)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Creates a crypto provider over the fake cipher.</summary>
    /// <param name="grants">The rights that the fake grants.</param>
    /// <returns>The provider.</returns>
    private static CryptoProvider CreateProvider(params ContentRight[] grants)
    {
        var client = new RightsManagementFakeClient();
        client.BoundGrants.Clear();
        foreach (var grant in grants)
        {
            client.BoundGrants.Add(new(ContentUser.OwnerUser, grant));
        }

        return new(new RightsManagementFakeClient.FakeCrypto(client));
    }

    /// <summary>Creates a deterministic pattern.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Pattern(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < length; i++)
        {
            bytes[i] = (byte)((i * PatternStep) + PatternOffset);
        }

        return bytes;
    }

    /// <summary>A stream whose disposal leaves the wrapped memory stream open.</summary>
    /// <param name="inner">The wrapped stream.</param>
    private sealed class NonClosingStream(Stream inner) : Stream
    {
        /// <inheritdoc/>
        public override bool CanRead => inner.CanRead;

        /// <inheritdoc/>
        public override bool CanSeek => inner.CanSeek;

        /// <inheritdoc/>
        public override bool CanWrite => inner.CanWrite;

        /// <inheritdoc/>
        public override long Length => inner.Length;

        /// <inheritdoc/>
        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        /// <inheritdoc/>
        public override void Flush() => inner.Flush();

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

        /// <inheritdoc/>
        public override void SetLength(long value) => inner.SetLength(value);

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
    }
}
