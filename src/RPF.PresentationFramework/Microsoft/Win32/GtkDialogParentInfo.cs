// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>An immutable parent identity transferred from the caller to GTK.</summary>
/// <param name="HasX11">Whether the identity contains an X11 window.</param>
/// <param name="X11WindowId">The X11 window ID.</param>
/// <param name="X11DisplayName">The X11 display name.</param>
/// <param name="Wayland">The retained Wayland export.</param>
internal readonly record struct GtkDialogParentInfo(bool HasX11, ulong X11WindowId, string? X11DisplayName, GtkDialogParent? Wayland);
