// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Derives what a text control tells the native input method from its <see cref="InputMethod"/> properties.</summary>
internal static class ImeContentType
{
    /// <summary>Gets the kind of text that the input scope of a control asks for.</summary>
    /// <param name="target">The control.</param>
    /// <returns>The purpose that matches the first name of the input scope.</returns>
    internal static TextInputPurpose Purpose(DependencyObject target)
    {
        var scope = InputMethod.GetInputScope(target);
        return (scope is { Names.Count: > 0 } ? scope.Names[0] as InputScopeName : null)?.NameValue switch
        {
            InputScopeNameValue.Digits => TextInputPurpose.Digits,
            InputScopeNameValue.Number or InputScopeNameValue.NumberFullWidth => TextInputPurpose.Number,
            InputScopeNameValue.TelephoneNumber => TextInputPurpose.Phone,
            InputScopeNameValue.Url => TextInputPurpose.Url,
            InputScopeNameValue.EmailSmtpAddress or InputScopeNameValue.EmailUserName => TextInputPurpose.Email,
            InputScopeNameValue.Password => TextInputPurpose.Password,
            >= InputScopeNameValue.PersonalFullName and <= InputScopeNameValue.PersonalNameSuffix => TextInputPurpose.Name,
            >= InputScopeNameValue.Date and <= InputScopeNameValue.DateDayName => TextInputPurpose.Date,
            >= InputScopeNameValue.Time and <= InputScopeNameValue.TimeMinorSec => TextInputPurpose.Time,
            _ => TextInputPurpose.Normal,
        };
    }

    /// <summary>Gets what a text control asks of the native input method.</summary>
    /// <param name="target">The control.</param>
    /// <param name="multiline">Whether the control takes several lines.</param>
    /// <param name="spellCheck">Whether the control checks the spelling.</param>
    /// <returns>The preferred state and modes of the control, falling back to those set on <see cref="InputMethod.Current"/>, and the content hints.</returns>
    internal static TextInputMode Mode(DependencyObject target, bool multiline, bool spellCheck)
    {
        var current = InputMethod.Current;
        var state = InputMethod.GetPreferredImeState(target);
        var conversion = InputMethod.GetPreferredImeConversionMode(target);
        var sentence = InputMethod.GetPreferredImeSentenceMode(target);
        return new(
            state == InputMethodState.DoNotCare ? current.ImeState : state,
            conversion == ImeConversionModeValues.DoNotCare ? current.ImeConversionMode : conversion,
            sentence == ImeSentenceModeValues.DoNotCare ? current.ImeSentenceMode : sentence,
            Hints(Purpose(target), multiline, spellCheck));
    }

    /// <summary>Gets the content hints of a control.</summary>
    /// <param name="purpose">The purpose of the control.</param>
    /// <param name="multiline">Whether the control takes several lines.</param>
    /// <param name="spellCheck">Whether the control checks the spelling.</param>
    /// <returns>The hints.</returns>
    private static TextInputHints Hints(TextInputPurpose purpose, bool multiline, bool spellCheck)
    {
        var hints = TextInputHints.None;
        hints |= multiline ? TextInputHints.Multiline : TextInputHints.None;
        hints |= spellCheck ? TextInputHints.Spellcheck : TextInputHints.None;
        hints |= purpose is TextInputPurpose.Password or TextInputPurpose.Pin ? TextInputHints.HiddenText | TextInputHints.SensitiveData : TextInputHints.None;
        hints |= purpose is TextInputPurpose.Url or TextInputPurpose.Email ? TextInputHints.Latin : TextInputHints.None;
        return hints;
    }
}
