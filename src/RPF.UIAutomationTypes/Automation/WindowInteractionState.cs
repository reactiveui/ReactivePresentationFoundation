// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Automation;

/// <summary>Specifies the current state of a window for user interaction.</summary>
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("65101cc7-7904-408e-87a7-8c6dbd83a18b")]
public enum WindowInteractionState
{
    /// <summary>The window is running; this does not guarantee it is ready for interaction or responding.</summary>
    Running = 0,

    /// <summary>The window is closing.</summary>
    Closing = 1,

    /// <summary>The window is ready for the user to interact with it.</summary>
    ReadyForUserInteraction = 2,

    /// <summary>The window is blocked by a modal window.</summary>
    BlockedByModalWindow = 3,

    /// <summary>The window is not responding.</summary>
    NotResponding = 4,
}
