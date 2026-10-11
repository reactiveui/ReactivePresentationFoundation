// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Reports whether a clock produces an animation value.</summary>
public enum ClockState
{
    /// <summary>The active interval is running.</summary>
    Active = 0,

    /// <summary>The final value is held.</summary>
    Filling = 1,

    /// <summary>No value is produced.</summary>
    Stopped = 2,
}
