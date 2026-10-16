// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical ImeSentenceModeValues input values.</summary>
[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2303", Justification = "Canonical WPF 10.0.13 requires Flags with the signed DoNotCare sentinel.")]
public enum ImeSentenceModeValues
{
    /// <summary>Identifies DoNotCare.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2461", Justification = "Canonical WPF 10.0.13 requires DoNotCare = Int32.MinValue.")]
    DoNotCare = -2_147_483_648,

    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies PluralClause.</summary>
    PluralClause = 1,

    /// <summary>Identifies SingleConversion.</summary>
    SingleConversion = 2,

    /// <summary>Identifies Automatic.</summary>
    Automatic = 4,

    /// <summary>Identifies PhrasePrediction.</summary>
    PhrasePrediction = 8,

    /// <summary>Identifies Conversation.</summary>
    Conversation = 16,
}
