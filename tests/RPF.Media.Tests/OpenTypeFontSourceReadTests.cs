// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Media.Tests;

/// <summary>Checks the bounded read of font bytes that sizes its buffer from the length of a seekable stream.</summary>
public sealed class OpenTypeFontSourceReadTests
{
    /// <summary>The number of bytes of the test content.</summary>
    private const int ContentLength = 10_000;

    /// <summary>The factor that makes the bytes of the content differ.</summary>
    private const int Multiplier = 31;

    /// <summary>The value that the bytes of the content start from.</summary>
    private const int Offset = 7;

    /// <summary>A budget that holds the test content.</summary>
    private const int Budget = 20_000;

    /// <summary>A budget that is smaller than the test content.</summary>
    private const int SmallBudget = 9_999;

    /// <summary>The length that a stream reports when it understates its content.</summary>
    private const int UnderstatedLength = 10;

    /// <summary>The length that a stream reports when it overstates its content.</summary>
    private const int OverstatedLength = 50_000;

    /// <summary>The bytes that the read may allocate beyond the result: a copy of the content would show as another content length.</summary>
    private const int Overhead = 2_000;

    /// <summary>A seekable stream is read into one array of its size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASeekableStreamIsReadIntoOneArray()
    {
        var content = Content();
        await using var stream = new MemoryStream(content);
        _ = OpenTypeFontSource.ReadBoundedBytes(new MemoryStream(content), Budget);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var bytes = OpenTypeFontSource.ReadBoundedBytes(stream, Budget);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(bytes.AsSpan().SequenceEqual(content)).IsTrue();
        await Assert.That(allocated).IsLessThan(ContentLength + Overhead);
    }

    /// <summary>Only the bytes after the position of the stream are read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyTheRemainingBytesAreRead()
    {
        var content = Content();
        await using var stream = new MemoryStream(content) { Position = UnderstatedLength };

        var bytes = OpenTypeFontSource.ReadBoundedBytes(stream, Budget);

        await Assert.That(bytes.AsSpan().SequenceEqual(content.AsSpan(UnderstatedLength))).IsTrue();
    }

    /// <summary>A stream that holds more bytes than the budget is refused, whether it is seekable or not.</summary>
    /// <param name="seekable">Whether the stream reports a length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ABigStreamIsRefused(bool seekable)
    {
        await using var stream = new ReportingStream(Content(), seekable, ContentLength);

        await Assert.That(() => OpenTypeFontSource.ReadBoundedBytes(stream, SmallBudget)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>A stream that reports less than it holds is read to its end within the budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnUnderstatedLengthIsNotTrusted()
    {
        var content = Content();
        await using var stream = new ReportingStream(content, seekable: true, UnderstatedLength);

        var bytes = OpenTypeFontSource.ReadBoundedBytes(stream, Budget);

        await Assert.That(bytes.AsSpan().SequenceEqual(content)).IsTrue();
        await using var tooBig = new ReportingStream(content, seekable: true, UnderstatedLength);
        await Assert.That(() => OpenTypeFontSource.ReadBoundedBytes(tooBig, SmallBudget)).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>A stream that reports more than it holds gives the bytes that it holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnOverstatedLengthGivesTheBytesThatExist()
    {
        var content = Content();
        await using var stream = new ReportingStream(content, seekable: true, OverstatedLength);

        var bytes = OpenTypeFontSource.ReadBoundedBytes(stream, Budget + OverstatedLength);

        await Assert.That(bytes.AsSpan().SequenceEqual(content)).IsTrue();
    }

    /// <summary>A stream that cannot seek is read without a length.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANonSeekableStreamIsRead()
    {
        var content = Content();
        await using var stream = new ReportingStream(content, seekable: false, ContentLength);

        var bytes = OpenTypeFontSource.ReadBoundedBytes(stream, Budget);

        await Assert.That(bytes.AsSpan().SequenceEqual(content)).IsTrue();
    }

    /// <summary>Creates content that differs from byte to byte.</summary>
    /// <returns>The content.</returns>
    private static byte[] Content()
    {
        var content = new byte[ContentLength];
        for (var index = 0; index < content.Length; index++)
        {
            content[index] = unchecked((byte)((index * Multiplier) + Offset));
        }

        return content;
    }

    /// <summary>A read-only stream that reports a chosen length and, when it is seekable, a position.</summary>
    private sealed class ReportingStream : Stream
    {
        /// <summary>The bytes that the stream holds.</summary>
        private readonly byte[] _content;

        /// <summary>Whether the stream reports that it seeks.</summary>
        private readonly bool _seekable;

        /// <summary>The length that the stream reports.</summary>
        private readonly long _reportedLength;

        /// <summary>The number of bytes that were read.</summary>
        private int _position;

        /// <summary>Initializes a new instance of the <see cref="ReportingStream"/> class.</summary>
        /// <param name="content">The bytes that the stream holds.</param>
        /// <param name="seekable">Whether the stream reports that it seeks.</param>
        /// <param name="reportedLength">The length that the stream reports.</param>
        internal ReportingStream(byte[] content, bool seekable, long reportedLength)
        {
            _content = content;
            _seekable = seekable;
            _reportedLength = reportedLength;
        }

        /// <inheritdoc />
        public override bool CanRead => true;

        /// <inheritdoc />
        public override bool CanSeek => _seekable;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => _seekable ? _reportedLength : throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position
        {
            get => _seekable ? _position : throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override void Flush()
        {
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            var count = Math.Min(buffer.Length, _content.Length - _position);
            _content.AsSpan(_position, count).CopyTo(buffer);
            _position += count;
            return count;
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
