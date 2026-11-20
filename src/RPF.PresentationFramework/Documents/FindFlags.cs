// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextFindEngine.cs.
namespace System.Windows.Documents;

/// <summary>The options of a text search.</summary>
[Flags]
internal enum FindFlags
{
    /// <summary>Search forward, ignoring case, diacritics, kashida and the hamza of the alef.</summary>
    None = 0x0,

    /// <summary>Search backward from the end of the range.</summary>
    FindInReverse = 0x2,

    /// <summary>Match only whole words.</summary>
    FindWholeWordsOnly = 0x4,

    /// <summary>Match the case.</summary>
    MatchCase = 0x8,

    /// <summary>Match the diacritics.</summary>
    MatchDiacritics = 0x10,

    /// <summary>Match the kashida.</summary>
    MatchKashida = 0x20,

    /// <summary>Match the hamza of the alef.</summary>
    MatchAlefHamza = 0x40,
}
