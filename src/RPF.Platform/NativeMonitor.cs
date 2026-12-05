// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>A monitor in logical screen units.</summary>
/// <param name="Bounds">The whole rectangle of the monitor.</param>
/// <param name="WorkArea">The part of the monitor that task bars and docks leave free.</param>
internal readonly record struct NativeMonitor(Rect Bounds, Rect WorkArea);
