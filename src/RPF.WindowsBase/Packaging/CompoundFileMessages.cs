// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Text;

namespace System.IO.Packaging;

/// <summary>Exception messages of the compound file implementation, matching the WPF resource strings.</summary>
internal static class CompoundFileMessages
{
    /// <summary>Message for creating a container on a read-only stream.</summary>
    internal const string CanNotCreateContainerOnReadOnlyStream = "Cannot create new package on a read-only stream.";

    /// <summary>Message for creating a container on a stream that cannot be read.</summary>
    internal const string CanNotCreateStorageRootOnNonReadableStream = "Cannot create StorageRoot on a nonreadable stream.";

    /// <summary>Message for a file mode other than create or open used on a stream.</summary>
    internal const string CreateModeMustBeCreateOrOpen = "Create mode parameter must be either FileMode.Create or FileMode.Open.";

    /// <summary>Message for a container that cannot be created on a stream.</summary>
    internal const string UnableToCreateOnStream = "Cannot create package on stream.";

    /// <summary>Message for an unsupported file mode.</summary>
    internal const string FileModeUnsupported = "FileMode value is not supported.";

    /// <summary>Message for an invalid file mode.</summary>
    internal const string FileModeInvalid = "FileMode value is not valid.";

    /// <summary>Message for creating a file that already exists.</summary>
    internal const string FileAlreadyExists = "File already exists.";

    /// <summary>Message for an unsupported sharing option.</summary>
    internal const string FileShareUnsupported = "FileShare value is not supported.";

    /// <summary>Message for an invalid sharing option.</summary>
    internal const string FileShareInvalid = "FileShare value is not valid.";

    /// <summary>Message for an invalid file access value.</summary>
    internal const string FileAccessInvalid = "FileAccess value is not valid.";

    /// <summary>Message for write-only access, which the container does not support.</summary>
    internal const string WriteOnlyUnsupported = "Write-only mode is not supported.";

    /// <summary>Message for a container file that does not exist.</summary>
    internal const string ContainerNotFound = "Cannot find specified package file.";

    /// <summary>Message for a combination of creation and access flags that is not supported.</summary>
    internal const string StorageFlagsUnsupported = "This combination of flags is not supported.";

    /// <summary>Message for a container file that cannot be opened.</summary>
    internal const string ContainerCanNotOpen = "Cannot open specified package file.";

    /// <summary>Message for a commit that replaced the container file, but could not reopen the replaced file.</summary>
    internal const string ContainerReopenFailed = "The container was saved, but its file could not be reopened. The next flush reopens it.";

    /// <summary>Message for using a container after it has been closed.</summary>
    internal const string StorageRootDisposed = "StorageRoot object was disposed.";

    /// <summary>Message for a stream name that is reserved for encrypted packages.</summary>
    internal const string StreamNameNotValid = "Stream name cannot be '{0}'.";

    /// <summary>Message for creating a stream that already exists.</summary>
    internal const string StreamAlreadyExist = "Stream already exists.";

    /// <summary>Message for using a stream that does not exist.</summary>
    internal const string StreamNotExist = "Cannot perform this function on a stream that does not exist.";

    /// <summary>Message for creating a storage that already exists.</summary>
    internal const string StorageAlreadyExist = "Storage already exists.";

    /// <summary>Message for using a storage that does not exist.</summary>
    internal const string StorageNotExist = "Storage does not exist.";

    /// <summary>Message for a storage that cannot be created.</summary>
    internal const string UnableToCreateStorage = "Cannot create data storage.";

    /// <summary>Message for deleting an element of a read-only container.</summary>
    internal const string CanNotDeleteInReadOnly = "Cannot delete read-only packages.";

    /// <summary>Message for creating a storage that is denied by the container access.</summary>
    internal const string CanNotCreateAccessDenied = "Cannot create data storage because access is denied.";

    /// <summary>Message for using a storage that does not exist.</summary>
    internal const string CanNotOnNonExistStorage = "Cannot perform this function on a storage that does not exist.";

    /// <summary>Message for using a storage handle after it has been deleted or closed.</summary>
    internal const string StorageInfoDisposed = "StorageInfo object was disposed.";

    /// <summary>Message for a storage whose name cannot be looked up in the container.</summary>
    internal const string CanNotOpenStorage = "Cannot open data storage.";

    /// <summary>Message format for a name that is already used by an element of the other kind.</summary>
    internal const string NameAlreadyInUse = "'{0}' name is already in use.";

