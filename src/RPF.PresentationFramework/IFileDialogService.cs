// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides native presentation for open and save dialogs.</summary>
public interface IFileDialogService
{
    /// <summary>Shows a panel until acceptance, cancellation or owner closure.</summary>
    /// <param name="dialog">The file dialog being shown.</param>
    /// <param name="owner">The optional managed owner.</param>
    /// <param name="acceptSelection">Receives paths, one-based filter index, optional read-only choice, confirmation and warning callbacks. Retry when it returns false.</param>
    /// <param name="ownerClosed">Signals committed owner closure.</param>
    /// <returns>Whether the panel was accepted.</returns>
    bool Show(
        Microsoft.Win32.FileDialog dialog,
        Window? owner,
        Func<string[], int, bool?, Func<string, bool>, Action<string>, bool> acceptSelection,
        CancellationToken ownerClosed);
}
