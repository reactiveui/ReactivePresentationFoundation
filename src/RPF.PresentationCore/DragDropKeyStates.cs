// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines the DragDropKeyStates values.</summary>
[Flags]
public enum DragDropKeyStates
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies LeftMouseButton.</summary>
    LeftMouseButton = 1,

    /// <summary>Identifies RightMouseButton.</summary>
    RightMouseButton = 2,

    /// <summary>Identifies ShiftKey.</summary>
    ShiftKey = 4,

    /// <summary>Identifies ControlKey.</summary>
    ControlKey = 8,

    /// <summary>Identifies MiddleMouseButton.</summary>
    MiddleMouseButton = 16,

    /// <summary>Identifies AltKey.</summary>
    AltKey = 32,
}
