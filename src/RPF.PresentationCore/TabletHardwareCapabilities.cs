// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical TabletHardwareCapabilities input values.</summary>
[Flags]
[Serializable]
public enum TabletHardwareCapabilities
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies Integrated.</summary>
    Integrated = 1,

    /// <summary>Identifies StylusMustTouch.</summary>
    StylusMustTouch = 2,

    /// <summary>Identifies HardProximity.</summary>
    HardProximity = 4,

    /// <summary>Identifies StylusHasPhysicalIds.</summary>
    StylusHasPhysicalIds = 8,

    /// <summary>Identifies SupportsPressure.</summary>
    SupportsPressure = 1_073_741_824,
}
