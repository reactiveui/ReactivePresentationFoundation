// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Declares owned native browsing-context navigation.</content>
internal static partial class NativeMethods
{
    /// <summary>Submits a correlated request to one browsing context.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="request">The borrowed request buffers, valid during this call.</param>
    /// <returns>The bridge submission status.</returns>
    internal static int LoadTargetNavigation(ulong handle, TargetNavigationInput request) => Engine.Adapter.LoadTargetNavigation(handle, request);
}
