// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Provides access to the tablet devices connected to the system.</summary>
public static class Tablet
{
    /// <summary>Gets the tablet that most recently provided input, which is none until a tablet is connected.</summary>
    public static TabletDevice CurrentTabletDevice => StylusDevice.Current?.TabletDevice;

    /// <summary>Gets the tablet devices connected to the system, which is empty until a tablet is connected.</summary>
    public static TabletDeviceCollection TabletDevices { get; } = new();
}

#nullable restore annotations
