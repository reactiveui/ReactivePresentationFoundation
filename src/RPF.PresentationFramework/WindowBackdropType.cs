// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/WindowBackdropType.cs.
namespace System.Windows;

/// <summary>The backdrop that the system draws behind a window.</summary>
internal enum WindowBackdropType
{
    /// <summary>The system chooses the backdrop.</summary>
    Auto,

    /// <summary>No backdrop.</summary>
    None,

    /// <summary>The backdrop of a main window, Mica on Windows 11.</summary>
    MainWindow,

    /// <summary>The backdrop of a transient window, acrylic on Windows 11.</summary>
    TransientWindow,

    /// <summary>The backdrop of a window with tabs, Mica Alt on Windows 11.</summary>
    TabbedWindow,
}
