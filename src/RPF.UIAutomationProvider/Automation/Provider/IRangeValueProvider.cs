// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

#nullable disable

namespace System.Windows.Automation.Provider;

/// <summary>Exposes a control's value within a finite range.</summary>
[ComVisible(true)]
[Guid("36dc7aef-33e6-4691-afe1-2be7274b3d33")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[SuppressMessage(
    "Style",
    "SST1201",
    Justification = "Preserves the canonical WPF COM interface member order.")]
public interface IRangeValueProvider
{
    /// <summary>Requests the value represented by this element.</summary>
    /// <param name="value">The numeric value requested for the element.</param>
    void SetValue(double value);

    /// <summary>Gets the numeric value represented by this control.</summary>
    double Value { get; }

    /// <summary>Gets a value indicating whether the value can only be read.</summary>
    bool IsReadOnly
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        get;
    }

    /// <summary>Gets the maximum value supported by this control.</summary>
    double Maximum { get; }

    /// <summary>Gets the minimum value supported by this control.</summary>
    double Minimum { get; }

    /// <summary>Gets the value adjustment for a large change.</summary>
    double LargeChange { get; }

    /// <summary>Gets the value adjustment for a small change.</summary>
    double SmallChange { get; }
}
