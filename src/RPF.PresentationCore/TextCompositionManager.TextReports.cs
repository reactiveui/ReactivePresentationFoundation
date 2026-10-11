// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>The dead key and numeric keypad (Alt-numpad) parts of the manager.</summary>
public sealed partial class TextCompositionManager
{
    /// <summary>The value that stands for a key that enters no digit.</summary>
    private const int NoDigit = -1;

    /// <summary>The number base of a number typed with the decimal keypad digits.</summary>
    private const int DecimalBase = 10;

    /// <summary>The number base of a number typed in hexadecimal.</summary>
    private const int HexadecimalBase = 16;

    /// <summary>The registry key of the input method settings.</summary>
    private const string InputMethodKeyName = "Control Panel\\Input Method";

    /// <summary>The registry value that enables hexadecimal entry on the numeric keypad.</summary>
    private const string HexNumpadValueName = "EnableHexNumpad";

    /// <summary>Stores the managers of the input managers, so the dispatcher of the host finds the one of its thread.</summary>
    private static readonly ConditionalWeakTable<InputManager, TextCompositionManager> Managers = new();

    /// <summary>Stores whether the hexadecimal keypad entry is enabled, or null when the setting has not been read.</summary>
    private static bool? _hexNumpadEnabled;

    /// <summary>Stores whether the Alt-numpad entry is enabled, or null for the default of the operating system.</summary>
    private static bool? _altNumpadEnabled;

    /// <summary>Stores the composition that a dead key started.</summary>
    private DeadCharTextComposition _deadCharTextComposition;

    /// <summary>Stores whether Alt is held and the numeric keypad enters a character.</summary>
    private bool _altNumpadEntryMode;

    /// <summary>Stores the number entered on the numeric keypad.</summary>
    private int _altNumpadEntry;

    /// <summary>Stores how the entered number is converted.</summary>
    private AltNumpadConversionMode _altNumpadConversionMode;

    /// <summary>Stores the composition of the entered number.</summary>
    private TextComposition _altNumpadComposition;

    /// <summary>Gets or sets whether the numeric keypad enters characters while Alt is held, which is the behaviour of Windows and is off on other systems.</summary>
    internal static bool IsAltNumpadEnabled
    {
        get => _altNumpadEnabled ?? OperatingSystem.IsWindows();
        set => _altNumpadEnabled = value;
    }

    /// <summary>Gets or sets whether the numeric keypad enters hexadecimal numbers, which Windows enables with the EnableHexNumpad registry value.</summary>
    internal static bool IsHexNumpadEnabled
    {
        get => _hexNumpadEnabled ??= ReadHexNumpadSetting();
        set => _hexNumpadEnabled = value;
    }

    /// <summary>Gets a value indicating whether a dead key started a composition that the next character completes.</summary>
    internal bool HasDeadCharComposition => _deadCharTextComposition is not null;

    /// <summary>Gets a value indicating whether the entered number is hexadecimal.</summary>
    private bool HexConversionMode => _altNumpadConversionMode is AltNumpadConversionMode.HexDefaultCodePage or AltNumpadConversionMode.HexUnicode;

    /// <summary>Gets the manager that follows the pipeline of an input manager, and creates it with the pipeline.</summary>
    /// <param name="inputManager">The input manager.</param>
    /// <returns>The manager.</returns>
    internal static TextCompositionManager For(InputManager inputManager) => Managers.GetValue(inputManager, Create);

