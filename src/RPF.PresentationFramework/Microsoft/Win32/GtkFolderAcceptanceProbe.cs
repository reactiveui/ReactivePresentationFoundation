// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Validates an immutable selection on a separately bounded filesystem worker.</summary>
internal sealed class GtkFolderAcceptanceProbe : IDisposable
{
    /// <summary>Linux error code for a forbidden operation.</summary>
    private const int OperationNotPermitted = 1;

    /// <summary>Unix error code for a missing path component.</summary>
    private const int NoSuchFileOrDirectory = 2;

    /// <summary>Linux error code for denied access.</summary>
    private const int PermissionDenied = 13;

    /// <summary>Unix error code for a non-directory path component.</summary>
    private const int NotADirectory = 20;

    /// <summary>Linux error code for a path or component that is too long.</summary>
    private const int NameTooLong = 36;

    /// <summary>Linux error code for a symbolic-link cycle.</summary>
    private const int TooManySymbolicLinks = 40;

    /// <summary>Protects result publication.</summary>
    private readonly Lock _gate = new();

    /// <summary>The cancellable queued work.</summary>
    private readonly GtkFolderAcceptanceExecutor.Ticket _ticket;

    /// <summary>The completed selection; empty means invalid input.</summary>
    private string[]? _result;

    /// <summary>The original worker failure.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether result delivery has stopped.</summary>
    private bool _closed;

