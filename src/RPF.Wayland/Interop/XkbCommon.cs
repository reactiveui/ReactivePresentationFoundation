// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>Declares the libxkbcommon calls used to turn keys into text, which are optional at run time.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The keymap text format (XKB_KEYMAP_FORMAT_TEXT_V1).</summary>
    internal const int FormatTextV1 = 1;

    /// <summary>Creates a context.</summary>
    /// <param name="flags">The context flags; zero for none.</param>
    /// <returns>The context, or null.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_context_new")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint ContextNew(int flags);

    /// <summary>Releases a context reference.</summary>
    /// <param name="context">The context.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_context_unref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void ContextUnref(nint context);

    /// <summary>Compiles a keymap from text.</summary>
    /// <param name="context">The context.</param>
    /// <param name="buffer">The keymap text.</param>
    /// <param name="length">The text length in bytes.</param>
    /// <param name="format">The keymap format.</param>
    /// <param name="flags">The compile flags; zero for none.</param>
    /// <returns>The keymap, or null.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_new_from_buffer")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint KeymapNewFromBuffer(XkbHandle context, byte* buffer, nuint length, int format, int flags);

    /// <summary>Gets the number of layouts of a keymap.</summary>
    /// <param name="keymap">The keymap.</param>
    /// <returns>The number of layouts, at least one.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_num_layouts")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint KeymapNumLayouts(XkbHandle keymap);

    /// <summary>Gets the name of a layout of a keymap, such as "English (US)".</summary>
    /// <param name="keymap">The keymap.</param>
    /// <param name="layout">The index of the layout.</param>
    /// <returns>The borrowed zero-terminated name, or null when the layout has none.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_layout_get_name")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint KeymapLayoutGetName(XkbHandle keymap, uint layout);

    /// <summary>Releases a keymap reference.</summary>
    /// <param name="keymap">The keymap.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keymap_unref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void KeymapUnref(nint keymap);

    /// <summary>Creates keyboard state for a keymap.</summary>
    /// <param name="keymap">The keymap.</param>
    /// <returns>The state, or null.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_new")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint StateNew(XkbHandle keymap);

    /// <summary>Releases a state reference.</summary>
    /// <param name="state">The state.</param>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_unref")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void StateUnref(nint state);

    /// <summary>Sets modifier and layout state from the compositor's values.</summary>
    /// <param name="state">The state.</param>
    /// <param name="depressedMods">The depressed modifier mask.</param>
    /// <param name="latchedMods">The latched modifier mask.</param>
    /// <param name="lockedMods">The locked modifier mask.</param>
    /// <param name="depressedLayout">The depressed layout.</param>
    /// <param name="latchedLayout">The latched layout.</param>
    /// <param name="lockedLayout">The locked layout.</param>
    /// <returns>The components that changed.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_update_mask")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int StateUpdateMask(XkbHandle state, uint depressedMods, uint latchedMods, uint lockedMods, uint depressedLayout, uint latchedLayout, uint lockedLayout);

    /// <summary>Gets the Unicode scalar a key produces in the current state.</summary>
    /// <param name="state">The state.</param>
    /// <param name="key">The XKB key code, which is the evdev code plus eight.</param>
    /// <returns>The scalar, or zero when the key produces no text.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_key_get_utf32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint StateKeyGetUtf32(XkbHandle state, uint key);

    /// <summary>Gets the keysym a key produces in the current state.</summary>
    /// <param name="state">The state.</param>
    /// <param name="key">The XKB key code, which is the evdev code plus eight.</param>
    /// <returns>The keysym, or zero when the key has none.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_state_key_get_one_sym")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint StateKeyGetOneSym(XkbHandle state, uint key);

    /// <summary>Gets the Unicode scalar of a keysym.</summary>
    /// <param name="keysym">The keysym.</param>
    /// <returns>The scalar, or zero when the keysym has no text.</returns>
    [LibraryImport("libxkbcommon.so.0", EntryPoint = "xkb_keysym_to_utf32")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial uint KeysymToUtf32(uint keysym);
}
