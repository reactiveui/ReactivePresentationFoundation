// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Shows the print dialog of a platform whose print dialog the framework does not show itself.</summary>
/// <remarks>
/// This RPF extension lets a platform host supply the dialog of <see cref="System.Windows.Controls.PrintDialog"/>: the macOS host installs
/// one that uses NSPrintPanel. Without a service, Windows shows its own print dialog and the other platforms show the dialog of RPF.
/// </remarks>
public interface IPrintDialogService
{
    /// <summary>Shows the dialog and waits until the user has ended it.</summary>
    /// <param name="owner">The window the dialog belongs to, or null.</param>
    /// <param name="request">The values the dialog starts with, which receive the choices of the user when the dialog ends with print or apply.</param>
    /// <returns>How the dialog ended; null when the service cannot show a dialog, so that the dialog of RPF is shown instead.</returns>
    PrintDialogOutcome? Show(Window? owner, PrintDialogRequest request);
}
