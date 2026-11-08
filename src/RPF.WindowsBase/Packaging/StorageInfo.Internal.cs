// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

namespace System.IO.Packaging;

/// <summary>The internal behavior of <see cref="StorageInfo"/>: element lookup, creation, destruction and disposal state.</summary>
public partial class StorageInfo
{
    /// <summary>Gets the container that owns this storage.</summary>
    internal CompoundFileContainer Root
    {
        get
        {
            CheckDisposedStatus();
            return _container;
        }
    }

    /// <summary>Gets a value indicating whether this storage exists in the container.</summary>
    internal bool Exists
    {
        get
        {
            CheckDisposedStatus();
            return InternalExists();
        }
    }

    /// <summary>Gets a value indicating whether this storage, its parent chain or its container has been deleted or closed.</summary>
    internal bool StorageDisposed
    {
        get
        {
            for (var current = this; current._parentStorage is not null; current = current._parentStorage)
            {
                if (current._core.Name is null)
                {
                    return true;
                }
            }

            return _container.RootDisposed;
        }
    }

    /// <summary>Gets the element node of this storage, or <see langword="null"/> when the storage does not exist.</summary>
    /// <returns>The storage node.</returns>
    internal CompoundFileNode FindNode()
    {
        if (_parentStorage is null)
        {
            return _container.RootNode;
        }

        var path = new Stack<string>();
        for (var current = this; current._parentStorage is not null; current = current._parentStorage)
        {
            if (current._core.Name is null)
            {
                return null;
            }

            path.Push(current._core.Name);
        }

        var node = _container.RootNode;
        while (path.TryPop(out var name))
        {
            if (!node.Children.TryGetValue(name, out var child) || !child.IsStorage)
            {
                return null;
            }

            node = child;
        }

        return node;
    }

    /// <summary>Builds the logical compound-file path of a child of this storage.</summary>
    /// <param name="elementName">The child's name.</param>
    /// <returns>The path components separated by backslashes.</returns>
    internal string GetElementPath(string elementName)
    {
        if (_parentStorage is null)
        {
            return elementName;
        }

        var path = new Stack<string>();
        path.Push(elementName);
        for (var current = this; current._parentStorage is not null; current = current._parentStorage)
        {
            path.Push(current._core.Name);
        }

        return string.Join('\\', path);
    }

    /// <summary>Creates this storage, and the storages above it, when it does not exist.</summary>
    internal void Create()
    {
        CheckDisposedStatus();
        if (_parentStorage is null)
        {
            return;
        }

        if (!_parentStorage.Exists)
        {
            _parentStorage.Create();
        }

        if (InternalExists())
        {
            return;
        }

        _ = _parentStorage.CreateStorage(_core.Name);
    }

    /// <summary>Throws when this storage does not exist.</summary>
    internal void VerifyExists()
    {
        if (InternalExists())
        {
            return;
        }

        throw new DirectoryNotFoundException(CompoundFileMessages.CanNotOnNonExistStorage);
    }

