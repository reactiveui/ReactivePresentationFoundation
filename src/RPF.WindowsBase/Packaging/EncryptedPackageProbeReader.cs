// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace System.IO.Packaging;

/// <summary>Reads the encrypted-package marker using the header fields observed by native structured storage.</summary>
internal static class EncryptedPackageProbeReader
{
    /// <summary>Returns the caller stream for native-style partial metadata reads.</summary>
    /// <param name="stream">The compound view or an ordinary stream.</param>
    /// <returns>The nonowning underlying stream.</returns>
    internal static Stream GetPayloadStream(Stream stream) => stream is HeaderView view ? view.Inner : stream;

    /// <summary>Checks for a stream directly inside the root storage without opening its content.</summary>
    /// <param name="stream">The caller-owned compound file stream.</param>
    /// <param name="name">The stream name.</param>
    /// <returns>Whether the root contains the requested stream.</returns>
    internal static bool HasRootStream(Stream stream, string name)
    {
        var header = new byte[CompoundFileConstants.HeaderSize];
        stream.Position = 0;
        if (stream.Read(header) != header.Length)
        {
            return false;
        }

        return HasRootStream(stream, header, name);
    }

    /// <summary>Checks the root marker using an already-read header without repeating caller callbacks for that header.</summary>
    /// <param name="stream">The caller-owned stream positioned after the header read.</param>
    /// <param name="headerBytes">The complete header bytes.</param>
    /// <param name="name">The stream name.</param>
    /// <returns>Whether the root contains the requested stream.</returns>
    internal static bool HasRootStream(Stream stream, ReadOnlySpan<byte> headerBytes, string name)
    {
        using var probe = Open(stream, headerBytes);
        probe.ValidateDataSpaces();
        return probe.HasRootStream(name);
    }

    /// <summary>Opens a probe using the cached header while leaving metadata validation as a separate phase.</summary>
    /// <param name="stream">The caller-owned stream.</param>
    /// <param name="headerBytes">The complete second header read.</param>
    /// <param name="cachedLength">The initial storage length, when already obtained from the caller.</param>
    /// <param name="onFirstDirectorySector">An optional callback after the first directory sector is read.</param>
    /// <returns>The nonowning probe session.</returns>
    internal static ProbeSession Open(Stream stream, ReadOnlySpan<byte> headerBytes, long? cachedLength = null, Action? onFirstDirectorySector = null)
    {
        var header = headerBytes.ToArray();

        // Native structured storage uses the sector shift, ignoring the major version and byte order fields.
        var shift = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(CompoundFileLayoutOffsets.SectorShift));
        var version = shift switch
        {
            CompoundFileConstants.Shift512 => CompoundFileConstants.MajorVersion3,
            CompoundFileConstants.Shift4096 => CompoundFileConstants.MajorVersion4,
            _ => throw new IOException(CompoundFileMessages.CorruptContainer),
        };
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(CompoundFileLayoutOffsets.MajorVersion), version);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(CompoundFileLayoutOffsets.ByteOrder), CompoundFileConstants.ByteOrderMark);

        var view = new HeaderView(stream, header, cachedLength);
        try
        {
            return new(view, CompoundFileReader.OpenProbe(view, onFirstDirectorySector));
        }
        catch
        {
            view.Dispose();
            throw;
        }
    }

    /// <summary>Owns only the normalized view and separates native container, metadata and marker phases.</summary>
    /// <param name="view">The nonowning normalized view.</param>
    /// <param name="root">The lazy compound root probe.</param>
    internal sealed class ProbeSession(Stream view, CompoundFileReader.RootProbe root) : IDisposable
    {
        /// <summary>Releases the normalized view without closing the caller's stream.</summary>
        public void Dispose() => view.Dispose();

        /// <summary>Validates data-space metadata and preserves its original exceptions.</summary>
        internal void ValidateDataSpaces() => root.ValidateDataSpaces();

        /// <summary>Looks up the root marker without opening its content.</summary>
        /// <param name="name">The marker stream name.</param>
        /// <returns>Whether the marker exists.</returns>
        internal bool HasRootStream(string name) => root.HasRootStream(name);

        /// <summary>Resolves the mapped transform stack for an existing root stream.</summary>
        /// <param name="name">The root stream name.</param>
        /// <returns>The serialized transform classes.</returns>
        internal EncryptedPackageDataSpaceReader.TransformDefinition?[] GetTransforms(string name) => root.GetTransforms(name);

        /// <summary>Builds the storage tree, binding it to the original stream instead of the probe's view.</summary>
        /// <param name="file">The stream backing the tree.</param>
        /// <param name="tables">The allocation tables bound to the stream.</param>
        /// <returns>The root node.</returns>
        internal CompoundFileNode LoadTree(Stream file, out CompoundFileTables tables) => root.LoadTree(file, out tables);
    }

    /// <summary>Overlays a private header copy while leaving the caller's bytes and stream ownership intact.</summary>
    /// <param name="inner">The caller-owned stream.</param>
    /// <param name="header">The normalized private header.</param>
    /// <param name="cachedLength">The already-observed storage length, if available.</param>
    private sealed class HeaderView(Stream inner, byte[] header, long? cachedLength) : Stream
    {
        /// <summary>The parser's virtual position, independent of cached header access.</summary>
        private long _position;

        /// <inheritdoc />
        public override bool CanRead => inner.CanRead;

        /// <inheritdoc />
        public override bool CanSeek => inner.CanSeek;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => cachedLength ?? inner.Length;

        /// <inheritdoc />
        public override long Position
        {
            get => _position;
            set => _position = value;
        }

        /// <summary>Gets the nonowning caller stream beneath this view.</summary>
        internal Stream Inner => inner;

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        /// <inheritdoc />
        public override int Read(Span<byte> buffer)
        {
            if (_position < header.Length)
            {
                var count = (int)Math.Min(buffer.Length, header.Length - _position);
                header.AsSpan((int)_position, count).CopyTo(buffer);
                _position += count;
                return count;
            }

            inner.Position = _position;
            var read = inner.Read(buffer);
            _position += read;
            if (read != buffer.Length)
            {
                // Native structured storage rejects a short sector read without retrying the caller's stream.
                throw new IOException(CompoundFileMessages.CorruptContainer);
            }

            return read;
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin)
        {
            _position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin)),
            };
            return _position;
        }

        /// <inheritdoc />
        public override void Flush() => throw new NotSupportedException();

        /// <inheritdoc />
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
