// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort ContentPositionParityV1433); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Represents a content-specific position.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST1496", Justification = "The canonical WPF contract declares ContentPosition abstract without abstract members.")]
public abstract class ContentPosition
{
    /// <summary>Represents a non-existent content position.</summary>
    public static readonly ContentPosition Missing = new MissingContentPosition();

    /// <summary>Provides the singleton representation of a non-existent position.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1411", Justification = "Preserves the canonical WPF nested type's nonsealed metadata contract.")]
    private class MissingContentPosition : ContentPosition;
}

#nullable restore annotations
