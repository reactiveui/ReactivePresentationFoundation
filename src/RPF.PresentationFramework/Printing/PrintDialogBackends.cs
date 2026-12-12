// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using RPF.Presentation;

namespace MS.Internal.Printing;

/// <summary>Chooses the print dialog to show: that of a platform host, that of Windows, else that of RPF.</summary>
internal static class PrintDialogBackends
{
    /// <summary>Gets or sets a value that indicates whether Windows shows its native dialog; tests clear it to drive the managed dialog window.</summary>
    internal static bool NativeDialogEnabled { get; set; } = true;

    /// <summary>Shows a print dialog with the first backend that can.</summary>
    /// <param name="settings">The values the dialog starts with, which receive the choices of the user when the dialog ends with print or apply.</param>
    /// <param name="preferred">The backend to try first; null for the ones of this platform.</param>
    /// <returns>How the dialog ended.</returns>
    internal static PrintDialogResult Show(PrintDialogSettings settings, IPrintDialogBackend? preferred)
    {
        if (preferred is not null)
        {
            return preferred.Show(settings) ?? new WindowPrintDialogBackend().Show(settings) ?? PrintDialogResult.Cancel;
        }

        if (PresentationRuntime.PrintDialogService is { } service && new ServicePrintDialogBackend(service).Show(settings) is { } hosted)
        {
            return hosted;
        }

        var native = NativeDialogEnabled && OperatingSystem.IsWindows() ? new Win32PrintDialog(new WindowsPrintDlgEx(), GetOwner).Show(settings) : null;
        return native ?? new WindowPrintDialogBackend().Show(settings) ?? PrintDialogResult.Cancel;
    }

    /// <summary>Gets the handle of the main window of the application, which owns the dialog of Windows.</summary>
    /// <returns>The handle; zero when the application has no main window.</returns>
    private static nint GetOwner() =>
        Application.CurrentOrNull?.MainWindow is { } main ? new WindowInteropHelper(main).Handle : 0;
}