    /// <summary>Whether a result is available.</summary>
    private bool _ready;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderAcceptanceProbe"/> class.</summary>
    /// <param name="selection">Paths captured on the GTK owner thread.</param>
    /// <param name="dereferenceLinks">Whether to resolve directory links.</param>
    /// <param name="exists">Optional filesystem existence check.</param>
    /// <param name="resolve">Optional filesystem link resolver.</param>
    internal GtkFolderAcceptanceProbe(string[] selection, bool dereferenceLinks, Func<string, bool>? exists = null, Func<string, string>? resolve = null)
    {
        var snapshot = (string[])selection.Clone();
        _ticket = GtkFolderAcceptanceExecutor.Enqueue(() => Read(() => snapshot, dereferenceLinks, exists ?? CanOpenDirectory, resolve ?? ResolveLink));
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderAcceptanceProbe"/> class.</summary>
    /// <param name="selection">The snapshot resolver, without GTK access.</param>
    /// <param name="dereferenceLinks">Whether directory links should be resolved.</param>
    /// <param name="enqueue">Optional work scheduler.</param>
    internal GtkFolderAcceptanceProbe(Func<List<string>> selection, bool dereferenceLinks, Func<Action, GtkFolderAcceptanceExecutor.Ticket>? enqueue = null)
        : this(_ => selection(), dereferenceLinks, enqueue)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFolderAcceptanceProbe"/> class with cancellable selection capture.</summary>
    /// <param name="selection">The snapshot resolver with an operation-cancellation check.</param>
    /// <param name="dereferenceLinks">Whether directory links should be resolved.</param>
    /// <param name="enqueue">Optional work scheduler.</param>
    internal GtkFolderAcceptanceProbe(Func<Func<bool>, List<string>> selection, bool dereferenceLinks, Func<Action, GtkFolderAcceptanceExecutor.Ticket>? enqueue = null)
        => _ticket = (enqueue ?? GtkFolderAcceptanceExecutor.Enqueue)(() => Read(() => [.. selection(IsClosed)], dereferenceLinks, CanOpenDirectory, ResolveLink));

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _result = null;
            _error = null;
            _ready = false;
            _ = _ticket.Cancel();
        }
    }

    /// <summary>Consumes a completed result without doing filesystem work.</summary>
    /// <param name="selection">Validated paths, or empty for invalid input.</param>
    /// <returns>Whether work completed.</returns>
    internal bool TryTake(out string[] selection)
    {
        lock (_gate)
        {
            selection = [];
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            selection = _result ?? [];
            _result = null;
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Resolves a link unless its target became unavailable after validation.</summary>
    /// <param name="resolve">The filesystem link resolver.</param>
    /// <param name="path">The selected path, replaced by its resolved value on success.</param>
    /// <returns>Whether the link could be resolved.</returns>
    private static bool TryResolveLink(Func<string, string> resolve, ref string path)
    {
        try
        {
            path = resolve(path);
            return true;
        }
        catch (IOException exception) when (exception.InnerException is Win32Exception
            { NativeErrorCode: OperationNotPermitted or NoSuchFileOrDirectory or PermissionDenied or NotADirectory or NameTooLong or TooManySymbolicLinks })
        {
            return false;
        }
        catch (PathTooLongException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Checks a folder's readability while observing abandonment.</summary>
    /// <param name="path">The selected directory.</param>
    /// <returns>Whether the directory can be opened.</returns>
    private bool CanOpenDirectory(string path) => UnixFileSystemPath.CanOpenDirectory(path, IsClosed);

    /// <summary>Checks whether the owning dialog has abandoned this operation.</summary>
    /// <returns>Whether work must stop.</returns>
    private bool IsClosed()
    {
        lock (_gate)
        {
            return _closed;
        }
    }

    /// <summary>Checks for disposal before each selected-link lookup.</summary>
    /// <param name="path">The selected directory.</param>
    /// <returns>The directory or its resolved target.</returns>
    private string ResolveLink(string path) => UnixFileSystemPath.ResolveDirectoryLinkCancellable(path, IsClosed);

    /// <summary>Checks every path and publishes only a complete result.</summary>
    /// <param name="capture">Resolves paths from immutable captured state.</param>
    /// <param name="dereference">Whether directory links should be resolved.</param>
    /// <param name="exists">The filesystem existence check.</param>
    /// <param name="resolve">The filesystem link resolver.</param>
    private void Read(Func<string[]> capture, bool dereference, Func<string, bool> exists, Func<string, string> resolve)
    {
        string[] selection = [];
        ExceptionDispatchInfo? error = null;
        var resolvingLinks = false;
        try
        {
            lock (_gate)
            {
                if (_closed)
                {
                    return;
                }
            }

            selection = capture();
            selection = ValidateSelection(selection, exists);

            resolvingLinks = true;
            for (var index = 0; dereference && index < selection.Length; index++)
            {
                lock (_gate)
                {
                    if (_closed)
                    {
                        return;
                    }
                }

                if (!TryResolveLink(resolve, ref selection[index]))
                {
                    selection = [];
                    break;
                }
            }

            selection = ValidateResolvedSelection(selection, dereference, exists);
        }
        catch (Exception exception) when (!resolvingLinks && exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            selection = [];
        }
        catch (Exception exception)
        {
            error = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _result = selection;
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Rechecks a resolved selection because a link may disappear during metadata lookup.</summary>
    /// <param name="selection">The resolved selection.</param>
    /// <param name="dereference">Whether link resolution was performed.</param>
    /// <param name="exists">The filesystem existence check.</param>
    /// <returns>The selection, or empty if a directory is missing.</returns>
    private string[] ValidateResolvedSelection(string[] selection, bool dereference, Func<string, bool> exists) =>
        dereference ? ValidateSelection(selection, exists) : selection;

    /// <summary>Validates captured paths while skipping work after disposal.</summary>
    /// <param name="selection">The captured paths.</param>
    /// <param name="exists">The filesystem existence check.</param>
    /// <returns>The validated selection, or empty for missing or cancelled paths.</returns>
    private string[] ValidateSelection(string[] selection, Func<string, bool> exists)
    {
        foreach (var name in selection)
        {
            lock (_gate)
            {
                if (_closed)
                {
                    return [];
                }
            }

            GtkFileSystemPath.Validate(name);
            if (!exists(name))
            {
                return [];
            }
        }

        return selection;
    }
}
