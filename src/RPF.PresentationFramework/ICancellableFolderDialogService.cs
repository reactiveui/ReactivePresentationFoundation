// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally observes committed owner closure while presenting a folder dialog.</summary>
/// <remarks>
/// The token is scoped to the <c>Show</c> call and may be signalled during the acceptance callback.
/// A rejected callback restores the prior selection;
/// an accepted callback retains it even if owner closure makes the final dialog result false.
/// </remarks>
public interface ICancellableFolderDialogService : IFolderDialogService
{
    /// <summary>Shows a dialog whose owner can close during native presentation or an acceptance callback.</summary>
    /// <param name="dialog">The options and current selection.</param>
    /// <param name="owner">The managed owner, if one is available.</param>
    /// <param name="acceptSelection">Publishes a complete selection and returns whether it is accepted.</param>
    /// <param name="ownerClosed">A token cancelled when the managed owner has committed to closing.</param>
    /// <returns>True if a selection was accepted before owner closure; otherwise false.</returns>
    bool Show(Microsoft.Win32.OpenFolderDialog dialog, Window? owner, Func<string[], bool> acceptSelection, CancellationToken ownerClosed);
}
