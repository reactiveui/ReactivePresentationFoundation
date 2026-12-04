// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace MS.Internal.Printing;

/// <summary>Shows the print dialog of RPF, built from its own controls, which is the same on every platform.</summary>
internal sealed class WindowPrintDialogBackend : IPrintDialogBackend
{
    /// <inheritdoc/>
    public PrintDialogResult? Show(PrintDialogSettings settings) => new PrintDialogWindow(settings).Show();
}
