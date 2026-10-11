// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation;

/// <summary>A window host whose native window offers its messages to the hook of the presentation source of the window.</summary>
public interface IHwndMessageHookWindowHost
{
    /// <summary>Connects the hook that sees the messages of the native window before the host handles them.</summary>
    /// <param name="hook">The hook, or null to remove it.</param>
    void SetMessageHook(HwndSourceHook? hook);
}
