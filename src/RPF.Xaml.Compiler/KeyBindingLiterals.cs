// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Converts canonical key and modifier names without a presentation runtime dependency.</summary>
internal static class KeyBindingLiterals
{
    /// <summary>The greatest function key defined by the canonical key enum.</summary>
    private const int MaximumFunctionKeyNumber = 24;

    /// <summary>The non-alphanumeric canonical WPF keyboard key names.</summary>
    private static readonly HashSet<string> KeyNames = new(
        ("None Cancel Back Tab LineFeed Clear Return Enter Pause Capital CapsLock KanaMode HangulMode JunjaMode FinalMode HanjaMode KanjiMode Escape " +
         "ImeConvert ImeNonConvert ImeAccept ImeModeChange Space Prior PageUp Next PageDown End Home Left Up Right Down Select Print Execute Snapshot PrintScreen Insert Delete Help " +
         "LWin RWin Apps Sleep Multiply Add Separator Subtract Decimal Divide NumLock Scroll LeftShift RightShift LeftCtrl RightCtrl LeftAlt RightAlt " +
         "BrowserBack BrowserForward BrowserRefresh BrowserStop BrowserSearch BrowserFavorites BrowserHome VolumeMute VolumeDown VolumeUp MediaNextTrack MediaPreviousTrack MediaStop MediaPlayPause " +
         "LaunchMail SelectMedia LaunchApplication1 LaunchApplication2 Oem1 OemSemicolon OemPlus OemComma OemMinus OemPeriod Oem2 OemQuestion Oem3 OemTilde AbntC1 AbntC2 " +
         "Oem4 OemOpenBrackets Oem5 OemPipe Oem6 OemCloseBrackets Oem7 OemQuotes Oem8 Oem102 OemBackslash ImeProcessed System OemAttn DbeAlphanumeric OemFinish DbeKatakana " +
         "OemCopy DbeHiragana OemAuto DbeSbcsChar OemEnlw DbeDbcsChar OemBackTab DbeRoman Attn DbeNoRoman CrSel DbeEnterWordRegisterMode ExSel DbeEnterImeConfigureMode " +
         "EraseEof DbeFlushString Play DbeCodeInput Zoom DbeNoCodeInput NoName DbeDetermineString Pa1 DbeEnterDialogConversionMode OemClear DeadCharProcessed").Split(' '),
        StringComparer.OrdinalIgnoreCase);

    /// <summary>Converts one defined Key name or alphanumeric shorthand.</summary>
    /// <param name="attribute">The key attribute.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <returns>The typed Key expression.</returns>
    internal static string Key(XamlAttribute attribute, XamlSyntax syntax)
    {
        var source = attribute.Value.Trim();
        if (!TryGetKeyName(source, out var name))
        {
            throw syntax.Error(attribute, "KeyBinding.Key requires a defined keyboard key name.");
        }

        return $"global::System.Windows.Input.Key.{name}";
    }

    /// <summary>Converts a plus-separated modifier list using WPF's familiar aliases.</summary>
    /// <param name="attribute">The modifier attribute.</param>
    /// <param name="syntax">The source diagnostics.</param>
    /// <returns>The typed modifier expression.</returns>
    internal static string Modifiers(XamlAttribute attribute, XamlSyntax syntax)
    {
        List<string> modifiers = [];
        foreach (var item in attribute.Value.Split('+'))
        {
            var name = item.Trim().ToUpperInvariant() switch
            {
                "NONE" => "None",
                "ALT" => "Alt",
                "CONTROL" or "CTRL" => "Control",
                "SHIFT" => "Shift",
                "WINDOWS" or "WIN" => "Windows",
                _ => throw syntax.Error(attribute, "KeyBinding.Modifiers requires None, Alt, Control, Shift, or Windows separated by '+'."),
            };
            modifiers.Add($"global::System.Windows.Input.ModifierKeys.{name}");
        }

        return string.Join(" | ", modifiers);
    }

    /// <summary>Resolves a supported key name without mixing syntax diagnostics into conversion.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether the token names a supported key.</returns>
    private static bool TryGetKeyName(string source, out string name)
    {
        if (TryGetSimpleKeyName(source, out name) || TryGetNumberedKeyName(source, out name))
        {
            return true;
        }

        name = string.Empty;
        return false;
    }

    /// <summary>Resolves alphabetic, numeric, or named keys.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a simple key name was resolved.</returns>
    private static bool TryGetSimpleKeyName(string source, out string name)
    {
        if (TryGetLetterKey(source, out name) || TryGetDigitKey(source, out name))
        {
            return true;
        }

        return KeyNames.TryGetValue(source, out name!);
    }

    /// <summary>Resolves digit, numeric-pad, or function key names.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a numbered key name was resolved.</returns>
    private static bool TryGetNumberedKeyName(string source, out string name) =>
        TryGetPrefixedDigitKey(source, out name) || TryGetNumpadKey(source, out name) || TryGetFunctionKey(source, out name);

    /// <summary>Converts one alphabetic key shorthand.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether an alphabetic shorthand was resolved.</returns>
    private static bool TryGetLetterKey(string source, out string name)
    {
        if (source.Length == 1 && char.IsAsciiLetter(source[0]))
        {
            name = source.ToUpperInvariant();
            return true;
        }

        name = string.Empty;
        return false;
    }

    /// <summary>Converts one numeric key shorthand.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a numeric shorthand was resolved.</returns>
    private static bool TryGetDigitKey(string source, out string name)
    {
        if (source.Length == 1 && char.IsAsciiDigit(source[0]))
        {
            name = $"D{source}";
            return true;
        }

        name = string.Empty;
        return false;
    }

    /// <summary>Converts a D-prefixed numeric key name.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a D-prefixed digit was resolved.</returns>
    private static bool TryGetPrefixedDigitKey(string source, out string name)
    {
        if (source.Length == 2 && char.ToUpperInvariant(source[0]) == 'D' && char.IsAsciiDigit(source[1]))
        {
            name = source.ToUpperInvariant();
            return true;
        }

        name = string.Empty;
        return false;
    }

    /// <summary>Converts a NumPad digit key name.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a numeric-pad digit was resolved.</returns>
    private static bool TryGetNumpadKey(string source, out string name)
    {
        if (source.StartsWith("NumPad", StringComparison.OrdinalIgnoreCase) && source.Length == 7 && char.IsAsciiDigit(source[6]))
        {
            name = $"NumPad{source[6]}";
            return true;
        }

        name = string.Empty;
        return false;
    }

    /// <summary>Converts a defined function key name.</summary>
    /// <param name="source">The source key token.</param>
    /// <param name="name">The canonical key name.</param>
    /// <returns>Whether a defined function key was resolved.</returns>
    private static bool TryGetFunctionKey(string source, out string name)
    {
        if (source.Length > 1 && char.ToUpperInvariant(source[0]) == 'F' &&
            int.TryParse(source.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var function) &&
            function is >= 1 and <= MaximumFunctionKeyNumber)
        {
            name = $"F{function.ToString(CultureInfo.InvariantCulture)}";
            return true;
        }

        name = string.Empty;
        return false;
    }
}
