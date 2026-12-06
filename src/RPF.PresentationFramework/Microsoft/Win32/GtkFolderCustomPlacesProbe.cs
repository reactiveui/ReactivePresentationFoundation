// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using System.Security;

namespace Microsoft.Win32;

/// <summary>Prepares custom shortcuts without blocking the GTK owner thread.</summary>
internal sealed class GtkFolderCustomPlacesProbe : IDisposable
{
    /// <summary>Protects result publication and cancellation.</summary>
    private readonly Lock _gate = new();

    /// <summary>The immutable descriptors captured on the dialog owner thread.</summary>
    private readonly Place?[] _places;

    /// <summary>The known-folder resolver, without GTK state.</summary>
    private readonly Func<Guid, string?, string?> _resolvePlace;

    /// <summary>The filesystem check, without GTK state.</summary>
    private readonly Func<string, bool>? _directoryExists;

    /// <summary>The owner-thread current directory used by relative custom places.</summary>
    private readonly string? _currentDirectory;

    /// <summary>Whether complete file-dialog paths bypass the folder chooser's native-string prefix.</summary>
    private readonly bool _fileDialog;

    /// <summary>The captured directory failure, deferred until a file-dialog relative path needs it.</summary>
    private readonly ExceptionDispatchInfo? _currentDirectoryError;

    /// <summary>The cancellable queued read.</summary>
    private readonly GtkFolderCustomPlacesExecutor.Ticket? _ticket;

    /// <summary>The prepared shortcuts in their original order, including duplicates.</summary>
    private string[] _paths = [];

    /// <summary>The original resolution failure for delivery on the owner thread.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether an unconsumed result is available.</summary>
    private bool _ready;

    /// <summary>Whether delivery and further filesystem work have stopped.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderCustomPlacesProbe"/> class.</summary>
    /// <param name="places">The owner-thread shortcut collection to snapshot, if any.</param>
    /// <param name="resolvePlace">An optional known-folder resolver for tests.</param>
    /// <param name="directoryExists">An optional filesystem check for tests.</param>
    /// <param name="useCapturedDirectory">Whether to use the supplied startup directory instead of capturing it now.</param>
    /// <param name="capturedDirectory">The earlier startup directory, or null if it was unavailable.</param>
    /// <param name="canContinue">An optional owner-thread check after collection callbacks.</param>
    /// <param name="fileDialog">Selects complete file-dialog paths and carries an earlier process-directory capture failure.</param>
    internal GtkFolderCustomPlacesProbe(
        IList<FileDialogCustomPlace>? places,
        Func<Guid, string?, string?>? resolvePlace = null,
        Func<string, bool>? directoryExists = null,
        bool useCapturedDirectory = false,
        string? capturedDirectory = null,
        Func<bool>? canContinue = null,
        FileDialogOptions? fileDialog = null)
    {
        _places = SnapshotPlaces(places, canContinue);
        _resolvePlace = resolvePlace ?? GtkKnownFolders.Resolve;
        _directoryExists = directoryExists;
        _fileDialog = fileDialog is not null;
        if (canContinue?.Invoke() == false)
        {
            _closed = true;
            return;
        }

        if (directoryExists is null && _places.Length != 0)
        {
            var currentDirectoryError = fileDialog?.CurrentDirectoryError;
            _currentDirectory = useCapturedDirectory ? capturedDirectory : CaptureCurrentDirectory(out currentDirectoryError);
            _currentDirectoryError = currentDirectoryError;
        }

        if (_places.Length == 0)
        {
            _ready = true;
        }
        else
        {
            _ticket = GtkFolderCustomPlacesExecutor.Enqueue(Read);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _ready = false;
            _paths = [];
            _error = null;
            _ = _ticket?.Cancel();
        }
    }

