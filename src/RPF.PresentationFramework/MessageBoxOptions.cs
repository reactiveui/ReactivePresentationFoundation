// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies special display options for a message box.</summary>
[Flags]
public enum MessageBoxOptions
{
    /// <summary>No options are set.</summary>
    None = 0,

    /// <summary>The message box is displayed on the default desktop of the interactive window station. Specifies that the message box is displayed from a .NET Windows Service application in
    /// order to notify the user of an event.</summary>
    DefaultDesktopOnly = 131_072,

    /// <summary>The message box text and title bar caption are right-aligned.</summary>
    RightAlign = 524_288,

    /// <summary>All text, buttons, icons, and title bars are displayed right-to-left.</summary>
    RtlReading = 1_048_576,

    /// <summary>The message box is displayed on the currently active desktop even if a user is not logged on to the computer. Specifies that the message box is displayed from a .NET Windows
    /// Service application in order to notify the user of an event.</summary>
    ServiceNotification = 2_097_152,
}
