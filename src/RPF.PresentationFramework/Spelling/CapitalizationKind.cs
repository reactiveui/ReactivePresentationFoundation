// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The capitalisation pattern of a word.</summary>
internal enum CapitalizationKind
{
    /// <summary>The word has no capital letter.</summary>
    NoCaps,

    /// <summary>Only the first letter is a capital.</summary>
    InitialCap,

    /// <summary>All letters are capitals and there are at least two.</summary>
    AllCaps,

    /// <summary>The capitals are in other places.</summary>
    Mixed,
}