    /// <summary>Handles a character that the host reported: it completes the composition of the Alt-numpad entry, starts a dead key composition, or completes it.</summary>
    /// <param name="source">The element that receives the text.</param>
    /// <param name="text">The reported character; the spacing form of the accent for a dead key.</param>
    /// <param name="isSystem">Whether the character was typed with Alt.</param>
    /// <param name="isControl">Whether the character is a control character.</param>
    /// <param name="isDead">Whether the character is the accent of a dead key.</param>
    /// <param name="handled">Whether a handler handled the composition input that the report raised.</param>
    /// <returns>Whether the report was consumed. When it is not, the host raises the text input of the character itself.</returns>
    internal bool ProcessTextReport(IInputElement source, string text, bool isSystem, bool isControl, bool isDead, out bool handled)
    {
        handled = false;
        if (CompleteAltNumpadComposition(text))
        {
            return true;
        }

        if (isDead)
        {
            handled = StartDeadCharComposition(source, text, isSystem, isControl);
            return true;
        }

        if (_deadCharTextComposition is null)
        {
            return false;
        }

        handled = CompleteDeadCharComposition(text, isSystem, isControl);
        return true;
    }

    /// <summary>Ends a pending dead key composition without a character, as WPF does when the focus changes.</summary>
    internal void CompleteDeadCharComposition() => _ = CompleteDeadCharComposition(string.Empty, false, false);

    /// <summary>Creates the manager of an input manager and attaches it to the pipeline.</summary>
    /// <param name="inputManager">The input manager.</param>
    /// <returns>The manager.</returns>
    private static TextCompositionManager Create(InputManager inputManager)
    {
        TextCompositionManager manager = new(inputManager);
        inputManager.PreProcessInput += manager.PreProcessInput;
        inputManager.PostProcessInput += manager.PostProcessInput;
        return manager;
    }

