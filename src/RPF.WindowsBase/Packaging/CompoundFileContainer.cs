// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// The container of one compound file: its element tree, the stream that holds it and the commit and close lifecycle.
/// Changes are kept in memory and written as a complete, valid container on <see cref="Flush"/> and <see cref="Close"/>.
/// </summary>
internal sealed class CompoundFileContainer
{
    /// <summary>The stream that holds the committed container.</summary>
    private readonly Stream _stream;

    /// <summary>Whether the container disposes the stream when it is closed.</summary>
    private readonly bool _ownsStream;

    /// <summary>Whether the container refuses changes.</summary>
    private readonly bool _readOnly;

    /// <summary>The root of the element tree.</summary>
    private readonly CompoundFileNode _rootNode;

    /// <summary>The root storage handle, created on first use.</summary>
    private StorageInfo? _root;

    /// <summary>The allocation tables of the committed layout.</summary>
    private CompoundFileTables _tables;

    /// <summary>Whether the container has been closed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileContainer"/> class.</summary>
    /// <param name="stream">The stream that holds the container.</param>
    /// <param name="ownsStream">Whether the container disposes the stream when it is closed.</param>
    /// <param name="readOnly">Whether the container refuses changes.</param>
    /// <param name="rootNode">The root of the element tree.</param>
    /// <param name="tables">The allocation tables of the committed layout.</param>
    internal CompoundFileContainer(Stream stream, bool ownsStream, bool readOnly, CompoundFileNode rootNode, CompoundFileTables tables)
    {
        _stream = stream;
        _ownsStream = ownsStream;
        _readOnly = readOnly;
        _rootNode = rootNode;
        _tables = tables;
    }

    /// <summary>Gets the current time as a FILETIME value, which is used for new elements.</summary>
    internal static long NowFileTime => TimeProvider.System.GetUtcNow().ToFileTime();

    /// <summary>Gets the root storage of the container.</summary>
    internal StorageInfo Root => _root ??= new(this);

    /// <summary>Gets the root node of the element tree.</summary>
    internal CompoundFileNode RootNode => _rootNode;

    /// <summary>Gets a value indicating whether the container has been closed.</summary>
    internal bool RootDisposed => _closed;

    /// <summary>Gets the access mode of the container.</summary>
    internal FileAccess OpenAccess
    {
        get
        {
            CheckRootDisposedStatus();
            return _readOnly ? FileAccess.Read : FileAccess.ReadWrite;
        }
    }

    /// <summary>Writes the container as it currently stands. Does nothing for a read-only container.</summary>
    internal void Flush()
    {
        CheckRootDisposedStatus();
        if (_readOnly)
        {
            return;
        }

        Commit();
    }

    /// <summary>Commits pending changes and releases the container. Calling it again has no effect.</summary>
    internal void Close()
    {
        if (_closed)
        {
            return;
        }

        try
        {
            if (!_readOnly)
            {
                Commit();
            }
        }
        finally
        {
            _rootNode.ReleaseContents();
            _closed = true;
            if (_ownsStream)
            {
                _stream.Dispose();
            }
        }
    }

    /// <summary>Throws when the container has been closed.</summary>
    internal void CheckRootDisposedStatus()
    {
        if (!_closed)
        {
            return;
        }

        throw new ObjectDisposedException(null, CompoundFileMessages.StorageRootDisposed);
    }

    /// <summary>
    /// Serializes the element tree to a temporary file, then copies the result over the container stream.
    /// The original bytes are only read while the temporary file is built, so a failure leaves the container unchanged.
    /// </summary>
    private void Commit()
    {
        var temporaryPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var temporary = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, CompoundFileConstants.FileBufferSize, FileOptions.DeleteOnClose);
        var layout = CompoundFileWriter.Write(_rootNode, _tables.SectorShift, temporary);
        temporary.Position = 0;
        _stream.Position = 0;
        temporary.CopyTo(_stream);
        _stream.SetLength(temporary.Length);
        _stream.Flush();
        var tables = new CompoundFileTables(_stream, _tables.SectorShift, layout.Fat, layout.MiniFat, layout.MiniStreamStart, layout.MiniStreamLength);
        foreach (var node in layout.Streams)
        {
            var content = node.Content!;
            content.Rebind(tables.CreateChain(node.StartSector, content.Length));
        }

        _tables = tables;
    }
}
