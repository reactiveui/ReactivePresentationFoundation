// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Indicates whether the system power is online, or that the system power status is unknown.</summary>
public enum PowerLineStatus
{
    /// <summary>The system power is not on.</summary>
    Offline = 0,

    /// <summary>The system power is on.</summary>
    Online = 1,

    /// <summary>The status of the system power cannot be determined.</summary>
    Unknown = 255,
}
