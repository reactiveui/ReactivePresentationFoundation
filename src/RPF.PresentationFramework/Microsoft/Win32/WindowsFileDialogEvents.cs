// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

/// <summary>Handles Shell file-dialog events using the managed selection transaction.</summary>
/// <param name="model">The open or save dialog.</param>
/// <param name="callbacks">The failure state shared with the modal dispatcher pump.</param>
/// <param name="confirm">The confirmation presenter, receiving the Shell window.</param>
/// <param name="message">The validation-error presenter, receiving the Shell window.</param>
[GeneratedComClass]
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsFileDialogEvents(
    FileDialog model,
    WindowsFolderDialogCallbackState callbacks,
    Func<nint, string, bool> confirm,
    Action<nint, string> message) : IWindowsFolderDialogEvents
{
    /// <summary>The HRESULT WPF returns for an unimplemented folder-changing callback.</summary>
    private const int NotImplemented = unchecked((int)0x80004001);

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnFileOk(nint dialog)
    {
        if (callbacks.Error is not null)
        {
            return 1;
        }

        try
        {
            var window = WindowsFolderDialog.ObserveDialogWindow(dialog);
            return model.TryAcceptFromWindows(
                () => WindowsFolderDialog.ReadResults(dialog),
                () => WindowsFolderDialog.ReadFileTypeIndex(dialog),
                text => confirm(window, text),
                text => message(window, text)) ? 0 : 1;
        }
        catch (Exception)
        {
            // Mirrors the existing folder sink's observed Shell completion behavior.
            return 0;
        }
    }

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnFolderChanging(nint dialog, nint folder) => NotImplemented;

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnFolderChange(nint dialog) => 0;

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnSelectionChange(nint dialog) => 0;

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnShareViolation(nint dialog, nint item, out uint response)
    {
        response = 0;
        return 0;
    }

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnTypeChange(nint dialog) => 0;

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnOverwrite(nint dialog, nint item, out uint response)
        => ((IWindowsFolderDialogEvents)this).OnShareViolation(dialog, item, out response);
}
