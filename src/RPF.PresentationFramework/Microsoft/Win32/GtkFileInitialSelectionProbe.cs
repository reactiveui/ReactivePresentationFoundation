// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Prepares file startup paths on the bounded startup executor without GTK state.</summary>
internal sealed partial class GtkFileInitialSelectionProbe : IDisposable
{
    /// <summary>Protects publication and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The captured process directory.</summary>
    private readonly string _currentDirectory;

    /// <summary>The deferred failure to capture the process directory.</summary>
    private readonly ExceptionDispatchInfo? _currentDirectoryError;

    /// <summary>The directory hint resolver.</summary>
    private readonly Func<string, string?> _resolveDirectory;

    /// <summary>The cancellation-aware persistent-state reader.</summary>
    private readonly Func<Guid, Func<bool>, string?> _readRemembered;

    /// <summary>The cancellation-aware file-name resolver.</summary>
    private readonly Func<string, string?, Func<bool>, string?> _resolveEntry;

    /// <summary>The directory existence reader.</summary>
    private readonly Func<string, bool> _directoryExists;

    /// <summary>The cancellable queued work.</summary>
    private readonly GtkFolderInitialDirectoryExecutor.Ticket? _ticket;

    /// <summary>The folder to apply to the native chooser.</summary>
    private string _directory = string.Empty;

    /// <summary>The optional file-name path to apply.</summary>
    private string? _path;

    /// <summary>The original worker failure.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether a result awaits consumption.</summary>
    private bool _ready;

    /// <summary>Whether result delivery and further work have stopped.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFileInitialSelectionProbe"/> class.</summary>
    /// <param name="initial">The initial-directory hint.</param>
    /// <param name="fallback">The default-directory hint.</param>
    /// <param name="client">The optional client identity.</param>
    /// <param name="currentDirectory">The captured process directory.</param>
    /// <param name="name">The captured file-name hint.</param>
    /// <param name="operations">Optional filesystem and history operations.</param>
    /// <param name="currentDirectoryError">A captured process-directory failure.</param>
    internal GtkFileInitialSelectionProbe(
        string initial,
        string fallback,
        Guid? client,
        string currentDirectory,
        string name,
        GtkFileInitialSelectionOperations? operations = null,
        ExceptionDispatchInfo? currentDirectoryError = null)
    {
        _currentDirectory = currentDirectory;
        _currentDirectoryError = currentDirectoryError;
        operations ??= new();
        _resolveDirectory = operations.ResolveDirectory ?? ResolveDirectory;
        _readRemembered = operations.ReadRemembered ?? (static (_, _) => null);
        _resolveEntry = operations.ResolveEntry ?? UnixFileSystemPath.ResolveEntryCancellable;
        _directoryExists = operations.DirectoryExists ?? Directory.Exists;
        if (initial.Length == 0 && fallback.Length == 0 && client is null && name.Length == 0)
        {
            _ready = true;
        }
        else
        {
            _ticket = GtkFolderInitialDirectoryExecutor.Enqueue(() => Read(initial, fallback, client, name));
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            Volatile.Write(ref _closed, true);
            _ready = false;
            _directory = string.Empty;
            _path = null;
            _error = null;
            _ = _ticket?.Cancel();
        }
    }

    /// <summary>Consumes the prepared paths without filesystem or GTK operations.</summary>
    /// <param name="directory">The usable initial directory, or an empty string.</param>
    /// <param name="path">The resolved file-name path, or null.</param>
    /// <returns>Whether preparation has completed.</returns>
    internal bool TryTake(out string directory, out string? path)
    {
        lock (_gate)
        {
            directory = string.Empty;
            path = null;
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            directory = _directory;
            path = _path;
            _directory = string.Empty;
            _path = null;
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Resolves hints and the name in the existing file chooser's lazy order.</summary>
    /// <param name="initial">The initial directory.</param>
    /// <param name="fallback">The default directory.</param>
    /// <param name="client">The optional client identity.</param>
    /// <param name="name">The initial file name.</param>
    private void Read(string initial, string fallback, Guid? client, string name)
    {
        var directory = string.Empty;
        string? path = null;
        ExceptionDispatchInfo? error = null;
        try
        {
            var selected = Resolve(initial);
            if (selected is null && !IsClosed() && client is Guid value)
            {
                selected = Resolve(_readRemembered(value, IsClosed));
            }

            selected ??= Resolve(fallback);
            selected ??= string.Empty;
            if (!IsClosed() && _directoryExists(selected))
            {
                directory = Path.GetFullPath(selected);
                selected = directory;
            }

            path = ResolveName(name, selected);
        }
        catch (Exception exception)
        {
            error = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _directory = directory;
                _path = path;
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Checks cancellation between filesystem and history operations.</summary>
    /// <returns>Whether the operation is no longer needed.</returns>
    private bool IsClosed() => Volatile.Read(ref _closed);
}
