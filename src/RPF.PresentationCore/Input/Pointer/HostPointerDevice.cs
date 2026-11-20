// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Input;

/// <summary>Identifies the kind of device that produced a host pointer report. This type is an RPF addition that has no WPF counterpart.</summary>
public enum HostPointerDevice
{
    /// <summary>A mouse or other pointing device that RPF reports through its mouse path.</summary>
    Mouse = 0,

    /// <summary>A pen or stylus.</summary>
    Pen = 1,

    /// <summary>A finger or other touch contact.</summary>
    Touch = 2,
}
