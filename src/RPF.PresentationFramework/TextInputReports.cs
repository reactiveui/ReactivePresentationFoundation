// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>
/// The entry of a window host for the characters that the keyboard reports: dead keys and the Alt-numpad entry go through the
/// <see cref="TextCompositionManager"/> of the thread, as WPF does for the raw text input of a window. RPF addition, WPF receives these
/// reports as raw input of the Windows message loop.
/// </summary>
public static class TextInputReports
{
    /// <summary>Gets or sets whether the numeric keypad enters characters while Alt is held; on by default on Windows only.</summary>
    public static bool IsAltNumpadEnabled
    {
        get => TextCompositionManager.IsAltNumpadEnabled;
        set => TextCompositionManager.IsAltNumpadEnabled = value;
    }

    /// <summary>Gets or sets whether the numeric keypad enters hexadecimal numbers (the EnableHexNumpad setting of Windows).</summary>
    public static bool IsHexNumpadEnabled
    {
        get => TextCompositionManager.IsHexNumpadEnabled;
        set => TextCompositionManager.IsHexNumpadEnabled = value;
    }

    /// <summary>Gets a value indicating whether a dead key started a composition that the next character completes.</summary>
    public static bool HasDeadKeyComposition => TextCompositionManager.For(InputManager.Current).HasDeadCharComposition;

    /// <summary>Handles a reported character as the text composition manager does: it completes an Alt-numpad entry, starts the composition of a dead key, or completes it.</summary>
    /// <param name="source">The element that receives the text, or null when none has the focus.</param>
    /// <param name="text">The reported character; the spacing form of the accent for a dead key.</param>
    /// <param name="isSystem">Whether the character was typed with Alt.</param>
    /// <param name="isControl">Whether the character is a control character or a shortcut that types no text.</param>
    /// <param name="isDead">Whether the character is the accent of a dead key.</param>
    /// <returns>Whether the report was consumed. When it is not, the caller raises the text input of the character itself.</returns>
    public static bool ProcessText(IInputElement? source, string text, bool isSystem, bool isControl, bool isDead)
    {
        ArgumentNullException.ThrowIfNull(text);
        return TextCompositionManager.For(InputManager.Current).ProcessTextReport(source!, text, isSystem, isControl, isDead, out _);
    }

    /// <summary>Ends a pending dead key composition without a character, as WPF does when the keyboard focus leaves the window.</summary>
    public static void CompleteDeadKeyComposition() => TextCompositionManager.For(InputManager.Current).CompleteDeadCharComposition();
}
