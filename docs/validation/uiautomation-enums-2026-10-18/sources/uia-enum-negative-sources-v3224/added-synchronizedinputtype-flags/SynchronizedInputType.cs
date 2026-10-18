// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Identifies the keyboard or mouse input event monitored by synchronized input.</summary>
[ComVisible(true)]
[Guid("fdc8f176-aed2-477a-8c89-5604c66f278d")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1008", Justification = "The genuine WPF enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1027", Justification = "The genuine WPF enum deliberately omits FlagsAttribute.")]
[System.Flags]
public enum SynchronizedInputType
{
    /// <summary>A key release event.</summary>
    KeyUp = 0x01,

    /// <summary>A key press event.</summary>
    KeyDown = 0x02,

    /// <summary>A left mouse button release event.</summary>
    MouseLeftButtonUp = 0x04,

    /// <summary>A left mouse button press event.</summary>
    MouseLeftButtonDown = 0x08,

    /// <summary>A right mouse button release event.</summary>
    MouseRightButtonUp = 0x10,

    /// <summary>A right mouse button press event.</summary>
    MouseRightButtonDown = 0x20,
}
