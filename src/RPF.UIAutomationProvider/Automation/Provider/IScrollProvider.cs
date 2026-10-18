// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a control's ability to scroll its content.</summary>
[ComVisible(true)]
[Guid("b38b8077-1fc3-42a5-8cae-d40c2215055a")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IScrollProvider
{
    /// <summary>Requests scrolling horizontally and vertically by specified amounts.</summary>
    /// <param name="horizontalAmount">The amount requested for horizontal content scrolling.</param>
    /// <param name="verticalAmount">The amount requested for vertical content scrolling.</param>
    void Scroll(
        ScrollAmount horizontalAmount,
        ScrollAmount verticalAmount);

    /// <summary>Requests horizontal and vertical scroll positions by percentage.</summary>
    /// <param name="horizontalPercent">The requested horizontal position as a percentage.</param>
    /// <param name="verticalPercent">The requested vertical position as a percentage.</param>
    void SetScrollPercent(
        double horizontalPercent,
        double verticalPercent);

    /// <summary>Gets the current horizontal scroll position by percentage.</summary>
    double HorizontalScrollPercent { get; }

    /// <summary>Gets the current vertical scroll position by percentage.</summary>
    double VerticalScrollPercent { get; }

    /// <summary>Gets the percentage of horizontal content currently viewable.</summary>
    double HorizontalViewSize { get; }

    /// <summary>Gets the percentage of vertical content currently viewable.</summary>
    double VerticalViewSize { get; }

    /// <summary>Gets a value indicating whether the control can scroll horizontally.</summary>
    bool HorizontallyScrollable
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets a value indicating whether the control can scroll vertically.</summary>
    bool VerticallyScrollable
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }
}
