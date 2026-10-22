// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextCollapsingProperties.cs.
using System.Diagnostics.CodeAnalysis;

#nullable disable annotations

namespace System.Windows.Media.TextFormatting;

/// <summary>Provides properties that describe how a text range can be collapsed.</summary>
[SuppressMessage("Design", "SST2323", Justification = "WPF requires an abstract class with protected construction and abstract property slots; an interface changes that API.")]
public abstract class TextCollapsingProperties
{
    /// <summary>Gets the width constraint for the collapsible range.</summary>
    public abstract double Width { get; }

    /// <summary>Gets the text run used as the collapsing symbol.</summary>
    public abstract TextRun Symbol { get; }

    /// <summary>Gets the style used to collapse the text.</summary>
    public abstract TextCollapsingStyle Style { get; }
}