    /// <summary>Gets or creates the shared core of a child storage name.</summary>
    /// <param name="name">The child name.</param>
    /// <returns>The core.</returns>
    internal StorageInfoCore CoreForChildStorage(string name)
    {
        CheckDisposedStatus();
        if (_core.Streams.ContainsKey(name))
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, CompoundFileMessages.NameAlreadyInUseFormat, name));
        }

        if (!_core.Storages.TryGetValue(name, out var child))
        {
            child = new(name);
            _core.Storages.Add(name, child);
        }

        return child;
    }

    /// <summary>Gets or creates the shared core of a child stream name.</summary>
    /// <param name="name">The child name.</param>
    /// <returns>The core.</returns>
    internal StreamInfoCore CoreForChildStream(string name)
    {
        CheckDisposedStatus();
        if (_core.Storages.ContainsKey(name))
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, CompoundFileMessages.NameAlreadyInUseFormat, name));
        }

        if (!_core.Streams.TryGetValue(name, out var child))
        {
            child = new(name);
            _core.Streams.Add(name, child);
        }

        return child;
    }

    /// <summary>Throws when this storage has been deleted or its container closed.</summary>
    internal void CheckDisposedStatus()
    {
        if (!StorageDisposed)
        {
            return;
        }

        throw new ObjectDisposedException(null, CompoundFileMessages.StorageInfoDisposed);
    }

    /// <summary>Determines whether a child storage with the given name exists.</summary>
    /// <param name="name">The child name.</param>
    /// <returns><see langword="true"/> when the child storage exists.</returns>
    internal bool InternalExists(string name)
    {
        // The root storage always exists.
        if (_parentStorage is null)
        {
            return true;
        }

        if (_parentStorage.FindNode() is not { } parent)
        {
            return false;
        }

        return CanOpenStorage(parent, name);
    }

    /// <summary>Determines whether this storage exists under its current name.</summary>
    /// <returns><see langword="true"/> when the storage exists.</returns>
    internal bool InternalExists()
    {
        if (_parentStorage is null)
        {
            return true;
        }

        return InternalExists(_core.Name);
    }

    /// <summary>Removes a child element, its data space map entries, and its handles, releasing its content.</summary>
    /// <param name="elementName">The name of the child element, which must exist.</param>
    internal void DestroyElement(string elementName)
    {
        if (_container.OpenAccess == FileAccess.Read)
        {
            throw new UnauthorizedAccessException(CompoundFileMessages.CanNotDeleteInReadOnly);
        }

        var children = FindNode().Children;
        if (children.TryGetValue(elementName, out var node))
        {
            // The map is updated before the element goes, so that the entries are still resolved against the tree.
            CompoundFileDataSpaces.RemoveMappingsFor(_container.RootNode, GetElementPath(elementName), node.IsStorage);
            _ = children.Remove(elementName);
            node.ReleaseContents();
            _container.MarkStructureChanged();
        }

        RetireStorageCore(elementName);
        RetireStreamCore(elementName);
    }

    /// <summary>Closes the most recently exposed stream of every stream handle below this storage, which writes its buffered bytes, as WPF does on close.</summary>
    internal void CloseOpenStreams()
    {
        var pending = new Stack<StorageInfoCore>();
        var reverse = new Stack<StorageInfoCore>();
        pending.Push(_core);
        while (pending.TryPop(out var core))
        {
            foreach (var streamCore in core.Streams.Values)
            {
                streamCore.ExposedStream?.Close();
            }

            foreach (var storageCore in core.Storages.Values)
            {
                reverse.Push(storageCore);
            }

            while (reverse.TryPop(out var storageCore))
            {
                pending.Push(storageCore);
            }
        }
    }

    /// <summary>Determines whether a child storage can be opened under the given name, failing on names the container cannot hold.</summary>
    /// <param name="node">The parent storage node.</param>
    /// <param name="name">The child name.</param>
    /// <returns><see langword="true"/> when a child storage with that name exists.</returns>
    private static bool CanOpenStorage(CompoundFileNode node, string name)
    {
        if (!CompoundFileNameComparer.IsValidElementName(name))
        {
            throw new IOException(CompoundFileMessages.CanNotOpenStorage);
        }

        return node.Children.TryGetValue(name, out var child) && child.IsStorage;
    }

    /// <summary>Retires the core of a deleted child storage, so that its handles report disposal.</summary>
    /// <param name="elementName">The child name.</param>
    private void RetireStorageCore(string elementName)
    {
        if (!_core.Storages.TryGetValue(elementName, out var storageCore))
        {
            return;
        }

        _ = _core.Storages.Remove(elementName);
        storageCore.Name = null;
    }

    /// <summary>Retires the core of a deleted child stream, closing the stream it exposed.</summary>
    /// <param name="elementName">The child name.</param>
    private void RetireStreamCore(string elementName)
    {
        if (!_core.Streams.TryGetValue(elementName, out var streamCore))
        {
            return;
        }

        _ = _core.Streams.Remove(elementName);
        CompoundFileHelpers.CloseExposedStream(streamCore);
        streamCore.Name = null;
    }

    /// <summary>Creates a child storage element.</summary>
    /// <param name="name">The new storage name.</param>
    /// <returns>A handle to the new storage.</returns>
    private StorageInfo CreateStorage(string name)
    {
        var newSubStorage = new StorageInfo(this, name);
        if (newSubStorage.InternalExists(name))
        {
            throw new IOException(CompoundFileMessages.StorageAlreadyExist);
        }

        VerifyExists();
        if (_container.OpenAccess == FileAccess.Read)
        {
            throw new UnauthorizedAccessException(CompoundFileMessages.CanNotCreateAccessDenied);
        }

        if (!CompoundFileNameComparer.IsValidElementName(name))
        {
            throw new IOException(CompoundFileMessages.UnableToCreateStorage);
        }

        var children = FindNode().Children;
        if (children.ContainsKey(name))
        {
            throw new IOException(CompoundFileMessages.UnableToCreateStorage);
        }

        var created = CompoundFileNode.CreateStorage(name);
        var now = CompoundFileContainer.NowFileTime;
        created.CreationTime = now;
        created.ModificationTime = now;
        children.Add(name, created);
        _container.MarkStructureChanged();
        return newSubStorage;
    }
}
