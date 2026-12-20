// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>Which forms a lookup accepts: words of the list and their affixed forms, compound words, or both.</summary>
internal enum CompoundUse
{
    /// <summary>A word of the list, an affixed form or a compound word.</summary>
    Any,

    /// <summary>A word of the list or an affixed form; no compound word. The first pass of the suggestions checks the candidates so.</summary>
    Never,

    /// <summary>Only a compound word. The compound pass of the suggestions checks the candidates so.</summary>
    Only,
}
