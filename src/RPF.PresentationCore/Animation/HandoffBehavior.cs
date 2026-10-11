// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Determines how an applied animation interacts with existing clocks.</summary>
public enum HandoffBehavior
{
    /// <summary>Captures the current value and replaces previous clocks.</summary>
    SnapshotAndReplace = 0,

    /// <summary>Appends a clock whose origin is the previous clock's output.</summary>
    Compose = 1,
}
