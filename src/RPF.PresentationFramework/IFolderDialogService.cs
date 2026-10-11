// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides native presentation for an RPF folder dialog.</summary>
public interface IFolderDialogService
{
    /// <summary>Shows the dialog and submits complete tentative selections to the acceptance callback.</summary>
    /// <param name="dialog">The options and current selection.</param>
    /// <param name="owner">The managed owner, if one is available.</param>
    /// <param name="acceptSelection">Publishes a complete selection and returns whether it is accepted.</param>
    /// <returns>True if a selection was accepted; false if the dialog was cancelled.</returns>
    bool Show(Microsoft.Win32.OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection);
}
