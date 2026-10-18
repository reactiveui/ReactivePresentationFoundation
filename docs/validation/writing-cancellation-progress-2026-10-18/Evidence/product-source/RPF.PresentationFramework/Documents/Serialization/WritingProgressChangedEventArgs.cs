// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, SerializerWriterEventHandlers.cs.
using System.ComponentModel;

namespace System.Windows.Documents.Serialization;

#nullable disable annotations

/// <summary>Provides the level, sequence number and percentage of writing progress.</summary>
public class WritingProgressChangedEventArgs : ProgressChangedEventArgs
{
    /// <summary>The unvalidated sequence number.</summary>
    private readonly int _number;

    /// <summary>The unvalidated writing level.</summary>
    private readonly WritingProgressChangeLevel _writingLevel;

    /// <summary>Initializes a new instance of the <see cref="WritingProgressChangedEventArgs"/> class.</summary>
    /// <param name="writingLevel">The scope of the progress notification.</param>
    /// <param name="number">The sequence number.</param>
    /// <param name="progressPercentage">The progress percentage.</param>
    /// <param name="state">The operation's user state.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical metadata without synthesized attributes.")]
    public WritingProgressChangedEventArgs(WritingProgressChangeLevel writingLevel, int number, int progressPercentage, object state)
        : base(progressPercentage, state)
    {
        _number = number;
        _writingLevel = writingLevel;
    }

    /// <summary>Gets the sequence number.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without synthesized attributes.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserves the canonical backing field and explicit getter metadata.")]
    public int Number
    {
        get => _number;
    }

    /// <summary>Gets the scope of the progress notification.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit getter preserves canonical metadata without synthesized attributes.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2200", Justification = "Preserves the canonical backing field and explicit getter metadata.")]
    public WritingProgressChangeLevel WritingLevel
    {
        get => _writingLevel;
    }
}

#nullable restore annotations
