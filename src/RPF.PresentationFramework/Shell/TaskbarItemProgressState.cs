// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

/// <summary>Specifies the state of the progress indicator in the Windows taskbar.</summary>
public enum TaskbarItemProgressState
{
    /// <summary>No progress indicator is displayed in the taskbar button.</summary>
    None = 0,

    /// <summary>A pulsing green indicator is displayed in the taskbar button.</summary>
    Indeterminate = 1,

    /// <summary>A green progress indicator is displayed in the taskbar button.</summary>
    Normal = 2,

    /// <summary>A red progress indicator is displayed in the taskbar button.</summary>
    Error = 3,

    /// <summary>A yellow progress indicator is displayed in the taskbar button.</summary>
    Paused = 4,
}
