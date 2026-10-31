// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.IO.Packaging;

/// <summary>Class for manipulating storages in a compound file container.</summary>
public partial class StorageInfo
{
    /// <summary>The name of the reserved stream that holds an encrypted package.</summary>
    private const string EncryptedPackageStreamName = "EncryptedPackage";

    /// <summary>The storage that holds this storage, or <see langword="null"/> for the root.</summary>
    private readonly StorageInfo _parentStorage;

    /// <summary>The container that owns this storage.</summary>
    private readonly CompoundFileContainer _container;

    /// <summary>The shared state of this storage name.</summary>
    private readonly StorageInfoCore _core;

    /// <summary>Initializes a new instance of the <see cref="StorageInfo"/> class for the root storage of a container.</summary>
    /// <param name="container">The container.</param>
    internal StorageInfo(CompoundFileContainer container)
    {
        _container = container;
        _core = new(null);
    }

    /// <summary>Initializes a new instance of the <see cref="StorageInfo"/> class for a child storage of a parent storage.</summary>
    /// <param name="parent">The parent storage.</param>
    /// <param name="fileName">The name of the child storage.</param>
    internal StorageInfo(StorageInfo parent, string fileName)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(fileName);
        _parentStorage = parent;
        _container = parent._container;
        _core = parent.CoreForChildStorage(fileName);
    }

    /// <summary>Gets the name of the storage. The root storage has no name.</summary>
    public string Name
    {
        get
        {
            CheckDisposedStatus();
            return _core.Name;
        }
    }

    /// <summary>Determines whether a stream exists in this storage.</summary>
    /// <param name="name">The stream name.</param>
    /// <returns><see langword="true"/> when the stream exists.</returns>
    public bool StreamExists(string name)
    {
        CheckDisposedStatus();
        var streamInfo = new StreamInfo(this, name);
        return streamInfo.InternalExists();
    }

    /// <summary>Determines whether a child storage exists in this storage.</summary>
    /// <param name="name">The storage name.</param>
    /// <returns><see langword="true"/> when the child storage exists.</returns>
    public bool SubStorageExists(string name)
    {
        var storageInfo = new StorageInfo(this, name);
        return storageInfo.InternalExists(name);
    }

    /// <summary>Creates a child storage.</summary>
    /// <param name="name">The name of the new storage.</param>
    /// <returns>A handle to the new storage.</returns>
    public StorageInfo CreateSubStorage(string name)
    {
        CheckDisposedStatus();
        ArgumentNullException.ThrowIfNull(name);
        return CreateStorage(name);
    }

    /// <summary>Gets a handle to an existing child storage.</summary>
    /// <param name="name">The storage name.</param>
    /// <returns>A handle to the child storage.</returns>
    public StorageInfo GetSubStorageInfo(string name)
    {
        var storageInfo = new StorageInfo(this, name);
        if (storageInfo.InternalExists(name))
        {
            return storageInfo;
        }

        throw new IOException(CompoundFileMessages.StorageNotExist);
    }

    /// <summary>Gets handles to every child storage, sorted by name with shorter names first. Reserved names are not returned.</summary>
    /// <returns>The child storage handles.</returns>
    public StorageInfo[] GetSubStorages()
    {
        CheckDisposedStatus();
        VerifyExists();
        var visible = Array.FindAll(CompoundFileHelpers.ToEntries(FindNode().Children), CompoundFileHelpers.IsVisibleStorage);
        return Array.ConvertAll(visible, child => new StorageInfo(this, child.Key));
    }

    /// <summary>Creates a stream with no compression and no encryption.</summary>
    /// <param name="name">The name of the new stream.</param>
    /// <returns>A handle to the new stream.</returns>
    public StreamInfo CreateStream(string name) => CreateStream(name, CompressionOption.NotCompressed, EncryptionOption.None);

    /// <summary>Creates a stream.</summary>
    /// <param name="name">The name of the new stream.</param>
    /// <param name="compressionOption">The compression option.</param>
    /// <param name="encryptionOption">The encryption option.</param>
    /// <returns>A handle to the new stream.</returns>
    public StreamInfo CreateStream(string name, CompressionOption compressionOption, EncryptionOption encryptionOption)
    {
        CheckDisposedStatus();
        ArgumentNullException.ThrowIfNull(name);
        if (string.Equals(name, EncryptedPackageStreamName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, CompoundFileMessages.StreamNameNotValidFormat, name));
        }

        var streamInfo = new StreamInfo(this, name, compressionOption, encryptionOption);
        if (streamInfo.InternalExists())
        {
            throw new IOException(CompoundFileMessages.StreamAlreadyExist);
        }

        if (compressionOption != CompressionOption.NotCompressed)
        {
            throw new NotSupportedException(CompoundFileMessages.CompressionNotSupported);
        }

        if (encryptionOption == EncryptionOption.RightsManagement)
        {
            throw new NotSupportedException(CompoundFileMessages.RightsManagementNotSupported);
        }

        streamInfo.Create();
        return streamInfo;
    }

    /// <summary>Gets a handle to an existing stream.</summary>
    /// <param name="name">The stream name.</param>
    /// <returns>A handle to the stream.</returns>
    public StreamInfo GetStreamInfo(string name)
    {
        CheckDisposedStatus();
        ArgumentNullException.ThrowIfNull(name);
        var streamInfo = new StreamInfo(this, name);
        if (streamInfo.InternalExists())
        {
            return streamInfo;
        }

        throw new IOException(CompoundFileMessages.StreamNotExist);
    }

    /// <summary>Gets handles to every stream in this storage, sorted by name with shorter names first. Reserved names are not returned.</summary>
    /// <returns>The stream handles.</returns>
    public StreamInfo[] GetStreams()
    {
        CheckDisposedStatus();
        VerifyExists();
        var visible = Array.FindAll(CompoundFileHelpers.ToEntries(FindNode().Children), CompoundFileHelpers.IsVisibleStream);
        return Array.ConvertAll(visible, child => new StreamInfo(this, child.Key));
    }

    /// <summary>Deletes a stream. Nothing happens when the stream does not exist.</summary>
    /// <param name="name">The stream name.</param>
    public void DeleteStream(string name)
    {
        CheckDisposedStatus();
        ArgumentNullException.ThrowIfNull(name);
        new StreamInfo(this, name).Delete();
    }

    /// <summary>Deletes a child storage and everything in it. Nothing happens when the storage does not exist.</summary>
    /// <param name="name">The storage name.</param>
    public void DeleteSubStorage(string name)
    {
        CheckDisposedStatus();
        ArgumentNullException.ThrowIfNull(name);
        var storageInfo = new StorageInfo(this, name);
        if (!storageInfo.InternalExists(name))
        {
            return;
        }

        DestroyElement(name);
    }
}
