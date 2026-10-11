// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Controls admission of native input packets for a host window.</summary>
internal interface IInputSuppressionBackend
{
    /// <summary>Discards pending and subsequent input until suppression is lifted.</summary>
    /// <param name="handle">The backend window identity.</param>
    /// <param name="suppressed">Whether input is suppressed.</param>
    void SetInputSuppressed(ulong handle, bool suppressed);
}
