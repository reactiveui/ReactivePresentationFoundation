// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.IO.Packaging;

/// <summary>The internal behavior of <see cref="StreamInfo"/>: creation, opening, deletion and existence checks.</summary>
public partial class StreamInfo
{
    /// <summary>Gets a value indicating whether this handle, its stream or its parent storage has been deleted or closed.</summary>
    internal bool StreamInfoDisposed => _core.Name is null || _parentStorage.StorageDisposed;

    /// <summary>Gets the compression of the validated package stream, or null for other streams.</summary>
    private CompressionOption? EnvelopeCompression
    {
        get
        {
            var container = _parentStorage.Root;
            return container.EnvelopeCompression.HasValue
                && ReferenceEquals(_parentStorage, container.Root)
                && string.Equals(_core.Name, EncryptedPackageEnvelope.EncryptedPackageName, StringComparison.OrdinalIgnoreCase)
                ? container.EnvelopeCompression
                : null;
        }
    }

    /// <summary>Creates the stream with the access of the container, as used by <see cref="StorageInfo.CreateStream(string, CompressionOption, EncryptionOption)"/>.</summary>
    /// <param name="compressed">Whether the stream is stored in the data space of the compression transform.</param>
    internal void Create(bool compressed = false)
    {
        CheckDisposedStatus();
        var access = _parentStorage.Root.OpenAccess;
        CreateTimeReadOnlyCheck(access);
        _openFileAccess = access;
        ReleaseExposedStream();
        CreateStreamOnParent(replaceExisting: true);
        if (compressed)
        {
            CompoundFileDataSpaces.MapCompressed(_parentStorage.Root, _parentStorage.GetElementPath(_core.Name));
        }

        _core.ExposedStream = BuildStream(access, dataSpaced: false);
    }

    /// <summary>Creates the stream and returns its stored bytes without any data space transform, as the rights management envelope needs for its encrypted package.</summary>
    /// <returns>The unbuffered stream over the stored bytes.</returns>
    internal Stream CreateRaw()
    {
        CheckDisposedStatus();
        var access = _parentStorage.Root.OpenAccess;
        CreateTimeReadOnlyCheck(access);
        _openFileAccess = access;
        ReleaseExposedStream();
        CreateStreamOnParent(replaceExisting: true);
        var stream = BuildStream(access, dataSpaced: true);
        _core.ExposedStream = stream;
        return stream;
    }

    /// <summary>Opens the existing stream and returns its stored bytes without any data space transform, as the rights management envelope needs for its encrypted package.</summary>
    /// <param name="access">The requested access.</param>
    /// <returns>The unbuffered stream over the stored bytes.</returns>
    internal Stream OpenRaw(FileAccess access)
    {
        CheckDisposedStatus();
        _openFileAccess = access;
        OpenStreamOnParent(CompoundFileHelpers.ValidateStreamAccess(_parentStorage.Root.OpenAccess == FileAccess.ReadWrite ? FileAccess.ReadWrite : access));
        var stream = BuildStream(access, dataSpaced: true);
        _core.ExposedStream = stream;
        return stream;
    }

    /// <summary>Deletes the stream. Nothing happens when it does not exist.</summary>
    internal void Delete()
    {
        CheckDisposedStatus();
        if (!InternalExists())
        {
            return;
        }

        _parentStorage.DestroyElement(_core.Name);
    }

    /// <summary>Determines whether the stream exists in its parent storage.</summary>
    /// <returns><see langword="true"/> when a stream with this name exists.</returns>
    internal bool InternalExists()
    {
        if (!_parentStorage.Exists)
        {
            return false;
        }

        var parent = _parentStorage.FindNode();
        return parent.Children.TryGetValue(_core.Name, out var child) && !child.IsStorage;
    }

    /// <summary>Throws when this handle is no longer usable.</summary>
    internal void CheckDisposedStatus()
    {
        if (!StreamInfoDisposed)
        {
            return;
        }

        throw new ObjectDisposedException(null, CompoundFileMessages.StreamInfoDisposed);
    }

    /// <summary>Rejects creation in a read-only container or of a read-only stream.</summary>
    /// <param name="access">The requested access.</param>
    private void CreateTimeReadOnlyCheck(FileAccess access)
    {
        if (_parentStorage.Root.OpenAccess == FileAccess.Read)
        {
            throw new IOException(CompoundFileMessages.CanNotCreateInReadOnly);
        }

        if (access != FileAccess.Read)
        {
            return;
        }

        throw new ArgumentException(CompoundFileMessages.CanNotCreateAsReadOnly);
    }

    /// <summary>Creates the stream when it is missing and the container and the access allow creation.</summary>
    private void CreateIfMissing()
    {
        if (InternalExists() || _parentStorage.Root.OpenAccess == FileAccess.Read || _openFileAccess == FileAccess.Read)
        {
            return;
        }

        CreateStreamOnParent(replaceExisting: false);
    }

