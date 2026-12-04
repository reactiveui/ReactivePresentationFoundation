// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/RCW.cs.
using System.Runtime.CompilerServices;
using RPF.Platform.Windows.Shell;

namespace RPF.Platform.Windows.Spelling;

/// <summary>An <c>ISpellChecker</c> of the Windows spell checking service, called through the function pointers of its table so that no runtime COM marshalling is needed.</summary>
internal sealed unsafe class WindowsComSpellChecker : IWindowsSpellChecker
{
    /// <summary>The slot of <c>Suggest</c> in <c>ISpellChecker</c>.</summary>
    private const int SuggestSlot = 5;

    /// <summary>The slot of <c>Ignore</c> in <c>ISpellChecker</c>.</summary>
    private const int IgnoreSlot = 7;

    /// <summary>The slot of <c>ComprehensiveCheck</c> in <c>ISpellChecker</c>.</summary>
    private const int ComprehensiveCheckSlot = 16;

    /// <summary>The slot of <c>Next</c> in <c>IEnumSpellingError</c>.</summary>
    private const int NextErrorSlot = 3;

    /// <summary>The slot of <c>get_StartIndex</c> in <c>ISpellingError</c>.</summary>
    private const int StartIndexSlot = 3;

    /// <summary>The slot of <c>get_Length</c> in <c>ISpellingError</c>.</summary>
    private const int LengthSlot = 4;

    /// <summary>The slot of <c>get_CorrectiveAction</c> in <c>ISpellingError</c>.</summary>
    private const int CorrectiveActionSlot = 5;

    /// <summary>The slot of <c>get_Replacement</c> in <c>ISpellingError</c>.</summary>
    private const int ReplacementSlot = 6;

    /// <summary>The slot of <c>Next</c> in <c>IEnumString</c>.</summary>
    private const int NextStringSlot = 3;

    /// <summary>The most suggestions the checker reads for a word.</summary>
    private const int MostSuggestions = 64;

    /// <summary>The checker.</summary>
    private ComObject _checker;

    /// <summary>Initializes a new instance of the <see cref="WindowsComSpellChecker"/> class.</summary>
    /// <param name="checker">The <c>ISpellChecker</c>; the instance releases it.</param>
    internal WindowsComSpellChecker(ComObject checker) => _checker = checker;

    /// <inheritdoc/>
    public IReadOnlyList<WindowsSpellingError> ComprehensiveCheck(string text)
    {
        if (_checker.IsNull)
        {
            return [];
        }

        Unsafe.SkipInit(out nint enumerator);
        int hr;
        fixed (char* chars = text)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, nint*, int>)_checker.Method(ComprehensiveCheckSlot))(_checker.Handle, chars, &enumerator);
        }

        if (hr < ComObject.Ok || enumerator == 0)
        {
            return [];
        }

        var errors = ReadErrors(new(enumerator));
        new ComObject(enumerator).Release();
        return errors;
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> Suggest(string word)
    {
        if (_checker.IsNull)
        {
            return [];
        }

        Unsafe.SkipInit(out nint enumerator);
        int hr;
        fixed (char* chars = word)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, nint*, int>)_checker.Method(SuggestSlot))(_checker.Handle, chars, &enumerator);
        }

        if (hr < ComObject.Ok || enumerator == 0)
        {
            return [];
        }

        var suggestions = ReadStrings(new(enumerator));
        new ComObject(enumerator).Release();
        return suggestions;
    }

    /// <inheritdoc/>
    public void Ignore(string word)
    {
        if (_checker.IsNull)
        {
            return;
        }

        fixed (char* chars = word)
        {
            _ = ((delegate* unmanaged[MemberFunction]<nint, char*, int>)_checker.Method(IgnoreSlot))(_checker.Handle, chars);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _checker.Release();
        _checker = default;
    }

    /// <summary>Reads the errors of an <c>IEnumSpellingError</c> to its end.</summary>
    /// <param name="enumerator">The enumerator.</param>
    /// <returns>The errors.</returns>
    private static List<WindowsSpellingError> ReadErrors(ComObject enumerator)
    {
        List<WindowsSpellingError> errors = [];
        while (true)
        {
            Unsafe.SkipInit(out nint error);
            var hr = ((delegate* unmanaged[MemberFunction]<nint, nint*, int>)enumerator.Method(NextErrorSlot))(enumerator.Handle, &error);

            // S_OK delivers an error; S_FALSE ends the enumeration.
            if (hr != ComObject.Ok || error == 0)
            {
                return errors;
            }

            var item = new ComObject(error);
            errors.Add(ReadError(item));
            item.Release();
        }
    }

    /// <summary>Reads the properties of an <c>ISpellingError</c>.</summary>
    /// <param name="error">The error.</param>
    /// <returns>The error with its position, action and replacement.</returns>
    private static WindowsSpellingError ReadError(ComObject error)
    {
        uint start = 0;
        uint length = 0;
        var action = 0;
        char* replacement;
        _ = ((delegate* unmanaged[MemberFunction]<nint, uint*, int>)error.Method(StartIndexSlot))(error.Handle, &start);
        _ = ((delegate* unmanaged[MemberFunction]<nint, uint*, int>)error.Method(LengthSlot))(error.Handle, &length);
        _ = ((delegate* unmanaged[MemberFunction]<nint, int*, int>)error.Method(CorrectiveActionSlot))(error.Handle, &action);
        var text = string.Empty;
        if (((delegate* unmanaged[MemberFunction]<nint, char**, int>)error.Method(ReplacementSlot))(error.Handle, &replacement) >= ComObject.Ok && replacement is not null)
        {
            text = new(replacement);
            Marshal.FreeCoTaskMem((nint)replacement);
        }

        return new((int)start, (int)length, (WindowsSpellingErrorAction)action, text);
    }

    /// <summary>Reads the strings of an <c>IEnumString</c> to its end.</summary>
    /// <param name="enumerator">The enumerator.</param>
    /// <returns>The strings.</returns>
    private static List<string> ReadStrings(ComObject enumerator)
    {
        List<string> strings = [];
        while (strings.Count < MostSuggestions)
        {
            char* item;
            Unsafe.SkipInit(out uint fetched);
            var hr = ((delegate* unmanaged[MemberFunction]<nint, uint, char**, uint*, int>)enumerator.Method(NextStringSlot))(enumerator.Handle, 1, &item, &fetched);
            if (hr != ComObject.Ok || fetched == 0 || item is null)
            {
                return strings;
            }

            strings.Add(new(item));
            Marshal.FreeCoTaskMem((nint)item);
        }

        return strings;
    }
}
