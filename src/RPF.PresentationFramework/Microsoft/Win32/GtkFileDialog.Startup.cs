// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Shows a cancellable folder chooser while its initial locations are prepared.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>The GTK delete-event response.</summary>
    private const int DeleteEvent = -4;

    /// <summary>The GTK dialog response signal name.</summary>
    private const string ResponseSignal = "response";

    /// <summary>The rooted startup response callback.</summary>
    private StartupResponseHandler? _startupResponseHandler;

    /// <summary>The active startup response signal.</summary>
    private nuint _startupResponseSignal;

    /// <summary>The borrowed content widget whose sensitivity was changed.</summary>
    private nint _startupContent;

    /// <summary>The original content sensitivity.</summary>
    private int _startupContentSensitive;

    /// <summary>The original folder acceptance sensitivity.</summary>
    private int _startupAcceptSensitive;

    /// <summary>The response disabled during startup.</summary>
    private int _startupAcceptResponse;

    /// <summary>The file response widget hidden during startup.</summary>
    private nint _startupHiddenAccept;

    /// <summary>The original show-all exclusion on the hidden response widget.</summary>
    private int _startupAcceptNoShowAll;

    /// <summary>Whether the shared startup presentation is active.</summary>
    private bool _startupPresentationActive;

    /// <summary>Distinguishes reentrant startup presentations.</summary>
    private long _startupPresentationVersion;

    /// <summary>Whether the owner was applied before the startup presentation.</summary>
    private bool _preparationParentApplied;

    /// <summary>The GTK dialog response callback signature.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="response">The response identifier.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void StartupResponseHandler(nint dialog, int response, nint data);

    /// <summary>Finds the borrowed chooser widget inside a GTK dialog.</summary>
    /// <param name="widget">The widget to inspect.</param>
    /// <returns>The chooser widget, or zero.</returns>
    private static nint FindStartupChooser(nint widget)
    {
        if (NativeMethods.IsInstanceOf(widget, NativeMethods.GetFileChooserWidgetType()) != 0)
        {
            return widget;
        }

        if (NativeMethods.IsInstanceOf(widget, NativeMethods.GetStartupContainerType()) == 0)
        {
            return 0;
        }

        var children = NativeMethods.GetStartupChildren(widget);
        try
        {
            for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var found = FindStartupChooser(Marshal.ReadIntPtr(node));
                if (found != 0)
                {
                    return found;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeStartupChildren(children);
        }
    }

    /// <summary>Completes startup and transitions the shared chooser to interactive mode.</summary>
    /// <returns>Whether the chooser is ready to run.</returns>
    private bool PrepareFolderChooserForShow()
    {
        try
        {
            if (!PrepareFolderChooser())
            {
                if (FolderPlacesClosed())
                {
                    FinishFolderPreparation(ready: false);
                }

                return false;
            }

            FinishFolderPreparation(ready: true);
            return !IsCancelled && _dialog != 0;
        }
        catch
        {
            FinishFolderPreparation(ready: false);
            throw;
        }
    }

    /// <summary>Presents the chooser with only cancellation available during a pending startup operation.</summary>
    private void EnsureFolderPreparationVisible()
    {
        if (_startupPresentationActive || FolderPlacesClosed())
        {
            return;
        }

        var dialog = _dialog;
        var version = ++_startupPresentationVersion;
        _startupPresentationActive = true;
        if (!ConnectPreparationSignal(dialog, version) || !DisablePreparationControls(dialog, version))
        {
            return;
        }

        ApplyDialogParent();
        if (!IsCurrentPreparation(dialog, version))
        {
            return;
        }

        _preparationParentApplied = _parent is not null || _x11Parent is not null;
        NativeMethods.ShowAll(dialog);
        if (!IsCurrentPreparation(dialog, version))
        {
            return;
        }

        NativeMethods.Present(dialog);
    }

    /// <summary>Connects the temporary response callback before any native presentation.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="version">The startup generation.</param>
    /// <returns>Whether initialization remains current.</returns>
    private bool ConnectPreparationSignal(nint dialog, long version)
    {
        _startupResponseHandler ??= OnStartupResponse;
        var signal = NativeMethods.Connect(dialog, ResponseSignal, Marshal.GetFunctionPointerForDelegate(_startupResponseHandler), 0, 0, 0);
        if (!IsCurrentPreparation(dialog, version))
        {
            if (_dialog == dialog && signal != 0)
            {
                NativeMethods.Disconnect(dialog, signal);
            }

            return false;
        }

        _startupResponseSignal = signal;
        if (signal != 0)
        {
            return true;
        }

        throw new InvalidOperationException("GTK could not monitor folder chooser cancellation during startup.");
    }

    /// <summary>Disables chooser interaction while retaining its previous sensitivity settings.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="version">The startup generation.</param>
    /// <returns>Whether initialization remains current.</returns>
    private bool DisablePreparationControls(nint dialog, long version)
    {
        var content = _folderNameEntry?.FindChooserWidget() ?? FindStartupChooser(dialog);
        var response = _model is OpenFolderDialog ? FolderAccept : Accept;
        var accept = NativeMethods.GetResponseWidget(dialog, response);
        if (!IsCurrentPreparation(dialog, version))
        {
            return false;
        }

        if (content == 0 || accept == 0)
        {
            throw new InvalidOperationException("GTK folder chooser startup controls are unavailable.");
        }

        _startupContent = content;
        _startupAcceptResponse = response;
        _startupContentSensitive = NativeMethods.GetWidgetSensitive(content);
        _startupAcceptSensitive = NativeMethods.GetWidgetSensitive(accept);
        if (!HideFileAcceptDuringPreparation(dialog, version, accept))
        {
            return false;
        }

        NativeMethods.SetWidgetSensitive(content, 0);
        if (!IsCurrentPreparation(dialog, version))
        {
            return false;
        }

        if (_startupHiddenAccept == 0)
        {
            NativeMethods.SetResponseSensitive(dialog, response, 0);
        }

        return IsCurrentPreparation(dialog, version);
    }

    /// <summary>Hides file acceptance without changing GTK's dynamic sensitivity.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="version">The startup generation.</param>
    /// <param name="accept">The response widget.</param>
    /// <returns>Whether initialization remains current.</returns>
    private bool HideFileAcceptDuringPreparation(nint dialog, long version, nint accept)
    {
        if (_model is not FileDialog)
        {
            return true;
        }

        _startupHiddenAccept = accept;
        _startupAcceptNoShowAll = NativeMethods.GetStartupNoShowAll(accept);
        NativeMethods.SetStartupNoShowAll(accept, 1);
        if (!IsCurrentPreparation(dialog, version))
        {
            return false;
        }

        NativeMethods.Hide(accept);
        return IsCurrentPreparation(dialog, version);
    }

    /// <summary>Restores the chooser after startup or releases its temporary signal on cancellation.</summary>
    /// <param name="ready">Whether startup completed and the chooser can accept input.</param>
    private void FinishFolderPreparation(bool ready)
    {
        if (!_startupPresentationActive)
        {
            return;
        }

        var dialog = _dialog;
        var signal = _startupResponseSignal;
        var content = _startupContent;
        var contentSensitive = _startupContentSensitive;
        var acceptSensitive = _startupAcceptSensitive;
        var acceptResponse = _startupAcceptResponse;
        var hiddenAccept = _startupHiddenAccept;
        var acceptNoShowAll = _startupAcceptNoShowAll;
        var version = ++_startupPresentationVersion;
        _startupPresentationActive = false;
        _startupResponseSignal = 0;
        _startupContent = 0;
        _startupHiddenAccept = 0;
        if (!ready)
        {
            _preparationParentApplied = false;
        }

        if (dialog == 0)
        {
            return;
        }

        if (signal != 0)
        {
            NativeMethods.Disconnect(dialog, signal);
            GC.KeepAlive(_startupResponseHandler);
        }

        if (!CanFinishPreparation(dialog, version) || content == 0)
        {
            return;
        }

        NativeMethods.SetWidgetSensitive(content, contentSensitive);
        if (!CanFinishPreparation(dialog, version))
        {
            return;
        }

        RestorePreparationAccept(dialog, version, hiddenAccept, acceptNoShowAll, acceptResponse, acceptSensitive);

        if (ready || !CanFinishPreparation(dialog, version))
        {
            return;
        }

        NativeMethods.Hide(dialog);
    }

    /// <summary>Restores acceptance without overriding GTK's file-selection state.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="version">The cleanup generation.</param>
    /// <param name="hiddenAccept">The hidden file response widget, if any.</param>
    /// <param name="acceptNoShowAll">Its original show-all exclusion.</param>
    /// <param name="acceptResponse">The response identifier.</param>
    /// <param name="acceptSensitive">The original folder response sensitivity.</param>
    private void RestorePreparationAccept(nint dialog, long version, nint hiddenAccept, int acceptNoShowAll, int acceptResponse, int acceptSensitive)
    {
        if (hiddenAccept == 0)
        {
            NativeMethods.SetResponseSensitive(dialog, acceptResponse, acceptSensitive);
            return;
        }

        NativeMethods.SetStartupNoShowAll(hiddenAccept, acceptNoShowAll);
        if (!CanFinishPreparation(dialog, version) || acceptNoShowAll != 0)
        {
            return;
        }

        NativeMethods.ShowStartupWidget(hiddenAccept);
    }

    /// <summary>Applies the retained native owner before presentation.</summary>
    private void ApplyDialogParent()
    {
        var dialog = _dialog;
        _parent?.Apply(dialog);
        if (_dialog != dialog || IsCancelled || _x11Parent is null)
        {
            return;
        }

        GtkX11Parent.Apply(dialog, _x11Parent);
    }

    /// <summary>Applies an owner unless startup already presented the parented chooser.</summary>
    /// <returns>Whether the chooser remains available.</returns>
    private bool PrepareDialogParentForRun()
    {
        if (!ConsumePreparationParent())
        {
            ApplyDialogParent();
        }

        return !IsCancelled && _dialog != 0;
    }

    /// <summary>Avoids reimporting a parent already applied to the mapped startup chooser.</summary>
    /// <returns>Whether the retained owner is already applied to the mapped chooser.</returns>
    private bool ConsumePreparationParent()
    {
        if (!_preparationParentApplied)
        {
            return false;
        }

        _preparationParentApplied = false;
        return _dialog != 0 && NativeMethods.IsMapped(_dialog) != 0;
    }

    /// <summary>Checks that a startup presentation still owns the same live chooser.</summary>
    /// <param name="dialog">The chooser captured before a GTK call.</param>
    /// <param name="version">The startup generation.</param>
    /// <returns>Whether initialization may continue.</returns>
    private bool IsCurrentPreparation(nint dialog, long version) =>
        _startupPresentationActive && _startupPresentationVersion == version && _dialog == dialog && !FolderPlacesClosed();

    /// <summary>Checks that cleanup still owns the live chooser.</summary>
    /// <param name="dialog">The chooser captured before a GTK call.</param>
    /// <param name="version">The cleanup generation.</param>
    /// <returns>Whether the cleanup may touch native widgets.</returns>
    private bool CanFinishPreparation(nint dialog, long version) =>
        !_startupPresentationActive && _startupPresentationVersion == version && _dialog == dialog && !IsCancelled;

    /// <summary>Cancels all active waits after a startup Cancel or delete response.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="response">The response identifier.</param>
    /// <param name="data">The callback data.</param>
    private void OnStartupResponse(nint dialog, int response, nint data)
    {
        if (response == Accept && _model is FileDialog)
        {
            NativeMethods.StopStartupEmission(dialog, ResponseSignal);
            return;
        }

        if (response is not (Cancel or DeleteEvent))
        {
            return;
        }

        _ownerLifetime.Cancel();
    }
}
