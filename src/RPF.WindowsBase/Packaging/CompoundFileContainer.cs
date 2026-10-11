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
    /// <summary>The full path of the container file, or <see langword="null"/> when a caller's stream holds the container.</summary>
    private readonly string? _path;

    /// <summary>The sharing mode of the container file, which the file is reopened with after a commit.</summary>
    private readonly FileShare _share;

    /// <summary>Whether the container disposes its stream when it is closed.</summary>
    private readonly bool _ownsStream;

    /// <summary>Whether the container refuses changes.</summary>
    private readonly bool _readOnly;

    /// <summary>The root of the element tree.</summary>
    private readonly CompoundFileNode _rootNode;

    /// <summary>The root storage handle, created on first use.</summary>
    private StorageInfo? _root;

    /// <summary>The allocation tables of the committed layout, which also hold the stream the layout is read from.</summary>
    private CompoundFileTables _tables;

    /// <summary>Whether a storage or stream has been created or deleted since the last commit.</summary>
    private bool _structureChanged;

    /// <summary>Whether the container has been closed.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="CompoundFileContainer"/> class.</summary>
    /// <param name="tables">The allocation tables of the committed layout, which hold the container stream.</param>
    /// <param name="ownsStream">Whether the container disposes the stream when it is closed.</param>
    /// <param name="readOnly">Whether the container refuses changes.</param>
    /// <param name="rootNode">The root of the element tree.</param>
    /// <param name="path">The full path of the container file, or <see langword="null"/> when a caller's stream holds the container.</param>
    /// <param name="share">The sharing mode of the container file.</param>
    internal CompoundFileContainer(CompoundFileTables tables, bool ownsStream, bool readOnly, CompoundFileNode rootNode, string? path, FileShare share)
    {
        _tables = tables;
        _ownsStream = ownsStream;
        _readOnly = readOnly;
        _rootNode = rootNode;
        _path = path;
        _share = share;
    }

    /// <summary>Gets the current time as a FILETIME value, which is used for new elements.</summary>
    internal static long NowFileTime => TimeProvider.System.GetUtcNow().ToFileTime();

    /// <summary>Gets the root storage of the container.</summary>
    internal StorageInfo Root => _root ??= new(this);

    /// <summary>Gets the root node of the element tree.</summary>
    internal CompoundFileNode RootNode => _rootNode;

    /// <summary>Gets the compression of the rights-managed package stream, or null for other containers.</summary>
    internal CompressionOption? EnvelopeCompression { get; init; }

    /// <summary>Gets a value indicating whether the container has been closed.</summary>
    internal bool RootDisposed => _closed;

    /// <summary>
    /// Gets or sets the function that opens the container file for reading and writing, with the sharing mode of the container.
    /// A commit that reopens the file (see <see cref="KeepsImageHandle"/>) does so through it. Production code never assigns it; tests replace it
    /// to make a reopen fail.
    /// </summary>
    internal Func<string, FileShare, FileStream> ContainerFileOpener { get; set; } =
        static (path, share) => new FileStream(path, FileMode.Open, FileAccess.ReadWrite, share);

    /// <summary>
    /// Gets or sets the action that renames the temporary image over the container file. Production code never assigns it; tests replace it
    /// to make a commit fail the same way on every platform and under any account.
    /// </summary>
    internal Action<string, string> ContainerFileReplacer { get; set; } =
        static (source, destination) => File.Move(source, destination, overwrite: true);

    /// <summary>
    /// Gets or sets whether a commit keeps the handle of the new image as the container handle after the rename, which holds the sharing mode of
    /// the file without a gap. Windows cannot rename an open file that does not allow deletion, so there the old handle is closed, the image is
    /// renamed over the file and the file is reopened. Tests set it to run that sequence on other systems.
    /// </summary>
    internal bool KeepsImageHandle { get; set; } = !OperatingSystem.IsWindows();

    /// <summary>Gets the access mode of the container.</summary>
    internal FileAccess OpenAccess
    {
        get
        {
            CheckRootDisposedStatus();
            return _readOnly ? FileAccess.Read : FileAccess.ReadWrite;
        }
    }

    /// <summary>Records that a storage or stream was created or deleted, so that the next commit writes the element tree.</summary>
    internal void MarkStructureChanged() => _structureChanged = true;

    /// <summary>Writes the pending changes. Does nothing for a read-only container or when nothing has changed.</summary>
    internal void Flush()
    {
        CheckRootDisposedStatus();
        if (_readOnly)
        {
            return;
        }

        Commit();
    }

    /// <summary>
    /// Writes the buffered bytes of open streams, commits pending changes and releases the container. Calling it again has no effect.
    /// As in WPF, the container is released even when the commit fails. A commit that fails before the rename leaves the committed file as it
    /// was. Once the rename has replaced the file, the new file stays, even when reopening it fails.
    /// </summary>
    internal void Close()
    {
        if (_closed)
        {
            return;
        }

        try
        {
            // WPF closes the open streams after its commit, which writes their buffers. Closing them first puts them in the same commit.
            _root?.CloseOpenStreams();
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
                _tables.File.Dispose();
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

    /// <summary>Gives the image the permissions of the file it replaces, where the file system has them.</summary>
    /// <param name="target">The file that is replaced.</param>
    /// <param name="temporaryPath">The image.</param>
    private static void CopyFileMode(string target, string temporaryPath)
    {
        if (OperatingSystem.IsWindows() || !File.Exists(target))
        {
            return;
        }

        File.SetUnixFileMode(temporaryPath, File.GetUnixFileMode(target));
    }

    /// <summary>Resolves a symbolic link to the file it finally points to.</summary>
    /// <param name="path">The container path.</param>
    /// <returns>The path of the file to replace, which is <paramref name="path"/> unless it is a link.</returns>
    private static string ResolveLinkTarget(string path)
    {
        var info = new FileInfo(path);
        return info.LinkTarget is null ? path : info.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? path;
    }

    /// <summary>
    /// Writes the pending changes. The complete new image is always built in a temporary file first, so a failure while building it
    /// leaves the committed container unchanged.
    /// A path-backed container is then replaced by renaming the image over the file, which is atomic within one volume. A crash leaves
    /// either the old or the new container, and at worst an orphaned temporary file beside it.
    /// A stream-backed container is then rewritten in place from the image. If that copy fails part way, the caller's stream is left partly
    /// written. The in-memory tree is kept, but a later flush reads the unmodified streams through that same damaged stream, so it cannot
    /// restore them. The in-place rewrite is kept until the user decides how the stream commit should work.
    /// </summary>
    private void Commit()
    {
        if (!HasPendingChanges())
        {
            return;
        }

        if (_path is null)
        {
            CommitToStream();
        }
        else
        {
            CommitToFile(_path);
        }
    }

    /// <summary>Determines whether the element tree differs from the committed layout.</summary>
    /// <returns><see langword="true"/> when an element was created or deleted, or a stream was modified.</returns>
    private bool HasPendingChanges() => _structureChanged || _rootNode.HasModifiedContent();

    /// <summary>
    /// Builds the new image beside the container file, then renames it over the file. The image takes the permissions of the file it replaces,
    /// and a container path that is a symbolic link replaces the file the link points to, so that the link survives.
    /// A rename that fails leaves the committed file in place and the container bound to it. With <see cref="KeepsImageHandle"/>, the handle of
    /// the image becomes the container handle, so the sharing mode of the file is held without a gap and no reopen is needed. Otherwise the
    /// handle of the old file is closed for the rename and the file is reopened: a reopen that fails binds the tables to a stream that opens
    /// the file on first use, and reports the failure. A flush keeps the pending state, so the next flush rewrites the file. After a close the
    /// saved file stays, and the container is released.
    /// </summary>
    /// <param name="path">The full path of the container file.</param>
    /// <exception cref="IOException">The image could not be written, or the replaced file could not be reopened.</exception>
    private void CommitToFile(string path)
    {
        var target = ResolveLinkTarget(path);
        var temporaryPath = Path.Combine(Path.GetDirectoryName(target)!, $".{Path.GetFileName(target)}.{Path.GetRandomFileName()}");
        var keepHandle = KeepsImageHandle;
        FileStream? image = new(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, keepHandle ? _share : FileShare.None, CompoundFileConstants.FileBufferSize);
        try
        {
            var layout = CompoundFileWriter.Write(_rootNode, _tables.SectorShift, image);
            image.Flush(flushToDisk: true);
            CopyFileMode(target, temporaryPath);
            if (keepHandle)
            {
                ReplaceKeepingHandle(target, temporaryPath, layout, image);
                image = null;
                return;
            }

            image.Dispose();
            image = null;
            ReplaceAndReopen(target, temporaryPath, layout);
        }
        finally
        {
            image?.Dispose();
            CompoundFileHelpers.TryDelete(temporaryPath);
        }
    }

    /// <summary>
    /// Renames the image over the container file while the old handle stays open, then binds the container to the handle of the image. The
    /// image handle holds the sharing mode of the file from before the rename, so no other opener can slip in between the old and the new file.
    /// </summary>
    /// <param name="target">The full path of the file that is replaced.</param>
    /// <param name="temporaryPath">The path of the image.</param>
    /// <param name="layout">The layout that was written to the image.</param>
    /// <param name="image">The open image, which the container owns once this method has returned.</param>
    private void ReplaceKeepingHandle(string target, string temporaryPath, CompoundFileLayout layout, FileStream image)
    {
        var previous = _tables.File;
        ContainerFileReplacer(temporaryPath, target);
        Rebind(layout, new(image, _tables.SectorShift, layout.Fat, layout.MiniFat, layout.MiniStreamStart, layout.MiniStreamLength));
        previous.Dispose();
    }

    /// <summary>
    /// Closes the old handle, which the rename needs free, renames the image over the container file and opens the file again. If the rename
    /// fails, the tables are pointed at a reopened handle on the unchanged file.
    /// </summary>
    /// <param name="target">The full path of the file that is replaced.</param>
    /// <param name="temporaryPath">The path of the image.</param>
    /// <param name="layout">The layout that was written to the image.</param>
    private void ReplaceAndReopen(string target, string temporaryPath, CompoundFileLayout layout)
    {
        var replace = ContainerFileReplacer;
        _tables.File.Dispose();
        try
        {
            replace(temporaryPath, target);
        }
        catch
        {
            _tables.File = OpenOrDefer(target, out _);
            throw;
        }

        var committed = OpenOrDefer(target, out var reopenFailure);
        Rebind(layout, new(committed, _tables.SectorShift, layout.Fat, layout.MiniFat, layout.MiniStreamStart, layout.MiniStreamLength));
        if (reopenFailure is not null)
        {
            // The tables are bound to the new file, but its pending state is kept so that the next flush rewrites and reopens it.
            _structureChanged = true;
            throw new IOException(CompoundFileMessages.ContainerReopenFailed, reopenFailure);
        }
    }

    /// <summary>Builds the new image in a temporary file, then copies it over the caller's stream.</summary>
    private void CommitToStream()
    {
        var temporaryPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        using var image = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, CompoundFileConstants.FileBufferSize, FileOptions.DeleteOnClose);
        var layout = CompoundFileWriter.Write(_rootNode, _tables.SectorShift, image);
        image.Position = 0;
        var stream = _tables.File;
        stream.Position = 0;
        image.CopyTo(stream);
        stream.SetLength(image.Length);
        stream.Flush();
        Rebind(layout, new(stream, _tables.SectorShift, layout.Fat, layout.MiniFat, layout.MiniStreamStart, layout.MiniStreamLength));
    }

    /// <summary>Binds every stream to the committed layout, which releases the modified buffers.</summary>
    /// <param name="layout">The layout that was committed.</param>
    /// <param name="tables">The tables of the committed layout.</param>
    private void Rebind(CompoundFileLayout layout, CompoundFileTables tables)
    {
        foreach (var node in layout.Streams)
        {
            var content = node.Content!;
            content.Rebind(tables.CreateChain(node.StartSector, content.Length));
        }

        _tables = tables;
        _structureChanged = false;
    }

    /// <summary>
    /// Opens the container file with the sharing mode the container was opened with. When the open fails for any reason, the result opens it
    /// on first use instead, and <paramref name="failure"/> receives the exception. The tables must stay bound to a readable stream after a
    /// rename, so no failure may leave them bound to the disposed handle.
    /// </summary>
    /// <param name="path">The full path of the container file.</param>
    /// <param name="failure">Receives the exception that the open raised, or <see langword="null"/> when the file was opened.</param>
    /// <returns>The stream.</returns>
    private Stream OpenOrDefer(string path, out Exception? failure)
    {
        var opener = ContainerFileOpener;
        var share = _share;
        failure = null;
        try
        {
            return opener(path, share);
        }
        catch (Exception exception)
        {
            failure = exception;
            return new CompoundFileDeferredStream(() => opener(path, share));
        }
    }
}
