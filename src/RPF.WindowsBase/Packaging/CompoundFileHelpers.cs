// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Argument validation and cleanup helpers shared by the compound file storage and stream types.</summary>
internal static class CompoundFileHelpers
{
    /// <summary>Maps a stream access value to the access that a stream is opened with, rejecting the values that are not supported.</summary>
    /// <param name="access">The access value.</param>
    /// <returns><see cref="FileAccess.ReadWrite"/> or <see cref="FileAccess.Read"/>.</returns>
    internal static FileAccess ValidateStreamAccess(FileAccess access)
    {
        if (access == FileAccess.Write)
        {
            throw new NotSupportedException(CompoundFileMessages.WriteOnlyUnsupported);
        }

        if ((access & FileAccess.ReadWrite) == FileAccess.ReadWrite)
        {
            return FileAccess.ReadWrite;
        }

        if ((access & FileAccess.Read) != FileAccess.Read)
        {
            throw new ArgumentException(CompoundFileMessages.FileAccessInvalid);
        }

        return FileAccess.Read;
    }

    /// <summary>Validates the arguments of a buffer operation in the same order as the WPF stream.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="offset">The offset into the buffer.</param>
    /// <param name="count">The number of bytes to transfer.</param>
    /// <param name="allowed">Whether the operation is allowed by the access of the stream.</param>
    /// <param name="notSupported">The message for an operation that the access does not allow.</param>
    /// <param name="tooSmall">The message for a buffer that is too small for the count.</param>
    internal static void ValidateBufferArguments(byte[] buffer, int offset, int count, bool allowed, string notSupported, string tooSmall)
    {
        if (!allowed)
        {
            throw new NotSupportedException(notSupported);
        }

        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if ((long)offset + count <= buffer.Length)
        {
            return;
        }

        throw new ArgumentException(tooSmall, nameof(buffer));
    }

    /// <summary>Copies the children of a storage node into an array, in the name order of <see cref="CompoundFileNameComparer"/>.</summary>
    /// <param name="children">The children, keyed by name.</param>
    /// <returns>The children.</returns>
    internal static KeyValuePair<string, CompoundFileNode>[] ToEntries(SortedDictionary<string, CompoundFileNode> children)
    {
        var entries = new KeyValuePair<string, CompoundFileNode>[children.Count];
        var index = 0;
        foreach (var child in children)
        {
            entries[index] = child;
            index++;
        }

        return entries;
    }

    /// <summary>Determines whether a directory child is a storage that enumerations return.</summary>
    /// <param name="child">The directory child.</param>
    /// <returns><see langword="true"/> for a storage whose name is not reserved.</returns>
    internal static bool IsVisibleStorage(KeyValuePair<string, CompoundFileNode> child) => child.Value.IsStorage && !CompoundFileNameComparer.IsReservedName(child.Key);

    /// <summary>Determines whether a directory child is a stream that enumerations return.</summary>
    /// <param name="child">The directory child.</param>
    /// <returns><see langword="true"/> for a stream whose name is not reserved.</returns>
    internal static bool IsVisibleStream(KeyValuePair<string, CompoundFileNode> child) => !child.Value.IsStorage && !CompoundFileNameComparer.IsReservedName(child.Key);

    /// <summary>Deletes a file, ignoring the failures of a cleanup that must not hide the result of the commit.</summary>
    /// <param name="path">The file to delete.</param>
    internal static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // The orphaned temporary file is left behind, which does not change the container.
        }
        catch (UnauthorizedAccessException)
        {
            // The orphaned temporary file is left behind, which does not change the container.
        }
    }

    /// <summary>Gets the index of the buffer chunk that holds a logical position.</summary>
    /// <param name="position">The logical position.</param>
    /// <returns>The chunk index.</returns>
    internal static int ChunkIndex(long position) => (int)(position / CompoundFileConstants.BufferChunkSize);

    /// <summary>Gets the offset of a logical position within its buffer chunk.</summary>
    /// <param name="position">The logical position.</param>
    /// <returns>The offset within the chunk.</returns>
    internal static int ChunkOffset(long position) => (int)(position % CompoundFileConstants.BufferChunkSize);

    /// <summary>Closes the stream most recently exposed by a deleted stream core, ignoring failures of the closed stream.</summary>
    /// <param name="core">The deleted stream core.</param>
    internal static void CloseExposedStream(StreamInfoCore core)
    {
        var exposed = core.ExposedStream;
        core.ExposedStream = null;
        if (exposed is null)
        {
            return;
        }

        try
        {
            exposed.Close();
        }
        catch (IOException)
        {
            // The stream is being deleted, so a failed flush of its buffered data does not matter.
        }
        catch (ObjectDisposedException)
        {
            // The stream was already closed, so there is nothing left to release.
        }
    }
}
