// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Creates and opens <see cref="CompoundFileContainer"/> instances from files and streams, validating the arguments first.</summary>
internal static class CompoundFileContainerFactory
{
    /// <summary>Opens a container file, or creates an empty one.</summary>
    /// <param name="path">The path of the container file.</param>
    /// <param name="mode">The file mode.</param>
    /// <param name="access">The access mode.</param>
    /// <param name="share">The sharing mode.</param>
    /// <param name="sectorSize">The sector size of a container that is created, which must be 512 or 4096.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer Open(string path, FileMode mode, FileAccess access, FileShare share, int sectorSize)
    {
        ArgumentNullException.ThrowIfNull(path, nameof(path));
        if (path.Length == 0)
        {
            throw new ArgumentException(CompoundFileMessages.StringEmpty, nameof(path));
        }

        if (sectorSize is not (CompoundFileConstants.SectorSize512 or CompoundFileConstants.SectorSize4096))
        {
            throw new ArgumentOutOfRangeException(nameof(sectorSize), CompoundFileMessages.InvalidSectorSize);
        }

        var create = ResolveCreate(path, mode);
        var readOnly = ResolveReadOnly(access);
        ValidateShare(share);
        if (create && readOnly)
        {
            throw new ArgumentException(CompoundFileMessages.StorageFlagsUnsupported);
        }

        if (!create && !File.Exists(path))
        {
            throw new FileNotFoundException(CompoundFileMessages.ContainerNotFound, path);
        }

        var shift = sectorSize == CompoundFileConstants.SectorSize4096 ? CompoundFileConstants.Shift4096 : CompoundFileConstants.Shift512;
        return create
            ? CreateFileContainer(path, share, shift)
            : OpenFileContainer(path, readOnly, share);
    }

    /// <summary>Creates a container on a stream, opening an existing container or creating an empty one.</summary>
    /// <param name="baseStream">The stream that holds the container.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer CreateOnStream(Stream baseStream)
    {
        ArgumentNullException.ThrowIfNull(baseStream);
        return CreateOnStream(baseStream, baseStream.Length == 0 ? FileMode.Create : FileMode.Open);
    }

    /// <summary>Creates a container on a stream.</summary>
    /// <param name="baseStream">The stream that holds the container.</param>
    /// <param name="mode">Either <see cref="FileMode.Create"/> to write an empty container or <see cref="FileMode.Open"/> to read an existing one.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer CreateOnStream(Stream baseStream, FileMode mode)
    {
        ArgumentNullException.ThrowIfNull(baseStream);
        var readOnly = ResolveStreamAccess(baseStream, mode);
        if (mode == FileMode.Create)
        {
            return CreateEmpty(baseStream, ownsStream: false, CompoundFileConstants.Shift512, path: null, FileShare.None);
        }

        try
        {
            var root = CompoundFileReader.Load(baseStream, out var tables);
            return new(tables, ownsStream: false, readOnly, root, path: null, FileShare.None);
        }
        catch (IOException exception)
        {
            throw new IOException(CompoundFileMessages.UnableToCreateOnStream, exception);
        }
    }

    /// <summary>Creates a container on a file that the caller has already created or truncated, which the container owns from then on.</summary>
    /// <param name="file">The new empty file, opened for reading and writing with the given sharing mode.</param>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="share">The sharing mode the file was opened with.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <returns>The container.</returns>
    internal static CompoundFileContainer CreateOnNewFile(FileStream file, string fullPath, FileShare share, int shift)
    {
        ArgumentNullException.ThrowIfNull(file);
        return CreateEmpty(file, ownsStream: true, shift, fullPath, share);
    }

    /// <summary>Maps an access value to read-only or read-write, rejecting the values that are not supported.</summary>
    /// <param name="access">The access value.</param>
    /// <returns><see langword="true"/> for read-only access.</returns>
    internal static bool ResolveReadOnly(FileAccess access)
    {
        if (access == FileAccess.Write)
        {
            throw new NotSupportedException(CompoundFileMessages.WriteOnlyUnsupported);
        }

        if ((access & FileAccess.ReadWrite) == FileAccess.ReadWrite)
        {
            return false;
        }

        if ((access & FileAccess.Read) == FileAccess.Read)
        {
            return true;
        }

        throw new ArgumentException(CompoundFileMessages.FileAccessInvalid);
    }

    /// <summary>Rejects the sharing values that the container does not support.</summary>
    /// <param name="share">The sharing value.</param>
    internal static void ValidateShare(FileShare share)
    {
        if ((share & FileShare.Inheritable) != 0)
        {
            throw new ArgumentException(CompoundFileMessages.FileShareUnsupported);
        }

        if (share is FileShare.None or FileShare.Read or FileShare.Write or FileShare.ReadWrite)
        {
            return;
        }

        throw new ArgumentException(CompoundFileMessages.FileShareInvalid);
    }

