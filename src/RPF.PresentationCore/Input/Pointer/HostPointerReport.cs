// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation.Input;

/// <summary>Describes one pen or touch event reported by the host window, in the coordinates of the root element. This type is an RPF addition that has no WPF counterpart.</summary>
/// <param name="Device">The kind of device that produced the report.</param>
/// <param name="Action">What happened to the contact.</param>
/// <param name="PointerId">The stable identifier of the pen or touch contact.</param>
/// <param name="Position">The position in device independent pixels relative to the root element.</param>
/// <param name="Pressure">The pressure from 0 to 1, where a touch contact reports 1 while it is down.</param>
/// <param name="TiltX">The tilt of the pen along the x axis in degrees from -90 to 90.</param>
/// <param name="TiltY">The tilt of the pen along the y axis in degrees from -90 to 90.</param>
/// <param name="PenState">The pen state.</param>
/// <param name="Timestamp">The time of the event in milliseconds.</param>
/// <param name="ContactWidth">The width of the contact area of a touch in device independent pixels, or 0 when the device reports none.</param>
/// <param name="ContactHeight">The height of the contact area of a touch in device independent pixels, or 0 when the device reports none.</param>
public readonly record struct HostPointerReport(
    HostPointerDevice Device,
    HostPointerAction Action,
    int PointerId,
    Point Position,
    float Pressure,
    float TiltX,
    float TiltY,
    HostPenState PenState,
    int Timestamp,
    float ContactWidth = 0,
    float ContactHeight = 0);
