// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Resolves folder startup hints without blocking the GTK owner thread.</summary>
internal sealed class GtkFolderInitialDirectoryProbe : IDisposable
{
    /// <summary>Protects result publication and disposal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The captured process directory used by every relative hint.</summary>
    private readonly string _currentDirectory;

    /// <summary>A failure to capture the process directory, required only for relative hints.</summary>
    private readonly ExceptionDispatchInfo? _currentDirectoryError;

    /// <summary>The filesystem resolver, without GTK state.</summary>
    private readonly Func<string, string?> _resolveDirectory;

    /// <summary>The optional persistent-state reader, without GTK state.</summary>
    private readonly Func<Guid, string?> _readRemembered;

    /// <summary>The cancellable queued operation.</summary>
    private readonly GtkFolderInitialDirectoryExecutor.Ticket _ticket;

    /// <summary>The resolved folder, or an empty string if no hint is usable.</summary>
    private string _directory = string.Empty;

    /// <summary>The original resolution failure to rethrow on the owner thread.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether a result is ready for consumption.</summary>
    private bool _ready;

    /// <summary>Whether delivery and further precedence checks have stopped.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderInitialDirectoryProbe"/> class.</summary>
    /// <param name="initial">The captured initial-directory hint.</param>
    /// <param name="fallback">The captured default-directory hint.</param>
    /// <param name="client">The captured optional client identity.</param>
    /// <param name="currentDirectory">The process directory captured during dialog setup.</param>
    /// <param name="resolveDirectory">An optional filesystem resolver for testing.</param>
    /// <param name="readRemembered">An optional persistent-state reader.</param>
    /// <param name="currentDirectoryError">A captured failure to obtain the process directory.</param>
    internal GtkFolderInitialDirectoryProbe(
        string initial,
        string fallback,
        Guid? client,
        string currentDirectory,
        Func<string, string?>? resolveDirectory = null,
        Func<Guid, string?>? readRemembered = null,
        ExceptionDispatchInfo? currentDirectoryError = null)
    {
        _currentDirectory = currentDirectory;
        _currentDirectoryError = currentDirectoryError;
        _resolveDirectory = resolveDirectory ?? ResolveDirectory;
        _readRemembered = readRemembered ?? (static _ => null);
        _ticket = GtkFolderInitialDirectoryExecutor.Enqueue(() => Read(initial, fallback, client));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _ready = false;
            _directory = string.Empty;
            _error = null;
            _ = _ticket.Cancel();
        }
    }

    /// <summary>Consumes the result without performing filesystem or persistent-state work.</summary>
    /// <param name="directory">The resolved folder, or an empty string if no hint is usable.</param>
    /// <returns>Whether resolution has completed.</returns>
    internal bool TryTake(out string directory)
    {
        lock (_gate)
        {
            directory = string.Empty;
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            directory = _directory;
            _directory = string.Empty;
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Evaluates hints in WPF precedence order on the independent bounded worker.</summary>
    /// <param name="initial">The initial-directory hint.</param>
    /// <param name="fallback">The default-directory hint.</param>
    /// <param name="client">The optional client identity.</param>
    private void Read(string initial, string fallback, Guid? client)
    {
        string? directory = null;
        ExceptionDispatchInfo? error = null;
        try
        {
            directory = Resolve(initial);
            if (directory is null && !IsClosed() && client is Guid value)
            {
                directory = Resolve(_readRemembered(value));
            }

            if (directory is null && !IsClosed())
            {
                directory = Resolve(fallback);
            }
        }
        catch (Exception exception)
        {
            error = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            if (!_closed)
            {
                _directory = directory ?? string.Empty;
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Resolves a visited hint against the captured directory without erasing parent traversal.</summary>
    /// <param name="path">The hint to resolve.</param>
    /// <returns>The usable folder, or null.</returns>
    private string? Resolve(string? path)
    {
        if (IsClosed() || string.IsNullOrEmpty(path))
        {
            return null;
        }

        GtkFileSystemPath.Validate(path);
        try
        {
            if (Path.IsPathFullyQualified(path))
            {
                return _resolveDirectory(path);
            }

            _currentDirectoryError?.Throw();
            return _resolveDirectory(Path.Combine(_currentDirectory, path));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Checks cancellation between potentially blocking precedence steps.</summary>
    /// <returns>Whether the dialog no longer needs a result.</returns>
    private bool IsClosed()
    {
        lock (_gate)
        {
            return _closed;
        }
    }

    /// <summary>Checks cancellation inside the default hint resolver.</summary>
    /// <param name="path">The anchored hint.</param>
    /// <returns>The resolved directory, or null when unavailable.</returns>
    private string? ResolveDirectory(string path) => UnixFileSystemPath.ResolveDirectoryHintCancellable(path, IsClosed);
}