    /// <summary>Creates the stream element, creating the parent storage first when it does not exist.</summary>
    /// <param name="replaceExisting">Whether an existing stream of the same name is replaced by an empty stream.</param>
    private void CreateStreamOnParent(bool replaceExisting)
    {
        if (!_parentStorage.Exists)
        {
            _parentStorage.Create();
        }

        var name = _core.Name;
        if (!CompoundFileNameComparer.IsValidElementName(name))
        {
            throw new IOException(CompoundFileMessages.UnableToCreateStream);
        }

        var children = _parentStorage.FindNode().Children;
        var existing = children.TryGetValue(name, out var found) ? found : null;
        if (existing is not null && (existing.IsStorage || !replaceExisting))
        {
            throw new IOException(CompoundFileMessages.UnableToCreateStream);
        }

        existing?.ReleaseContents();
        var created = CompoundFileNode.CreateStream(name, new());
        var now = CompoundFileContainer.NowFileTime;
        created.CreationTime = now;
        created.ModificationTime = now;
        children[name] = created;
        _parentStorage.Root.MarkStructureChanged();
    }

    /// <summary>
    /// Throws when the element is covered by a data space whose transform RPF does not apply, so that its stored bytes are not the stream content.
    /// The check also covers the stream creation that would replace such an element, because that would leave the data space map describing raw bytes.
    /// </summary>
    /// <returns><see langword="true"/> when an existing element is named by the data space map.</returns>
    /// <exception cref="NotSupportedException">The element is transformed by a data space that RPF does not support.</exception>
    private bool CheckDataSpaceSupported()
    {
        if (!_parentStorage.Exists)
        {
            return false;
        }

        if (!_parentStorage.FindNode().Children.TryGetValue(_core.Name, out var node) || node.IsStorage)
        {
            return false;
        }

        var container = _parentStorage.Root;
        if (EnvelopeCompression.HasValue)
        {
            throw new InvalidOperationException(MS.Internal.WindowsBase.SR.TransformObjectInitFailed);
        }

        var isEnvelope = container.EnvelopeCompression.HasValue;
        var reason = CompoundFileDataSpaces.UnsupportedReason(container.RootNode, _parentStorage.GetElementPath(_core.Name), isEnvelope, out var mapped, out var rightsManaged);
        if (isEnvelope && rightsManaged)
        {
            throw new InvalidOperationException(MS.Internal.WindowsBase.SR.TransformObjectInitFailed);
        }

        if (reason is not null)
        {
            throw new NotSupportedException(reason);
        }

        return mapped;
    }

    /// <summary>Gets the effective transform options of an envelope stream.</summary>
    /// <returns>The effective compression and encryption options.</returns>
    private (CompressionOption Compression, EncryptionOption Encryption) GetTransformOptions()
    {
        if (EnvelopeCompression is { } compression)
        {
            return (compression, EncryptionOption.RightsManagement);
        }

        var container = _parentStorage.Root;
        if (!InternalExists())
        {
            return (_compressionOption, _encryptionOption);
        }

        var path = _parentStorage.GetElementPath(_core.Name);
        if (container.EnvelopeCompression.HasValue)
        {
            return CompoundFileDataSpaces.GetOptions(container.RootNode, path);
        }

        // A stream that is stored compressed reports it, however its handle was made.
        return CompoundFileDataSpaces.FindCompressionPrimary(container.RootNode, path) is null ? (_compressionOption, _encryptionOption) : (CompressionOption.Maximum, _encryptionOption);
    }

    /// <summary>Checks that an existing stream can be opened with the requested access.</summary>
    /// <param name="flagsAccess">The access the stream is opened with.</param>
    private void OpenStreamOnParent(FileAccess flagsAccess)
    {
        _parentStorage.VerifyExists();
        if (!InternalExists())
        {
            throw new IOException(CompoundFileMessages.UnableToOpenStream);
        }

        if (flagsAccess != FileAccess.ReadWrite || _parentStorage.Root.OpenAccess != FileAccess.Read)
        {
            return;
        }

        throw new IOException(CompoundFileMessages.UnableToOpenStream);
    }

    /// <summary>Builds the caller-visible stream over the element content.</summary>
    /// <param name="access">The access of the stream object.</param>
    /// <param name="dataSpaced">Whether the element is in a data space. As in WPF, such a stream is returned unbuffered, and any other is buffered.</param>
    /// <returns>The stream.</returns>
    private Stream BuildStream(FileAccess access, bool dataSpaced)
    {
        var content = _parentStorage.FindNode().Children[_core.Name].Content;
        var container = _parentStorage.Root;
        if (!container.EnvelopeCompression.HasValue
            && CompoundFileDataSpaces.FindCompressionPrimary(container.RootNode, _parentStorage.GetElementPath(_core.Name)) is { } primary)
        {
            // The stored bytes are read and, after a change, written, whatever the access of the stream is.
            var stored = new CompoundFileStream(this, content, container.OpenAccess == FileAccess.Read ? FileAccess.Read : FileAccess.ReadWrite);
            return new CompoundFileCompressedStream(stored, primary, access);
        }

        var stream = new CompoundFileStream(this, content, access);
        return dataSpaced ? stream : new BufferedStream(stream);
    }

    /// <summary>Closes the stream most recently exposed through this handle, if any.</summary>
    private void ReleaseExposedStream()
    {
        var exposed = _core.ExposedStream;
        _core.ExposedStream = null;
        exposed?.Close();
    }
}
