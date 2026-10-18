// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation.Provider;

/// <summary>Indicates the type of a UI Automation provider.</summary>
[Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1135", Justification = "The genuine WPF flags enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2329", Justification = "The genuine WPF flags enum has no zero-valued member.")]
public enum ProviderOptions
{
    /// <summary>Indicates that this is a client-side provider.</summary>
    ClientSideProvider = 0x0001,

    /// <summary>Indicates that this is a server-side provider.</summary>
    ServerSideProvider = 0x0002,

    /// <summary>Indicates that this is a non-client-area provider.</summary>
    NonClientAreaProvider = 0x0004,

    /// <summary>Indicates that this is an override provider.</summary>
    OverrideProvider = 0x0008,

    /// <summary>
    /// Indicates that this provider handles its own focus and does not want UI Automation
    /// to set focus to the nearest window on its behalf when AutomationElement.SetFocus is used.
    /// This option is typically used by providers for windows that appear to take focus without
    /// receiving Win32 focus, such as menus and dropdowns.
    /// </summary>
    ProviderOwnsSetFocus = 0x0010,

    /// <summary>
    /// Indicates that this provider expects calls according to COM threading rules.
    /// A provider in a single-threaded apartment is called only on the apartment thread.
    /// Only server-side providers can use this option.
    /// </summary>
    UseComThreading = 0x0020,
}
