// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/SpellChecker/SpellingError.cs.
namespace RPF.Platform.Windows.Spelling;

/// <summary>What the Windows spell checker says to do about a spelling error (<c>CORRECTIVE_ACTION</c>).</summary>
internal enum WindowsSpellingErrorAction
{
    /// <summary>There is no error.</summary>
    None = 0,

    /// <summary>The word is misspelled and the client asks for suggestions.</summary>
    GetSuggestions = 1,

    /// <summary>The word is replaced by the replacement the checker names.</summary>
    Replace = 2,

    /// <summary>The word is deleted.</summary>
    Delete = 3,
}
