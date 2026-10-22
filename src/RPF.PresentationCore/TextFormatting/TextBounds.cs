// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextBounds.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Describes the rectangle, direction and run bounds of a text range.</summary>
public sealed class TextBounds
{
    /// <summary>The rectangle.</summary>
    private readonly Rect _bounds;

    /// <summary>The text direction.</summary>
    private readonly FlowDirection _flowDirection;

    /// <summary>The retained run bounds.</summary>
    private readonly IList<TextRunBounds> _runBounds;

    /// <summary>Initializes a new instance of the <see cref="TextBounds"/> class.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="flowDirection">The direction.</param>
    /// <param name="runBounds">The retained list.</param>
    [SuppressMessage("Style", "SST2241", Justification = "A primary constructor would expose WPF's internal construction publicly.")]
    internal TextBounds(Rect bounds, FlowDirection flowDirection, IList<TextRunBounds> runBounds)
    {
        _bounds = bounds;
        _flowDirection = flowDirection;
        _runBounds = runBounds;
    }

    /// <summary>Gets the rectangle.</summary>
    public Rect Rectangle => _bounds;

    /// <summary>Gets the retained list.</summary>
    public IList<TextRunBounds> TextRunBounds => _runBounds;

    /// <summary>Gets the text direction.</summary>
    public FlowDirection FlowDirection => _flowDirection;
}
