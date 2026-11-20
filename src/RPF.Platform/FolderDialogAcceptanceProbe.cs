// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Platform;

/// <summary>Validates a detached folder selection on bounded filesystem workers.</summary>
internal sealed class FolderDialogAcceptanceProbe : IDisposable
{
    /// <summary>Unix error code for an operation denied by policy.</summary>
    private const int OperationNotPermitted = 1;

    /// <summary>Unix error code for a missing path component.</summary>
    private const int NoSuchFileOrDirectory = 2;

    /// <summary>Unix error code for denied access.</summary>
    private const int PermissionDenied = 13;

    /// <summary>Unix error code for a non-directory path component.</summary>
    private const int NotADirectory = 20;

    /// <summary>Linux error code for a path or component that is too long.</summary>
    private const int LinuxNameTooLong = 36;

    /// <summary>Linux error code for a symbolic-link cycle.</summary>
    private const int LinuxLinkLoop = 40;

    /// <summary>The macOS error code for a symbolic-link cycle.</summary>
    private const int MacLinkLoop = 62;

    /// <summary>The macOS error code for a path or component that is too long.</summary>
    private const int MacNameTooLong = 63;

    /// <summary>Protects result delivery and closure.</summary>
    private readonly Lock _gate = new();

    /// <summary>The removable queued operation.</summary>
    private readonly GtkFolderAcceptanceExecutor.Ticket _ticket;

    /// <summary>The completed paths.</summary>
    private string[]? _names;

    /// <summary>The worker's original failure.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether the selection was valid.</summary>
    private bool _valid;

    /// <summary>Whether a result is ready.</summary>
    private bool _ready;

    /// <summary>Whether delivery was abandoned.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogAcceptanceProbe"/> class.</summary>
    /// <param name="resolve">The detached state resolver.</param>
    /// <param name="dereferenceLinks">Whether selected directory links are resolved.</param>
    /// <param name="resolveLinks">An optional link resolver for testing.</param>
    internal FolderDialogAcceptanceProbe(
        Func<Func<bool>, (bool Valid, string[] Names)> resolve,
        bool dereferenceLinks,
        Action<string[], bool, Func<bool>>? resolveLinks = null)
    {
        ArgumentNullException.ThrowIfNull(resolve);
        _ticket = GtkFolderAcceptanceExecutor.Enqueue(() => Run(resolve, dereferenceLinks, resolveLinks ?? FolderDialogSelection.ResolveLinksCancellable));
    }

    /// <summary>Cancels queued work and discards a running result without waiting for I/O.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _closed = true;
            _names = null;
            _error = null;
            _ready = false;
            _ = _ticket.Cancel();
        }
    }

    /// <summary>Checks for filesystem changes that make a selected link unavailable.</summary>
    /// <param name="errorCode">The native Unix error.</param>
    /// <param name="macOS">Whether to use the macOS symbolic-link loop code.</param>
    /// <returns>Whether the selection should be rejected.</returns>
    internal static bool IsUnavailableLinkError(int errorCode, bool macOS) =>
        errorCode is OperationNotPermitted or NoSuchFileOrDirectory or PermissionDenied or NotADirectory ||
        errorCode == (macOS ? MacLinkLoop : LinuxLinkLoop) ||
        errorCode == (macOS ? MacNameTooLong : LinuxNameTooLong);

    /// <summary>Consumes a completed result and rethrows worker errors on the owner thread.</summary>
    /// <param name="valid">Whether the selection was valid.</param>
    /// <param name="names">The resolved paths.</param>
    /// <returns>Whether a result was available.</returns>
    internal bool TryTake(out bool valid, out string[] names)
    {
        lock (_gate)
        {
            valid = false;
            names = [];
            if (_closed || !_ready)
            {
                return false;
            }

            _ready = false;
            valid = _valid;
            names = _names ?? [];
            _names = null;
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Resolves links while treating expected filesystem races as rejected selections.</summary>
    /// <param name="resolveLinks">The link resolver.</param>
    /// <param name="names">The tentative selection.</param>
    /// <param name="dereferenceLinks">Whether links are dereferenced.</param>
    /// <param name="isClosed">Whether the operation was abandoned.</param>
    /// <returns>Whether link resolution succeeded.</returns>
    private static bool TryResolveLinks(Action<string[], bool, Func<bool>> resolveLinks, string[] names, bool dereferenceLinks, Func<bool> isClosed)
    {
        try
        {
            resolveLinks(names, dereferenceLinks, isClosed);
            return true;
        }
        catch (IOException exception) when (dereferenceLinks && exception.InnerException is Win32Exception native &&
            IsUnavailableLinkError(native.NativeErrorCode, OperatingSystem.IsMacOS()))
        {
            return false;
        }
        catch (UnauthorizedAccessException) when (dereferenceLinks)
        {
            return false;
        }
        catch (PathTooLongException) when (dereferenceLinks)
        {
            return false;
        }
    }

    /// <summary>Checks whether the owner abandoned this operation.</summary>
    /// <returns>Whether further work must stop.</returns>
    private bool IsClosed()
    {
        lock (_gate)
        {
            return _closed;
        }
    }

    /// <summary>Resolves detached state and publishes only while still observed.</summary>
    /// <param name="resolve">The detached resolver.</param>
    /// <param name="dereferenceLinks">Whether links are dereferenced.</param>
    /// <param name="resolveLinks">The link resolver.</param>
    private void Run(Func<Func<bool>, (bool Valid, string[] Names)> resolve, bool dereferenceLinks, Action<string[], bool, Func<bool>> resolveLinks)
    {
        if (IsClosed())
        {
            return;
        }

        var valid = false;
        string[] names = [];
        ExceptionDispatchInfo? error = null;
        try
        {
            (valid, names) = resolve(IsClosed);
            if (valid && !IsClosed())
            {
                if (!TryResolveLinks(resolveLinks, names, dereferenceLinks, IsClosed))
                {
                    valid = false;
                    names = [];
                }

                if (dereferenceLinks && !ValidateResolvedSelection(names))
                {
                    valid = false;
                    names = [];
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
                _valid = valid;
                _names = names;
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Rechecks resolved targets before publishing a complete selection.</summary>
    /// <param name="names">The resolved paths.</param>
    /// <returns>Whether every target still exists and validation remains observed.</returns>
    private bool ValidateResolvedSelection(string[] names)
    {
        foreach (var name in names)
        {
            if (!UnixFileSystemPath.CanOpenDirectory(name, IsClosed))
            {
                return false;
            }
        }

        return true;
    }
}
