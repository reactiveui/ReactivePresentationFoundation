// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from pinned dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Retained source and license: validation/COHORTS.md (cohort BclPassiveEventPayloadsParityV3547); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.ComponentModel;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Contains the current XPS serialization level, page and progress.</summary>
public class XpsSerializationProgressChangedEventArgs : ProgressChangedEventArgs
{
    /// <summary>Stores the page number without restricting its range.</summary>
    private readonly int _pageNumber;

    /// <summary>Stores the writing level without restricting enumeration values.</summary>
    private readonly XpsWritingProgressChangeLevel _writingLevel;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationProgressChangedEventArgs"/> class.</summary>
    /// <param name="writingLevel">The writing progress level.</param>
    /// <param name="pageNumber">The page number associated with the progress.</param>
    /// <param name="progressPercentage">The progress percentage.</param>
    /// <param name="userToken">The state associated with the operation.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the explicit WPF constructor and original field names.")]
    public XpsSerializationProgressChangedEventArgs(XpsWritingProgressChangeLevel writingLevel, int pageNumber, int progressPercentage, object userToken)
        : base(progressPercentage, userToken)
    {
        _pageNumber = pageNumber;
        _writingLevel = writingLevel;
    }

    /// <summary>Gets the writing progress level.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public XpsWritingProgressChangeLevel WritingLevel => _writingLevel;

    /// <summary>Gets the page number.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Matches the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public int PageNumber => _pageNumber;
}

#nullable restore annotations
