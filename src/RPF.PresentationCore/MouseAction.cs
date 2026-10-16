// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace System.Windows.Input;

/// <summary>Specifies a mouse action used by a mouse gesture.</summary>
[TypeConverter(typeof(MouseActionConverter))]
[ValueSerializer(typeof(MouseActionValueSerializer))]
[SuppressMessage("Design", "SST2313", Justification = "Matches the byte storage in the canonical WPF MouseAction declaration.")]
public enum MouseAction : byte
{
    /// <summary>No mouse action.</summary>
    None,
    /// <summary>A left button click.</summary>
    LeftClick,
    /// <summary>A right button click.</summary>
    RightClick,
    /// <summary>A middle button click.</summary>
    MiddleClick,
    /// <summary>A wheel click.</summary>
    WheelClick,
    /// <summary>A left button double click.</summary>
    LeftDoubleClick,
    /// <summary>A right button double click.</summary>
    RightDoubleClick,
    /// <summary>A middle button double click.</summary>
    MiddleDoubleClick,
}