    /// <summary>Reads the setting that enables hexadecimal entry on the numeric keypad.</summary>
    /// <returns>Whether hexadecimal entry is enabled.</returns>
    private static bool ReadHexNumpadSetting()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        using var key = Registry.CurrentUser.OpenSubKey(InputMethodKeyName);
        return key?.GetValue(HexNumpadValueName) is string value && value != "0";
    }

    /// <summary>Converts a key to the digit that it enters on the numeric keypad.</summary>
    /// <param name="key">The key.</param>
    /// <param name="hex">Whether hexadecimal digits are entered.</param>
    /// <returns>The digit, or -1 when the key does not enter one.</returns>
    private static int GetNewEntry(Key key, bool hex)
    {
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return key - Key.NumPad0;
        }

        return hex ? HexDigit(key) : NoDigit;
    }

    /// <summary>Converts a key to the hexadecimal digit that it enters.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The digit, or -1 when the key does not enter one.</returns>
    private static int HexDigit(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => key - Key.D0,
        >= Key.A and <= Key.F => key - Key.A + DecimalBase,
        _ => NoDigit,
    };

    /// <summary>Marks a composition as system or control text.</summary>
    /// <param name="composition">The composition.</param>
    /// <param name="isSystem">Whether the text was typed with Alt.</param>
    /// <param name="isControl">Whether the text is a control character.</param>
    private static void ApplyKind(TextComposition composition, bool isSystem, bool isControl)
    {
        if (isSystem)
        {
            composition.MakeSystem();
        }
        else if (isControl)
        {
            composition.MakeControl();
        }
    }

    /// <summary>Starts or ends the entry mode and enters numbers for the key presses that go to the numeric keypad.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The input that is about to be routed.</param>
    private void PreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        if (e.StagingItem.Input is not KeyEventArgs keyArgs)
        {
            return;
        }

        if (ReferenceEquals(keyArgs.RoutedEvent, Keyboard.KeyDownEvent) && !keyArgs.Handled && IsAltNumpadEnabled)
        {
            PreProcessKeyDown(e, keyArgs);
        }
        else if (ReferenceEquals(keyArgs.RoutedEvent, Keyboard.PreviewKeyDownEvent) && !keyArgs.Handled &&
            _deadCharTextComposition is { Stage: TextCompositionStage.Started })
        {
            // The key that completes a dead key composition is reported as a dead character processed key and is not a command.
            keyArgs.MarkDeadCharProcessed();
        }
    }

    /// <summary>Handles a key press while the numeric keypad can enter a character.</summary>
    /// <param name="e">The input that is about to be routed.</param>
    /// <param name="keyArgs">The key press.</param>
    private void PreProcessKeyDown(PreProcessInputEventArgs e, KeyEventArgs keyArgs)
    {
        if (!_altNumpadEntryMode)
        {
            EnterAltNumpadEntryMode(keyArgs.RealKey);
            return;
        }

        if (HandleAltNumpadEntry(keyArgs.RealKey))
        {
            if (_altNumpadComposition is null)
            {
                _altNumpadComposition = new(_inputManager, keyArgs.Source as IInputElement, string.Empty, TextCompositionAutoComplete.Off, keyArgs.Device);
                keyArgs.Handled = UnsafeStartComposition(_altNumpadComposition);
            }
            else
            {
                _altNumpadComposition.ClearTexts();
                keyArgs.Handled = UnsafeUpdateComposition(_altNumpadComposition);
            }

            // The key was used for the entry, so nobody else can handle it.
            e.Cancel();
            return;
        }

        if (_altNumpadComposition is null)
        {
            return;
        }

        // The entry was reset, so the composition ends.
        _altNumpadComposition.ClearTexts();
        _altNumpadComposition.Complete();
        ClearAltNumpadComposition();
    }

    /// <summary>Generates the text of the entered number when Alt is released and cancels the entry when the key release was handled.</summary>
    /// <param name="keyArgs">The key release.</param>
    private void PostProcessKeyUp(KeyEventArgs keyArgs)
    {
        if (keyArgs.Handled)
        {
            // Someone handled the Alt key release, so the entry is cancelled.
            _altNumpadEntryMode = false;
            _altNumpadEntry = 0;
            _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
            return;
        }

        if (keyArgs.RealKey is not (Key.LeftAlt or Key.RightAlt) || (Keyboard.Modifiers & ModifierKeys.Alt) != 0 || !_altNumpadEntryMode)
        {
            return;
        }

        _altNumpadEntryMode = false;
        if (_altNumpadEntry == 0 || _altNumpadComposition is null)
        {
            return;
        }

        // The composition completes when the host reports the character, as it does after the entry on Windows.
        _altNumpadComposition.ClearTexts();
        _altNumpadComposition.SetText(AltNumpadText());
    }

    /// <summary>Converts the entered number to text.</summary>
    /// <returns>The text.</returns>
    private string AltNumpadText() => _altNumpadConversionMode switch
    {
        AltNumpadConversionMode.OEMCodePage => AltNumpadEncoding.Decode(AltNumpadEncoding.OemCodePage(), _altNumpadEntry),
        AltNumpadConversionMode.HexUnicode => ((char)_altNumpadEntry).ToString(),
        _ => AltNumpadEncoding.Decode(InputLanguageManager.Current.CurrentInputLanguage.TextInfo.ANSICodePage, _altNumpadEntry),
    };

    /// <summary>Raises the text input of the entered number when the host reports the same character, and cancels the entry otherwise.</summary>
    /// <param name="text">The reported character.</param>
    /// <returns>Whether the reported character is the entered number.</returns>
    private bool CompleteAltNumpadComposition(string text)
    {
        if (_altNumpadComposition is null)
        {
            return false;
        }

        var matches = text.Equals(_altNumpadComposition.Text, StringComparison.Ordinal);
        if (!matches)
        {
            // The character does not match the entry, so the composition is cancelled and the character is processed on its own.
            _altNumpadComposition.ClearTexts();
        }

        var composition = _altNumpadComposition;
        ClearAltNumpadComposition();
        composition.Complete();
        return matches;
    }

    /// <summary>Starts the composition of a dead key.</summary>
    /// <param name="source">The element that receives the composition.</param>
    /// <param name="text">The spacing accent.</param>
    /// <param name="isSystem">Whether the key was typed with Alt.</param>
    /// <param name="isControl">Whether the character is a control character.</param>
    /// <returns>Whether a handler handled the start.</returns>
    private bool StartDeadCharComposition(IInputElement source, string text, bool isSystem, bool isControl)
    {
        _deadCharTextComposition = new(_inputManager, source, text, TextCompositionAutoComplete.Off, _inputManager.PrimaryKeyboardDevice);
        ApplyKind(_deadCharTextComposition, isSystem, isControl);
        return UnsafeStartComposition(_deadCharTextComposition);
    }

    /// <summary>Combines the character that follows a dead key into its composition, which then completes.</summary>
    /// <param name="text">The character.</param>
    /// <param name="isSystem">Whether the character was typed with Alt.</param>
    /// <param name="isControl">Whether the character is a control character.</param>
    /// <returns>Whether a handler handled the update.</returns>
    private bool CompleteDeadCharComposition(string text, bool isSystem, bool isControl)
    {
        if (_deadCharTextComposition is null)
        {
            return false;
        }

        _deadCharTextComposition.ClearTexts();
        _deadCharTextComposition.SetText(isControl ? string.Empty : text);
        _deadCharTextComposition.Composed = true;
        ApplyKind(_deadCharTextComposition, isSystem, false);
        return UnsafeUpdateComposition(_deadCharTextComposition);
    }

    /// <summary>Completes the dead key composition when its character has been combined into it.</summary>
    /// <param name="textArgs">The update that was just routed.</param>
    private void PostProcessTextInputUpdate(TextCompositionEventArgs textArgs)
    {
        if (textArgs.Handled || !ReferenceEquals(textArgs.TextComposition, _deadCharTextComposition) || !_deadCharTextComposition.Composed)
        {
            return;
        }

        // Clear the composition first, so that a handler that raises more text input does not complete it twice.
        var composition = _deadCharTextComposition;
        _deadCharTextComposition = null;
        textArgs.Handled = UnsafeCompleteComposition(composition);
    }

    /// <summary>Enters the Alt-numpad mode when an Alt key is pressed.</summary>
    /// <param name="key">The pressed key.</param>
    private void EnterAltNumpadEntryMode(Key key)
    {
        if (key is not (Key.LeftAlt or Key.RightAlt))
        {
            return;
        }

        _altNumpadEntryMode = true;
        _altNumpadEntry = 0;
        _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
    }

    /// <summary>Enters one key of the numeric keypad into the number.</summary>
    /// <param name="key">The pressed key.</param>
    /// <returns>Whether the key was used for the entry.</returns>
    private bool HandleAltNumpadEntry(Key key)
    {
        // Alt was released, so the entry ends.
        if ((Keyboard.Modifiers & ModifierKeys.Alt) == 0)
        {
            return false;
        }

        if (key is Key.Decimal or Key.Add)
        {
            return EnterHexMode(key == Key.Add ? AltNumpadConversionMode.HexUnicode : AltNumpadConversionMode.HexDefaultCodePage);
        }

        var digit = GetNewEntry(key, HexConversionMode);
        if (digit == NoDigit)
        {
            _altNumpadEntry = 0;
            _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
            return false;
        }

        // A leading zero selects the default code page.
        if (_altNumpadEntry == 0 && digit == 0)
        {
            _altNumpadConversionMode = AltNumpadConversionMode.DefaultCodePage;
        }

        _altNumpadEntry = (_altNumpadEntry * (HexConversionMode ? HexadecimalBase : DecimalBase)) + digit;
        return true;
    }

    /// <summary>Switches to hexadecimal entry when it is enabled, and resets the entry otherwise.</summary>
    /// <param name="mode">The hexadecimal mode that the key selects.</param>
    /// <returns>Whether the key was used for the entry.</returns>
    private bool EnterHexMode(AltNumpadConversionMode mode)
    {
        _altNumpadEntry = 0;
        var enabled = IsHexNumpadEnabled;
        _altNumpadConversionMode = enabled ? mode : AltNumpadConversionMode.OEMCodePage;
        return enabled;
    }

    /// <summary>Forgets the composition of the entered number and resets the entry.</summary>
    private void ClearAltNumpadComposition()
    {
        _altNumpadComposition = null;
        _altNumpadConversionMode = AltNumpadConversionMode.OEMCodePage;
        _altNumpadEntry = 0;
    }
}

#nullable restore annotations
