// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Exposes the view that carries the child views an HwndHost hosts.</summary>
internal sealed partial class MacWindow
{
    /// <summary>Gets the content view of the window, which is the parent of hosted child views.</summary>
    internal NSView? ChildParentView => _window.ContentView;
}
