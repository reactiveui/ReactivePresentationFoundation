// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using RPF.Wayland.Interop;

namespace RPF.Wayland;

/// <summary>Turns key presses into text using the compositor's keymap and libxkbcommon, when that library is present.</summary>
internal sealed unsafe class XkbKeyboard : IDisposable
{
    /// <summary>The offset between evdev key codes and XKB key codes.</summary>
    private const uint EvdevOffset = 8;

    /// <summary>The XKB context shared by keymaps.</summary>
    private XkbHandle? _context;

    /// <summary>The compiled keymap.</summary>
    private XkbHandle? _keymap;

    /// <summary>The current modifier and layout state.</summary>
    private XkbHandle? _state;

    /// <summary>The names of the layouts of the keymap.</summary>
    private string[] _layouts = [];

    /// <summary>The index of the layout in use.</summary>
    private uint _group;

    /// <summary>Occurs when the keymap or the layout in use changed.</summary>
    internal event EventHandler? LayoutChanged;

    /// <summary>Gets the names of the layouts of the keymap, such as "English (US)", in the order of the keymap; empty before a keymap is loaded.</summary>
    internal IReadOnlyList<string> Layouts => Volatile.Read(ref _layouts);

    /// <summary>Gets the index of the layout in use.</summary>
    internal int Group => (int)Volatile.Read(ref _group);

    /// <summary>Gets a value indicating whether a keymap is loaded and text can be produced.</summary>
    internal bool IsLoaded => _state is not null;

    /// <inheritdoc />
    public void Dispose()
    {
        Release();
        _context?.Dispose();
        _context = null;
    }

    /// <summary>Gets the Unicode scalar of a keysym, for a key that did not come from the keyboard of the seat.</summary>
    /// <param name="keysym">The keysym.</param>
    /// <returns>The scalar, or zero when the keysym has no text or libxkbcommon is not present.</returns>
    internal static uint KeySymText(uint keysym)
    {
        try
        {
            return UnsafeNativeMethods.KeysymToUtf32(keysym);
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return 0;
        }
    }

    /// <summary>Loads the keymap the compositor sent; the descriptor stays open for the caller to close.</summary>
    /// <param name="descriptor">The keymap file descriptor.</param>
    /// <param name="size">The keymap size in bytes, including its terminating NUL.</param>
    /// <returns><see langword="true"/> when libxkbcommon is available and the keymap compiled.</returns>
    internal bool TryLoad(int descriptor, int size)
    {
        try
        {
            return Load(descriptor, size);
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Applies the compositor's modifier and layout state.</summary>
    /// <param name="depressed">The depressed modifier mask.</param>
    /// <param name="latched">The latched modifier mask.</param>
    /// <param name="locked">The locked modifier mask.</param>
    /// <param name="group">The locked layout group.</param>
    internal void UpdateMask(uint depressed, uint latched, uint locked, uint group)
    {
        if (_state is null)
        {
            return;
        }

        _ = UnsafeNativeMethods.StateUpdateMask(_state, depressed, latched, locked, 0, 0, group);
        if (Interlocked.Exchange(ref _group, group) == group)
        {
            return;
        }

        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Gets the Unicode scalar a key produces in the current modifier state.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The scalar, or zero when the key produces no text.</returns>
    internal uint Utf32(uint evdevCode) => _state is null
        ? 0
        : UnsafeNativeMethods.StateKeyGetUtf32(_state, evdevCode + EvdevOffset);

    /// <summary>Gets the keysym a key produces in the current modifier and layout state.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The keysym, or zero when no keymap is loaded or the key has none.</returns>
    internal uint KeySym(uint evdevCode) => _state is null ? 0 : UnsafeNativeMethods.StateKeyGetOneSym(_state, evdevCode + EvdevOffset);

    /// <summary>Gets the spacing accent of a dead key in the current modifier state.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The accent, or zero when the key is not a dead key.</returns>
    internal char DeadAccent(uint evdevCode) => _state is null
        ? '\0'
        : DeadKeys.SpacingAccent(UnsafeNativeMethods.StateKeyGetOneSym(_state, evdevCode + EvdevOffset));

    /// <summary>Reads the names of the layouts of a keymap.</summary>
    /// <param name="keymap">The keymap.</param>
    /// <returns>The names; an empty name for a layout the keymap does not name.</returns>
    private static string[] ReadLayouts(XkbHandle keymap)
    {
        var names = new string[UnsafeNativeMethods.KeymapNumLayouts(keymap)];
        for (var index = 0; index < names.Length; index++)
        {
            names[index] = Marshal.PtrToStringUTF8(UnsafeNativeMethods.KeymapLayoutGetName(keymap, (uint)index)) ?? string.Empty;
        }

        return names;
    }

    /// <summary>Compiles the keymap text and creates fresh state.</summary>
    /// <param name="descriptor">The keymap file descriptor.</param>
    /// <param name="size">The keymap size in bytes.</param>
    /// <returns><see langword="true"/> when state is ready.</returns>
    private bool Load(int descriptor, int size)
    {
        using var memory = MappedMemory.MapReadOnly(descriptor, size);
        _context ??= new(UnsafeNativeMethods.ContextNew(0), XkbKind.Context);
        if (_context.IsInvalid)
        {
            return false;
        }

        var text = memory.Slice(0, size);
        var length = !text.IsEmpty && text[^1] == 0 ? text.Length - 1 : text.Length;
        XkbHandle keymap;
        fixed (byte* start = text)
        {
            keymap = new(UnsafeNativeMethods.KeymapNewFromBuffer(_context, start, (nuint)length, UnsafeNativeMethods.FormatTextV1, 0), XkbKind.Keymap);
        }

        if (keymap.IsInvalid)
        {
            keymap.Dispose();
            return false;
        }

        XkbHandle state = new(UnsafeNativeMethods.StateNew(keymap), XkbKind.State);
        if (state.IsInvalid)
        {
            state.Dispose();
            keymap.Dispose();
            return false;
        }

        Release();
        _keymap = keymap;
        _state = state;
        Volatile.Write(ref _layouts, ReadLayouts(keymap));
        Volatile.Write(ref _group, 0);
        LayoutChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Releases the keymap and state, keeping the context.</summary>
    private void Release()
    {
        _state?.Dispose();
        _keymap?.Dispose();
        _state = null;
        _keymap = null;
    }
}
