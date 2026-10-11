// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Printing;

/// <summary>Shows the print dialog of the operating system.</summary>
internal interface IPrintDlgEx
{
    /// <summary>Shows the dialog and waits until the user ends it.</summary>
    /// <param name="request">What the dialog starts with.</param>
    /// <returns>What the dialog returned; null when the call failed.</returns>
    /// <exception cref="System.Printing.PrintingNotSupportedException">The printing components of the system are not installed.</exception>
    PrintDlgExResponse? Show(PrintDlgExRequest request);
}