    /// <summary>Message for using a stream handle after it has been deleted or closed.</summary>
    internal const string StreamInfoDisposed = "StreamInfo object was disposed.";

    /// <summary>Message for using a stream object after it has been closed or disposed.</summary>
    internal const string StreamObjectDisposed = "Cannot access Stream object because it was closed or disposed.";

    /// <summary>Message for creating a stream in a read-only container.</summary>
    internal const string CanNotCreateInReadOnly = "Cannot create a stream in a read-only package.";

    /// <summary>Message for creating a stream with read-only access.</summary>
    internal const string CanNotCreateAsReadOnly = "Cannot create a read-only stream.";

    /// <summary>Message for a stream that cannot be created.</summary>
    internal const string UnableToCreateStream = "Cannot create data stream.";

    /// <summary>Message for a stream that cannot be opened.</summary>
    internal const string UnableToOpenStream = "Cannot open data stream.";

    /// <summary>Message for a seek that moves before the beginning of a stream.</summary>
    internal const string SeekFailed = "Cannot seek to given position.";

    /// <summary>Message for a negative seek position.</summary>
    internal const string SeekNegative = "Cannot set seek pointer to a negative position.";

    /// <summary>Message for changing the length of a stream that cannot be written.</summary>
    internal const string SetLengthNotSupported = "Stream does not support SetLength.";

    /// <summary>Message for a negative stream length.</summary>
    internal const string StreamLengthNegative = "Stream length cannot be negative.";

    /// <summary>Message for reading a stream that cannot be read.</summary>
    internal const string ReadNotSupported = "Stream does not support reading.";

    /// <summary>Message for a negative buffer offset.</summary>
    internal const string OffsetNegative = "Offset must be greater than or equal to zero.";

    /// <summary>Message for a negative read count.</summary>
    internal const string ReadCountNegative = "Count of bytes to read cannot be negative.";

    /// <summary>Message for a read buffer that is too small for the requested count.</summary>
    internal const string ReadBufferTooSmall = "Buffer too small to hold results of Read.";

    /// <summary>Message for writing a stream that cannot be written.</summary>
    internal const string WriteNotSupported = "Stream does not support writing.";

    /// <summary>Message for a negative write count.</summary>
    internal const string WriteCountNegative = "Count of bytes to write cannot be negative.";

    /// <summary>Message for a write buffer that is too small for the requested count.</summary>
    internal const string WriteBufferTooSmall = "Buffer of bytes to be written is too small.";

    /// <summary>Message for a zero-length string argument.</summary>
    internal const string StringEmpty = "Parameter cannot be a zero-length string.";

    /// <summary>Message for a container whose structure is invalid.</summary>
    internal const string CorruptContainer = "The compound file container is corrupt.";

    /// <summary>Message for compression, which this compound file implementation does not yet support.</summary>
    internal const string CompressionNotSupported = "Compression data spaces are not supported by this compound file implementation.";

    /// <summary>Message for rights management encryption, which this compound file implementation does not yet support.</summary>
    internal const string RightsManagementNotSupported = "Rights management encryption data spaces are not supported by this compound file implementation.";

    /// <summary>Message for an unsupported sector size.</summary>
    internal const string InvalidSectorSize = "The sector size must be 512 or 4096 bytes.";

    /// <summary>Message for a write that would grow a stream past the largest size the container format holds.</summary>
    internal const string StreamTooLarge = "The write would make the stream larger than the maximum compound file stream size.";

    /// <summary>Message for a data space whose transform this compound file implementation does not support.</summary>
    internal const string DataSpaceTransformNotSupported = "Data space transform '{0}' is not supported by this compound file implementation.";

    /// <summary>The composite format of <see cref="DataSpaceTransformNotSupported"/>.</summary>
    internal static readonly CompositeFormat DataSpaceTransformNotSupportedFormat = CompositeFormat.Parse(DataSpaceTransformNotSupported);

    /// <summary>The composite format of <see cref="StreamNameNotValid"/>.</summary>
    internal static readonly CompositeFormat StreamNameNotValidFormat = CompositeFormat.Parse(StreamNameNotValid);

    /// <summary>The composite format of <see cref="NameAlreadyInUse"/>.</summary>
    internal static readonly CompositeFormat NameAlreadyInUseFormat = CompositeFormat.Parse(NameAlreadyInUse);
}
