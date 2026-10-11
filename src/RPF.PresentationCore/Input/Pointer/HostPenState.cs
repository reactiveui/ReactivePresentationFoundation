// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Input;

/// <summary>Describes the state of a pen in a host pointer report. This type is an RPF addition that has no WPF counterpart.</summary>
[Flags]
public enum HostPenState
{
    /// <summary>No pen state is set.</summary>
    None = 0,

    /// <summary>The eraser end of the pen is the active end.</summary>
    Inverted = 1,

    /// <summary>The barrel button of the pen is held.</summary>
    Barrel = 2,
}
