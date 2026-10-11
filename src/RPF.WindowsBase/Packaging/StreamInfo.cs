// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.IO.Packaging;

/// <summary>Class for manipulating a stream in a compound file container.</summary>
public partial class StreamInfo
{
    /// <summary>The storage that holds the stream.</summary>
    private readonly StorageInfo _parentStorage;

    /// <summary>The shared state of the stream name.</summary>
    private readonly StreamInfoCore _core;

    /// <summary>The compression option the stream was created with.</summary>
    private readonly CompressionOption _compressionOption;

    /// <summary>The encryption option the stream was created with.</summary>
    private readonly EncryptionOption _encryptionOption;

    /// <summary>The access that the caller requested for the most recent stream request.</summary>
    private FileAccess _openFileAccess;

    /// <summary>Initializes a new instance of the <see cref="StreamInfo"/> class.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="streamName">The stream name.</param>
    /// <param name="compressionOption">The compression option the stream was created with.</param>
    /// <param name="encryptionOption">The encryption option the stream was created with.</param>
    internal StreamInfo(StorageInfo parent, string streamName, CompressionOption compressionOption, EncryptionOption encryptionOption)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(streamName, nameof(streamName));
        if (streamName.Length == 0)
        {
            throw new ArgumentException(CompoundFileMessages.StringEmpty, nameof(streamName));
        }

        _parentStorage = parent;
        _core = parent.CoreForChildStream(streamName);
        _compressionOption = compressionOption;
        _encryptionOption = encryptionOption;
    }

    /// <summary>Initializes a new instance of the <see cref="StreamInfo"/> class without compression or encryption.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="streamName">The stream name.</param>
    internal StreamInfo(StorageInfo parent, string streamName)
        : this(parent, streamName, CompressionOption.NotCompressed, EncryptionOption.None)
    {
    }

    /// <summary>Gets the compression option of the stream.</summary>
    public CompressionOption CompressionOption => StreamInfoDisposed ? CompressionOption.NotCompressed : GetTransformOptions().Compression;

    /// <summary>Gets the encryption option of the stream.</summary>
    public EncryptionOption EncryptionOption => StreamInfoDisposed ? EncryptionOption.None : GetTransformOptions().Encryption;

    /// <summary>Gets the name of the stream. It is an empty string once the stream has been deleted.</summary>
    public string Name => StreamInfoDisposed ? string.Empty : _core.Name;

    /// <summary>Gets the stream using the default file mode and the access of the container.</summary>
    /// <returns>The stream.</returns>
    public Stream GetStream() => GetStream(FileMode.OpenOrCreate, _parentStorage.Root.OpenAccess);

    /// <summary>Gets the stream using the given file mode and the access of the container.</summary>
    /// <param name="mode">The file mode.</param>
    /// <returns>The stream.</returns>
    public Stream GetStream(FileMode mode) => GetStream(mode, _parentStorage.Root.OpenAccess);

    /// <summary>Gets the stream using the given file mode and access.</summary>
    /// <param name="mode">The file mode.</param>
    /// <param name="access">The requested access.</param>
    /// <returns>The stream.</returns>
    public Stream GetStream(FileMode mode, FileAccess access)
    {
        CheckDisposedStatus();
        _openFileAccess = access;

        // A container opened for writing grants the widest access so that cached streams can serve later requests.
        var widestAccess = _parentStorage.Root.OpenAccess == FileAccess.ReadWrite ? FileAccess.ReadWrite : access;
        var flagsAccess = CompoundFileHelpers.ValidateStreamAccess(widestAccess);
        var dataSpaced = PrepareForMode(mode, flagsAccess);
        var stream = BuildStream(_openFileAccess, dataSpaced);
        _core.ExposedStream = stream;
        return stream;
    }

    /// <summary>Creates or opens the stream element as the file mode requires.</summary>
    /// <param name="mode">The file mode.</param>
    /// <param name="flagsAccess">The access the stream is opened with.</param>
    /// <returns>Whether the element is returned as a data space stream. FileMode.Create always returns <see langword="false"/>.</returns>
    private bool PrepareForMode(FileMode mode, FileAccess flagsAccess)
    {
        if (mode is FileMode.Append or FileMode.CreateNew or FileMode.Truncate)
        {
            throw new ArgumentException(CompoundFileMessages.FileModeUnsupported);
        }

        var dataSpaced = CheckDataSpaceSupported();
        if (mode == FileMode.Create)
        {
            // CheckDataSpaceSupported runs first, so an existing element that the map names is still checked, and an unsupported transform
            // throws here. Create then returns a buffered stream, where WPF returns the data space stream of the replaced element.
            CreateTimeReadOnlyCheck(_openFileAccess);
            ReleaseExposedStream();
            CreateStreamOnParent(replaceExisting: true);
            return false;
        }

        if (mode == FileMode.OpenOrCreate)
        {
            CreateIfMissing();
            OpenStreamOnParent(flagsAccess);
            return dataSpaced;
        }

        if (mode == FileMode.Open)
        {
            OpenStreamOnParent(flagsAccess);
            return dataSpaced;
        }

        throw new ArgumentException(CompoundFileMessages.FileModeInvalid);
    }
}
