// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Marshals managed dialog state and caller-owned enumeration.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>Releases the worker presentation hook before native teardown starts.</summary>
    private void ReleasePresentationClose() => _session?.SetPresentationClose(null);

    /// <summary>Closes native presentation while a reentrant caller callback still owns dialog state.</summary>
    private void ClosePresentation()
    {
        _ownerLifetime.Cancel();
        if (_dialog == 0)
        {
            return;
        }

        NativeMethods.Hide(_dialog);
    }

    /// <summary>Resolves the native parent while retaining caller-owned exports in the session.</summary>
    /// <param name="session">The shared-worker session, if any.</param>
    /// <param name="model">The managed dialog.</param>
    /// <returns>The direct host, Wayland export and captured identity.</returns>
    private (RPF.Presentation.IX11DialogParentHost? X11, GtkDialogParent? Parent, GtkDialogParentInfo Info) ResolveParent(
        GtkDialogSession? session,
        CommonItemDialog model)
    {
        if (session is null)
        {
            var (x11, parent) = CreateParent(model.DialogOwner, _dialog, _ownerLifetime);
            return (x11, parent, default);
        }

        var useX11 = session.HasX11Parent && (!session.HasWaylandParent || GtkX11Parent.IsX11Display(_dialog));
        var info = ReadOnCaller(() => session.CaptureParent(useX11, _ownerLifetime));
        return (null, info.Wayland, info);
    }

    /// <summary>Reads application-owned dialog state on the caller dispatcher.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The caller-owned operation.</param>
    /// <returns>The result.</returns>
    private T ReadOnCaller<T>(Func<T> callback)
    {
        if (_callerBridge is null)
        {
            return callback();
        }

        if (_callerBridge.TryInvoke(callback, out var result))
        {
            return result!;
        }

        _callerCancellation.ThrowIfCancellationRequested();

        if (_ownerLifetime.IsCancelled)
        {
            throw _session!.CreateNativeCancellation();
        }

        throw new InvalidOperationException("The caller dispatcher could not complete GTK dialog work.");
    }

    /// <summary>Disposes caller-owned resources even after dialog cancellation.</summary>
    /// <param name="callback">The cleanup to run on the caller.</param>
    private void CleanupOnCaller(Action callback)
    {
        if (_session is null)
        {
            callback();
            return;
        }

        var bridge = GtkDialogLoop.CreateCleanupCallerBridge(_session.Caller, _session.CallerMailbox);
        if (bridge.TryInvoke(
            () =>
            {
                callback();
                return true;
            },
            out _))
        {
            return;
        }

        throw new InvalidOperationException("The caller dispatcher could not complete GTK dialog cleanup.");
    }

    /// <summary>Enumerates places on the caller and resolves each before advancing.</summary>
    /// <returns>Whether all places were prepared before closure.</returns>
    private bool PrepareFolderPlaces()
    {
        var places = ReadOnCaller(() => GtkFolderCustomPlacesProbe.CaptureForDialog(_model.CustomPlaces));
        if (ReadOnCaller(() => places is null || places.Count == 0))
        {
            _folderCustomPlacesApplied = true;
            return !FolderPlacesClosed();
        }

        if (FolderPlacesClosed())
        {
            return false;
        }

        IEnumerator<FileDialogCustomPlace>? enumerator = null;
        try
        {
            _ = ReadOnCaller(() => enumerator = places!.GetEnumerator());
            while (!FolderPlacesClosed())
            {
                var (hasNext, place) = ReadOnCaller(() =>
                    enumerator!.MoveNext() ? (true, enumerator.Current) : (false, null));
                if (!hasNext)
                {
                    break;
                }

                if (FolderPlacesClosed() || !PrepareFolderPlace(place!))
                {
                    return false;
                }
            }

            _folderCustomPlacesApplied = true;
            return !FolderPlacesClosed();
        }
        finally
        {
            if (enumerator is not null)
            {
                CleanupOnCaller(enumerator.Dispose);
            }
        }
    }

    /// <summary>Groups optional filesystem services used by focused tests.</summary>
    /// <param name="RootExists">The root existence probe.</param>
    /// <param name="InitialDirectoryResolver">The initial directory resolver.</param>
    /// <param name="ReadRememberedDirectory">The remembered directory reader.</param>
    /// <param name="ResolveCustomPlace">The custom-place resolver.</param>
    /// <param name="CustomPlaceExists">The custom-place existence probe.</param>
    /// <param name="WriteRememberedDirectory">The remembered directory writer.</param>
    private sealed record GtkFileDialogServices(
        Func<string, bool>? RootExists,
        Func<string, string?>? InitialDirectoryResolver,
        Func<Guid, string?>? ReadRememberedDirectory,
        Func<Guid, string?, string?>? ResolveCustomPlace,
        Func<string, bool>? CustomPlaceExists,
        Action<Guid, string>? WriteRememberedDirectory);
}
