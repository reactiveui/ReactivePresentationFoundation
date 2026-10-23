// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>Gets a value indicating whether a keymap is loaded and text can be produced.</summary>
    internal bool IsLoaded => _state is not null;

    /// <inheritdoc />
    public void Dispose()
    {
        Release();
        _context?.Dispose();
        _context = null;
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
    }

    /// <summary>Gets the Unicode scalar a key produces in the current modifier state.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The scalar, or zero when the key produces no text.</returns>
    internal uint Utf32(uint evdevCode) => _state is null
        ? 0
        : UnsafeNativeMethods.StateKeyGetUtf32(_state, evdevCode + EvdevOffset);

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
