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
    public int ComprehensiveCheck(string text, List<WindowsSpellingError> errors)
    {
        if (_checker.IsNull)
        {
            return ComObject.Ok;
        }

        Unsafe.SkipInit(out nint enumerator);
        int hr;
        fixed (char* chars = text)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, nint*, int>)_checker.Method(ComprehensiveCheckSlot))(_checker.Handle, chars, &enumerator);
        }

        if (hr < ComObject.Ok || enumerator == 0)
        {
            return hr;
        }

        var list = new ComObject(enumerator);
        hr = ReadErrors(list, errors);
        list.Release();
        return hr;
    }

    /// <inheritdoc/>
    public int Suggest(string word, List<string> suggestions)
    {
        if (_checker.IsNull)
        {
            return ComObject.Ok;
        }

        Unsafe.SkipInit(out nint enumerator);
        int hr;
        fixed (char* chars = word)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, char*, nint*, int>)_checker.Method(SuggestSlot))(_checker.Handle, chars, &enumerator);
        }

        if (hr < ComObject.Ok || enumerator == 0)
        {
            return hr;
        }

        var list = new ComObject(enumerator);
        hr = ReadStrings(list, suggestions);
        list.Release();
        return hr;
    }

    /// <inheritdoc/>
    public int Ignore(string word)
    {
        if (_checker.IsNull)
        {
            return ComObject.Ok;
        }

        fixed (char* chars = word)
        {
            return ((delegate* unmanaged[MemberFunction]<nint, char*, int>)_checker.Method(IgnoreSlot))(_checker.Handle, chars);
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
    /// <param name="errors">The list that receives the errors.</param>
    /// <returns>The <c>HRESULT</c> of the first failing call, or 0.</returns>
    private static int ReadErrors(ComObject enumerator, List<WindowsSpellingError> errors)
    {
        while (true)
        {
            Unsafe.SkipInit(out nint error);
            var hr = ((delegate* unmanaged[MemberFunction]<nint, nint*, int>)enumerator.Method(NextErrorSlot))(enumerator.Handle, &error);

            // S_OK delivers an error; S_FALSE ends the enumeration; a failure is reported so that the check can be retried, as WPF does.
            if (hr != ComObject.Ok || error == 0)
            {
                return hr < ComObject.Ok ? hr : ComObject.Ok;
            }

            var item = new ComObject(error);
            hr = ReadError(item, out var read);
            item.Release();
            if (hr < ComObject.Ok)
            {
                return hr;
            }

            errors.Add(read);
        }
    }

    /// <summary>Reads the properties of an <c>ISpellingError</c>.</summary>
    /// <param name="error">The error.</param>
    /// <param name="read">The error with its position, action and replacement.</param>
    /// <returns>The <c>HRESULT</c> of the first failing property, or 0.</returns>
    private static int ReadError(ComObject error, out WindowsSpellingError read)
    {
        read = default;
        uint start = 0;
        uint length = 0;
        var action = 0;
        var hr = ((delegate* unmanaged[MemberFunction]<nint, uint*, int>)error.Method(StartIndexSlot))(error.Handle, &start);
        if (hr >= ComObject.Ok)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, uint*, int>)error.Method(LengthSlot))(error.Handle, &length);
        }

        if (hr >= ComObject.Ok)
        {
            hr = ((delegate* unmanaged[MemberFunction]<nint, int*, int>)error.Method(CorrectiveActionSlot))(error.Handle, &action);
        }

        if (hr < ComObject.Ok)
        {
            return hr;
        }

        char* replacement;
        hr = ((delegate* unmanaged[MemberFunction]<nint, char**, int>)error.Method(ReplacementSlot))(error.Handle, &replacement);
        if (hr < ComObject.Ok)
        {
            return hr;
        }

        var text = string.Empty;
        if (replacement is not null)
        {
            text = new(replacement);
            Marshal.FreeCoTaskMem((nint)replacement);
        }

        read = new((int)start, (int)length, (WindowsSpellingErrorAction)action, text);
        return ComObject.Ok;
    }

    /// <summary>Reads the strings of an <c>IEnumString</c> to its end.</summary>
    /// <param name="enumerator">The enumerator.</param>
    /// <param name="strings">The list that receives the strings.</param>
    /// <returns>The <c>HRESULT</c> of the first failing call, or 0.</returns>
    private static int ReadStrings(ComObject enumerator, List<string> strings)
    {
        for (var count = 0; count < MostSuggestions; count++)
        {
            char* item;
            Unsafe.SkipInit(out uint fetched);
            var hr = ((delegate* unmanaged[MemberFunction]<nint, uint, char**, uint*, int>)enumerator.Method(NextStringSlot))(enumerator.Handle, 1, &item, &fetched);
            if (hr < ComObject.Ok)
            {
                return hr;
            }

            if (hr != ComObject.Ok || fetched == 0 || item is null)
            {
                return ComObject.Ok;
            }

            strings.Add(new(item));
            Marshal.FreeCoTaskMem((nint)item);
        }

        return ComObject.Ok;
    }
}
