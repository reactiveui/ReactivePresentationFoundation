// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Automation;

/// <summary>Specifies the window state, following the Office and HTML definition of WindowState.</summary>
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("fdc8f176-aed2-477a-8c89-ea04cc5f278d")]
public enum WindowVisualState
{
    /// <summary>The window is normal.</summary>
    Normal = 0,

    /// <summary>The window is maximized.</summary>
    Maximized = 1,

    /// <summary>The window is minimized.</summary>
    Minimized = 2,
}
