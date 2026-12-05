// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The part a text plays in the word that is checked.</summary>
internal enum LookupRole
{
    /// <summary>A whole word, which is no part of a compound word.</summary>
    Word,

    /// <summary>The first part of a compound word.</summary>
    First,

    /// <summary>A part between the first and the last of a compound word.</summary>
    Middle,

    /// <summary>The last part of a compound word.</summary>
    Last,

    /// <summary>The last part of a word that follows a <c>COMPOUNDRULE</c>, which may take suffixes.</summary>
    RuleLast,
}
