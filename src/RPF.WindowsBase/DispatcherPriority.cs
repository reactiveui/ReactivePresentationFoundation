// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Provides dispatcher priority behavior.</summary>
public enum DispatcherPriority
{
    /// <summary>An invalid priority that cannot be scheduled.</summary>
    Invalid = -1,
    /// <summary>Work that is retained without being executed.</summary>
    Inactive = 0,
    /// <summary>Work performed when the system is idle.</summary>
    SystemIdle = 1,
    /// <summary>Work performed when the application is idle.</summary>
    ApplicationIdle = 2,
    /// <summary>Work performed after background operations.</summary>
    ContextIdle = 3,
    /// <summary>Background work.</summary>
    Background = 4,
    /// <summary>Input processing work.</summary>
    Input = 5,
    /// <summary>Loaded and unloaded element notifications.</summary>
    Loaded = 6,
    /// <summary>Rendering work.</summary>
    Render = 7,
    /// <summary>Data binding work.</summary>
    DataBind = 8,
    /// <summary>Ordinary application work.</summary>
    Normal = 9,
    /// <summary>Work with the highest priority.</summary>
    Send = 10,
}
