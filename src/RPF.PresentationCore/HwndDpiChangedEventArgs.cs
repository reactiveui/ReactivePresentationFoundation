// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
// DpiChangedEventArgs.cs; retained source, license and hashes accompany this change.
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace System.Windows;

#nullable disable annotations

/// <summary>The delegate for handlers that receive HWND DPI change event data.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The HWND DPI change event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1649", Justification = "Preserve the canonical WPF delegate alongside its event args in this file.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF HwndDpiChangedEventHandler delegate name.")]
public delegate void HwndDpiChangedEventHandler(object sender, HwndDpiChangedEventArgs e);

/// <summary>Contains the old and new DPI scales and the suggested HWND rectangle.</summary>
public sealed class HwndDpiChangedEventArgs : HandledEventArgs
{
    /// <summary>Stores the DPI scale before the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly DpiScale _oldDpi;

    /// <summary>Stores the DPI scale after the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1456", Justification = "Read-only storage preserves the event payload snapshot.")]
    private readonly DpiScale _newDpi;

    /// <summary>Stores the suggested client rectangle.</summary>
    private readonly Rect _suggestedRect;

    /// <summary>Initializes a new instance of the <see cref="HwndDpiChangedEventArgs"/> class from legacy values.</summary>
    /// <param name="oldDpiX">The prior horizontal DPI.</param>
    /// <param name="oldDpiY">The prior vertical DPI.</param>
    /// <param name="newDpiX">The new horizontal DPI.</param>
    /// <param name="newDpiY">The new vertical DPI.</param>
    /// <param name="lParam">A pointer to the suggested native RECT.</param>
    [Obsolete]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the canonical internal constructor and parameter metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1305", Justification = "Preserve the canonical WPF lParam parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Preserve the canonical DPI conversion constant and native RECT offsets without adding runtime fields.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST2308", Justification = "Preserve the canonical parameterless ObsoleteAttribute metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST2310", Justification = "The obsolete internal constructor is required for WPF runtime parity.")]
    internal HwndDpiChangedEventArgs(
        double oldDpiX,
        double oldDpiY,
        double newDpiX,
        double newDpiY,
        IntPtr lParam)
        : base(false)
    {
        _oldDpi = new(oldDpiX / 96.0, oldDpiY / 96.0);
        _newDpi = new(newDpiX / 96.0, newDpiY / 96.0);
        var left = Marshal.ReadInt32(lParam);
        var top = Marshal.ReadInt32(lParam, sizeof(int));
        var right = Marshal.ReadInt32(lParam, 2 * sizeof(int));
        var bottom = Marshal.ReadInt32(lParam, 3 * sizeof(int));
        _suggestedRect = new(left, top, right - left, bottom - top);
    }

    /// <summary>Initializes a new instance of the <see cref="HwndDpiChangedEventArgs"/> class.</summary>
    /// <param name="oldDpi">The DPI scale before the change.</param>
    /// <param name="newDpi">The DPI scale after the change.</param>
    /// <param name="suggestedRect">The suggested client rectangle.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserve the canonical internal constructor and parameter metadata.")]
    internal HwndDpiChangedEventArgs(DpiScale oldDpi, DpiScale newDpi, Rect suggestedRect)
        : base(false)
    {
        _oldDpi = oldDpi;
        _newDpi = newDpi;
        _suggestedRect = suggestedRect;
    }

    /// <summary>Gets the DPI scale before the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Match the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public DpiScale OldDpi => _oldDpi;

    /// <summary>Gets the DPI scale after the change.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Match the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public DpiScale NewDpi => _newDpi;

    /// <summary>Gets the suggested client rectangle, scaled for the new DPI.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Match the reference assembly getter metadata without compiler-generated accessor attributes.")]
    public Rect SuggestedRect => _suggestedRect;
}

#nullable restore annotations
