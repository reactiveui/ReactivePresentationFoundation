// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace MS.Internal.Printing;

/// <summary>Shows a print dialog: the one of the operating system, one a platform host supplies, or the dialog of RPF.</summary>
internal interface IPrintDialogBackend
{
    /// <summary>Shows the dialog and waits until the user ends it.</summary>
    /// <param name="settings">The values the dialog starts with, which receive the choices of the user when the dialog ends with print or apply.</param>
    /// <returns>How the dialog ended; null when this backend cannot show a dialog, so that the next one is tried.</returns>
    PrintDialogResult? Show(PrintDialogSettings settings);
}