    /// <summary>Determines whether a file mode creates the container, and rejects the modes that are not supported.</summary>
    /// <param name="path">The container path.</param>
    /// <param name="mode">The file mode.</param>
    /// <returns><see langword="true"/> when the container is created; <see langword="false"/> when it is opened.</returns>
    private static bool ResolveCreate(string path, FileMode mode)
    {
        if (mode is FileMode.Append or FileMode.Truncate)
        {
            throw new ArgumentException(CompoundFileMessages.FileModeUnsupported);
        }

        if (mode == FileMode.CreateNew && File.Exists(path))
        {
            throw new IOException(CompoundFileMessages.FileAlreadyExists);
        }

        if (mode is FileMode.Create or FileMode.CreateNew)
        {
            return true;
        }

        if (mode == FileMode.OpenOrCreate)
        {
            return !File.Exists(path);
        }

        if (mode == FileMode.Open)
        {
            return false;
        }

        throw new ArgumentException(CompoundFileMessages.FileModeInvalid);
    }

    /// <summary>Validates the access of a stream that holds a container, and determines whether the container is read-only.</summary>
    /// <param name="baseStream">The stream that holds the container.</param>
    /// <param name="mode">The file mode.</param>
    /// <returns><see langword="true"/> when the container is read-only.</returns>
    private static bool ResolveStreamAccess(Stream baseStream, FileMode mode)
    {
        if (!baseStream.CanRead)
        {
            throw new ArgumentException(CompoundFileMessages.CanNotCreateStorageRootOnNonReadableStream);
        }

        if (baseStream.CanWrite)
        {
            return false;
        }

        if (mode == FileMode.Create)
        {
            throw new ArgumentException(CompoundFileMessages.CanNotCreateContainerOnReadOnlyStream);
        }

        if (mode == FileMode.Open)
        {
            return true;
        }

        throw new ArgumentException(CompoundFileMessages.CreateModeMustBeCreateOrOpen);
    }

    /// <summary>Creates an empty container file, replacing any existing file.</summary>
    /// <param name="path">The container path.</param>
    /// <param name="share">The sharing mode.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <returns>The container.</returns>
    private static CompoundFileContainer CreateFileContainer(string path, FileShare share, int shift)
    {
        var fullPath = Path.GetFullPath(path);
        var stream = new FileStream(fullPath, FileMode.Create, FileAccess.ReadWrite, share);
        try
        {
            return CreateEmpty(stream, ownsStream: true, shift, fullPath, share);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>Opens an existing container file.</summary>
    /// <param name="path">The container path.</param>
    /// <param name="readOnly">Whether the container is read-only.</param>
    /// <param name="share">The sharing mode.</param>
    /// <returns>The container.</returns>
    private static CompoundFileContainer OpenFileContainer(string path, bool readOnly, FileShare share)
    {
        var fullPath = Path.GetFullPath(path);
        var stream = new FileStream(fullPath, FileMode.Open, readOnly ? FileAccess.Read : FileAccess.ReadWrite, share);
        try
        {
            var root = CompoundFileReader.Load(stream, out var tables);
            return new(tables, ownsStream: true, readOnly, root, fullPath, share);
        }
        catch (IOException exception)
        {
            stream.Dispose();
            throw new IOException(CompoundFileMessages.ContainerCanNotOpen, exception);
        }
    }

    /// <summary>Writes an empty container and returns it.</summary>
    /// <param name="stream">The stream to write into, which is truncated to the container length.</param>
    /// <param name="ownsStream">Whether the container disposes the stream on close.</param>
    /// <param name="shift">The base two logarithm of the sector size.</param>
    /// <param name="path">The full path of the container file, or <see langword="null"/> when a caller's stream holds the container.</param>
    /// <param name="share">The sharing mode of the container file.</param>
    /// <returns>The container.</returns>
    private static CompoundFileContainer CreateEmpty(Stream stream, bool ownsStream, int shift, string? path, FileShare share)
    {
        var root = CompoundFileNode.CreateStorage(CompoundFileConstants.RootEntryName);
        stream.Position = 0;
        var layout = CompoundFileWriter.Write(root, shift, stream);
        stream.SetLength(stream.Position);
        stream.Flush();
        var tables = new CompoundFileTables(stream, shift, layout.Fat, layout.MiniFat, layout.MiniStreamStart, layout.MiniStreamLength);
        return new(tables, ownsStream, readOnly: false, root, path, share);
    }
}
