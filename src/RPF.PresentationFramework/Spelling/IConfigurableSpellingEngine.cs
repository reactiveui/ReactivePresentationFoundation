// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>An engine of a text control that the control configures and releases when its spell checking ends.</summary>
internal interface IConfigurableSpellingEngine : ISpellingEngine
{
    /// <summary>Gets or sets the reform whose spelling is checked.</summary>
    SpellingReform Reform { get; set; }

    /// <summary>Replaces the custom dictionaries.</summary>
    /// <param name="lexicons">The dictionaries.</param>
    void SetLexicons(IReadOnlyList<LexiconWordSet> lexicons);

    /// <summary>Releases the platform speller and what was added to it.</summary>
    void Release();
}
