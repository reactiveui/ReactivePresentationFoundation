// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

/// <summary>Validates selections before the native modal dialog closes.</summary>
/// <param name="model">The managed options and selection callback.</param>
/// <param name="openDialog">The borrowed IFileOpenDialog interface, retained by ShowCore throughout subscription.</param>
/// <param name="callbacks">The failure state shared with the native modal dispatcher pump.</param>
[GeneratedComClass]
[SupportedOSPlatform("windows")]
internal sealed partial class WindowsFolderDialogEvents(OpenFolderDialog model, nint openDialog, WindowsFolderDialogCallbackState callbacks) : IWindowsFolderDialogEvents
{
    /// <summary>The HRESULT WPF returns for an unimplemented folder-changing callback.</summary>
    private const int NotImplemented = unchecked((int)0x80004001);

    /// <summary>Gets an exception to rethrow after leaving native callbacks.</summary>
    internal ExceptionDispatchInfo? Error => callbacks.Error;

    /// <inheritdoc/>
    int IWindowsFolderDialogEvents.OnFileOk(nint dialog)
    {
        if (Error is not null)
        {
            return 1;
        }

        try
        {
            // The callback supplies IFileDialog, which need not share the
            // IFileOpenDialog vtable used to retrieve multiple results.
            return model.TryAccept(WindowsFolderDialog.ReadResults(openDialog)) ? 0 : 1;
        }
        catch (Exception error)
        {
            // Exceptions cannot cross the unmanaged COM callback boundary. Preserve
            // the stack and rethrow it after Show returns and native cleanup runs.
            callbacks.Record(error, dialog);
            return 1;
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
