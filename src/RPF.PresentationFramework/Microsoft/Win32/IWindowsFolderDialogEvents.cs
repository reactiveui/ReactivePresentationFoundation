// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Microsoft.Win32;

/// <summary>The IFileDialogEvents ABI, generated at compile time for Native AOT.</summary>
[GeneratedComInterface]
[Guid("973510db-7d7f-452b-8975-74a85828d354")]
internal partial interface IWindowsFolderDialogEvents
{
    /// <summary>Validates a tentative result.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnFileOk(nint dialog);

    /// <summary>Allows navigation to a new folder.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="folder">The folder argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnFolderChanging(nint dialog, nint folder);

    /// <summary>Receives the current folder notification.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnFolderChange(nint dialog);

    /// <summary>Receives a selection change notification.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnSelectionChange(nint dialog);

    /// <summary>Chooses the default sharing violation response.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="item">The item argument.</param>
    /// <param name="response">The response argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnShareViolation(nint dialog, nint item, out uint response);

    /// <summary>Receives a file type notification.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnTypeChange(nint dialog);

    /// <summary>Chooses the default overwrite response.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="item">The item argument.</param>
    /// <param name="response">The response argument.</param>
    /// <returns>The native result.</returns>
    [PreserveSig]
    int OnOverwrite(nint dialog, nint item, out uint response);
}
