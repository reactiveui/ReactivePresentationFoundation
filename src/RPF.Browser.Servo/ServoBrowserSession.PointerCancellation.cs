// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Hosts one native Servo browsing session.</summary>
public sealed partial class ServoBrowserSession
{
    /// <summary>The native action for canceling the current pointer gesture.</summary>
    private const uint PointerCancelAction = 4;

    /// <summary>Cancels the held mouse gesture without dispatching a release or click.</summary>
    public void PointerCancel() => SendPointer(PointerCancelAction, 0, 0, 0);
}
