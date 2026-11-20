// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input.StylusPlugIns;

/// <summary>Identifies the kind of stylus input that is delivered to a stylus plug-in.</summary>
internal enum StylusPlugInEvent
{
    /// <summary>The stylus entered the element.</summary>
    Enter,

    /// <summary>The stylus left the element.</summary>
    Leave,

    /// <summary>The stylus touched the surface.</summary>
    Down,

    /// <summary>The stylus moved.</summary>
    Move,

    /// <summary>The stylus left the surface.</summary>
    Up,
}