    /// <summary>Consumes the prepared shortcuts or original failure without filesystem work.</summary>
    /// <param name="paths">The existing shortcuts in collection order.</param>
    /// <returns>Whether the one-shot result was available.</returns>
    internal bool TryTake(out string[] paths)
    {
        lock (_gate)
        {
            paths = [];
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            paths = _paths;
            _paths = [];
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Captures the owner-thread directory without failing absolute custom places.</summary>
    /// <param name="error">The capture failure for later relative-path resolution.</param>
    /// <returns>The current directory, or null when it is unavailable.</returns>
    private static string? CaptureCurrentDirectory(out ExceptionDispatchInfo? error)
    {
        error = null;
        try
        {
            return Environment.CurrentDirectory;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            error = ExceptionDispatchInfo.Capture(exception);
            return null;
        }
    }

    /// <summary>Snapshots descriptors while respecting closure during collection callbacks.</summary>
    /// <param name="places">The collection to snapshot.</param>
    /// <param name="canContinue">Checks whether the dialog remains open.</param>
    /// <returns>The descriptors captured before closure.</returns>
    private static Place?[] SnapshotPlaces(IList<FileDialogCustomPlace>? places, Func<bool>? canContinue)
    {
        var snapshot = new List<Place?>();
        if (places is not null && (canContinue?.Invoke() ?? true) && places.Count != 0 && (canContinue?.Invoke() ?? true))
        {
            CaptureEnumerator(places, snapshot, canContinue);
        }

        return [.. snapshot];
    }

    /// <summary>Stops collection callbacks when the owning chooser closes.</summary>
    /// <param name="places">The caller-owned collection.</param>
    /// <param name="snapshot">The captured descriptors.</param>
    /// <param name="canContinue">Checks whether the chooser remains available.</param>
    private static void CaptureEnumerator(IList<FileDialogCustomPlace> places, List<Place?> snapshot, Func<bool>? canContinue)
    {
        using var enumerator = places.GetEnumerator();
        while ((canContinue?.Invoke() ?? true) && enumerator.MoveNext())
        {
            if (canContinue?.Invoke() == false)
            {
                break;
            }

            var place = enumerator.Current;
            if (canContinue?.Invoke() == false)
            {
                break;
            }

            snapshot.Add(place is null ? null : new(place.KnownFolder, place.Path));
        }
    }

    /// <summary>Resolves, validates and checks each shortcut in order on the dedicated worker.</summary>
    private void Read()
    {
        var paths = new List<string>();
        ExceptionDispatchInfo? error = null;
        try
        {
            foreach (var place in _places)
            {
                if (IsClosed())
                {
                    return;
                }

                // A null descriptor retains its original dereference failure at this position.
                var path = _resolvePlace(place!.KnownFolder, place.Path);
                if (IsClosed())
                {
                    return;
                }

                path = path is null || _fileDialog ? path : FolderDialogNameSyntax.InitialName(path);
                GtkFileSystemPath.Validate(path);
                if (IsClosed())
                {
                    return;
                }

                var usable = ResolveUsablePath(path);
                if (usable is not null)
                {
                    paths.Add(usable);
                }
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
                _paths = [.. paths];
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Resolves a valid shortcut or invokes an injected filesystem check.</summary>
    /// <param name="path">The known-folder or literal path.</param>
    /// <returns>The usable path, or null.</returns>
    private string? ResolveUsablePath(string? path)
    {
        if (path is null)
        {
            return null;
        }

        if (path == ".")
        {
            throw new ArgumentException("A single-dot custom place cannot be resolved by the Shell.", nameof(path));
        }

        if (_directoryExists is { } exists)
        {
            return exists(path) ? path : null;
        }

        return ResolveDirectoryAtCapture(path);
    }

    /// <summary>Checks cancellation between potentially blocking operations.</summary>
    /// <returns>Whether the dialog no longer needs a result.</returns>
    private bool IsClosed()
    {
        lock (_gate)
        {
            return _closed;
        }
    }

    /// <summary>Resolves relative paths against the process directory captured before dispatcher reentry.</summary>
    /// <param name="path">The resolved custom-place path.</param>
    /// <returns>An absolute existing directory, or null when unavailable.</returns>
    private string? ResolveDirectoryAtCapture(string path)
    {
        try
        {
            if (path.Length == 0 || Path.IsPathFullyQualified(path))
            {
                return UnixFileSystemPath.ResolveDirectoryHintCancellable(path, IsClosed);
            }

            if (_fileDialog)
            {
                _currentDirectoryError?.Throw();
            }

            return _currentDirectory is null ? null : UnixFileSystemPath.ResolveDirectoryHintCancellable(Path.Combine(_currentDirectory, path), IsClosed);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Selects file-dialog path semantics while retaining a deferred process-directory failure.</summary>
    /// <param name="CurrentDirectoryError">The earlier process-directory capture failure, if any.</param>
    internal sealed record FileDialogOptions(ExceptionDispatchInfo? CurrentDirectoryError = null);

    /// <summary>An immutable shortcut descriptor, without a reference to the dialog model.</summary>
    /// <param name="KnownFolder">The captured known-folder identifier.</param>
    /// <param name="Path">The captured literal path.</param>
    private sealed record Place(Guid KnownFolder, string? Path);
}
