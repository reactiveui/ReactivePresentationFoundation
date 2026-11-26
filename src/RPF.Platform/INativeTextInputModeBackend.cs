// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Carries the state of the input method and the content hints of the focused control to the native input method. A backend that has neither does not implement it.</summary>
internal interface INativeTextInputModeBackend
{
    /// <summary>Applies the state of the input method that the focused control asks for.</summary>
    /// <param name="handle">The window handle.</param>
    /// <param name="mode">The state, in the values of the native APIs.</param>
    /// <returns>Zero on success, or a negative status.</returns>
    int SetTextInputMode(ulong handle, NativeTextInputMode mode);
}
