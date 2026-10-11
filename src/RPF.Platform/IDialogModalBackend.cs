// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Provides native close-request protection for a dialog owner.</summary>
internal interface IDialogModalBackend
{
    /// <summary>Begins an interval during which user close requests are ignored.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <returns>A lease for a live window, or null if it is unavailable.</returns>
    IDisposable? EnterDialogModal(ulong handle);
}
