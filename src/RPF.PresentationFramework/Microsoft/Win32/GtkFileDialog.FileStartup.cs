// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Prepares open and save hints without blocking the GTK owner thread.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>The pending file startup operation.</summary>
    private GtkFileInitialSelectionProbe? _fileInitialSelectionProbe;

    /// <summary>The captured process-directory failure for relative file shortcuts.</summary>
    private ExceptionDispatchInfo? _fileCustomPlaceDirectoryError;

    /// <summary>The resolved initial directory.</summary>
    private string _fileInitialDirectory = string.Empty;

    /// <summary>The resolved initial file path, if usable.</summary>
    private string? _fileInitialPath;

    /// <summary>A captured startup error to rethrow on the owner thread.</summary>
    private ExceptionDispatchInfo? _fileInitialError;

    /// <summary>Whether the worker result was consumed.</summary>
    private bool _fileInitialReady;

    /// <summary>Whether file startup has been applied.</summary>
    private bool _fileInitialApplied;

    /// <summary>Whether GTK startup setters are active during reentry.</summary>
    private bool _fileInitialApplying;

    /// <summary>Whether the chooser accepts a new file name.</summary>
    private bool _fileInitialSaving;

    /// <summary>Whether a file shortcut lookup presented the chooser before preparation completed.</summary>
    private bool _fileCustomPlacesWaited;

    /// <summary>Captures startup hints before a dispatcher frame can reenter application code.</summary>
    /// <param name="dialog">The managed file dialog.</param>
    /// <param name="saving">Whether the chooser accepts a new file name.</param>
    /// <param name="resolveDirectory">An optional test resolver.</param>
    /// <param name="readRemembered">An optional test history reader.</param>
    private void BeginFileSelection(FileDialog dialog, bool saving, Func<string, string?>? resolveDirectory, Func<Guid, string?>? readRemembered)
    {
        var (currentDirectory, currentDirectoryError) = CaptureCurrentDirectory();
        _folderCustomPlaceDirectory = currentDirectoryError is null ? currentDirectory : null;
        _fileCustomPlaceDirectoryError = currentDirectoryError;
        Func<Guid, Func<bool>, string?> history = readRemembered is null
            ? static (client, cancelled) => ClientDirectories.Read(client, cancelled)
            : (client, _) => readRemembered(client);
        var (initialDirectory, defaultDirectory, fileName) = ReadOnCaller(() => (dialog.InitialDirectory, dialog.DefaultDirectory, dialog.FileName));
        _fileInitialSaving = saving;
        _fileInitialSelectionProbe = GtkFileInitialSelectionProbe.CreateWithCancellation(
            initialDirectory,
            defaultDirectory,
            _clientGuid,
            currentDirectory,
            fileName,
            new GtkFileInitialSelectionOperations { ResolveDirectory = resolveDirectory, ReadRemembered = history },
            currentDirectoryError);
    }

    /// <summary>Waits for file hints and applies them only once on the GTK thread.</summary>
    /// <returns>Whether the chooser remains usable.</returns>
    private bool ApplyInitialFileSelection()
    {
        if (_model is not FileDialog || _fileInitialApplied)
        {
            return !FileStartupClosed() && !_fileInitialApplying;
        }

        if (!WaitForFileInitialSelection() || FileStartupClosed())
        {
            return false;
        }

        if (_fileInitialApplied)
        {
            return !_fileInitialApplying;
        }

        _fileInitialApplied = true;
        _fileInitialApplying = true;
        try
        {
            if (_fileInitialDirectory.Length != 0)
            {
                _ = NativeMethods.CurrentFolder(_chooser, _fileInitialDirectory);
                if (FileStartupClosed())
                {
                    return false;
                }
            }

            return ApplyInitialFileName();
        }
        finally
        {
            _fileInitialApplying = false;
        }
    }

    /// <summary>Installs the resolved file hint after checking the live chooser between native calls.</summary>
    /// <returns>Whether the chooser remains usable.</returns>
    private bool ApplyInitialFileName()
    {
        if (_fileInitialPath is not { } path)
        {
            return !FileStartupClosed();
        }

        if (_fileInitialSaving)
        {
            _ = NativeMethods.CurrentFolder(_chooser, Path.GetDirectoryName(path)!);
            if (FileStartupClosed())
            {
                return false;
            }

            NativeMethods.CurrentName(_chooser, Path.GetFileName(path));
        }
        else
        {
            _ = NativeMethods.SetFileName(_chooser, path);
        }

        return !FileStartupClosed();
    }

    /// <summary>Restores configured file hints after a visible shortcut wait.</summary>
    /// <returns>Whether the chooser remains usable.</returns>
    private bool RestoreFileHintsAfterPlaces()
    {
        if (_model is not FileDialog || !_fileCustomPlacesWaited)
        {
            return !FileStartupClosed();
        }

        _fileCustomPlacesWaited = false;
        if (_fileInitialDirectory.Length != 0)
        {
            _ = NativeMethods.CurrentFolder(_chooser, _fileInitialDirectory);
            if (FileStartupClosed())
            {
                return false;
            }
        }

        return ApplyInitialFileName();
    }

    /// <summary>Waits for the shared probe while keeping the visible chooser cancellable.</summary>
    /// <returns>Whether the startup result is available.</returns>
    private bool WaitForFileInitialSelection()
    {
        if (FileStartupClosed())
        {
            return false;
        }

        if (_fileInitialReady)
        {
            _fileInitialError?.Throw();
            return true;
        }

        var probe = _fileInitialSelectionProbe;
        if (probe is null)
        {
            return false;
        }

        try
        {
            if (!TryCompleteFileInitialSelection(probe))
            {
                EnsureFolderPreparationVisible();
                if (!GtkDialogLoop.WaitUntil(() => TryCompleteFileInitialSelection(probe), _ownerLifetime))
                {
                    _ownerLifetime.Cancel();
                    return false;
                }
            }

            _fileInitialError?.Throw();
            return true;
        }
        finally
        {
            probe.Dispose();
            _fileInitialSelectionProbe = null;
        }
    }

    /// <summary>Publishes one worker result for all nested startup waits.</summary>
    /// <param name="probe">The shared startup operation.</param>
    /// <returns>Whether the result or error is ready.</returns>
    private bool TryCompleteFileInitialSelection(GtkFileInitialSelectionProbe probe)
    {
        if (_fileInitialReady)
        {
            return true;
        }

        try
        {
            if (!probe.TryTake(out var directory, out var path))
            {
                return false;
            }

            _fileInitialDirectory = directory;
            _fileInitialPath = path;
        }
        catch (Exception exception)
        {
            _fileInitialError = ExceptionDispatchInfo.Capture(exception);
        }

        _fileInitialReady = true;
        return true;
    }

    /// <summary>Checks whether file startup must stop.</summary>
    /// <returns>Whether the chooser, owner or dispatcher has stopped.</returns>
    private bool FileStartupClosed() => IsCancelled || _dialog == 0 || PresentationRuntime.IsDispatcherStopping;
}
