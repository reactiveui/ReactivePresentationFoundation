// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Serialization;

/// <summary>Specifies the FontSubsetterCommitPolicies enumeration contract.</summary>
[System.Flags]
public enum FontSubsetterCommitPolicies
{
    /// <summary>The None value.</summary>
    None = 0,

    /// <summary>The CommitPerPage value.</summary>
    CommitPerPage = 1,

    /// <summary>The CommitPerDocument value.</summary>
    CommitPerDocument = 2,

    /// <summary>The CommitEntireSequence value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1191", Justification = "Preserves the canonical WPF explicit composite constant value 3.")]
    CommitEntireSequence = 3,
}
