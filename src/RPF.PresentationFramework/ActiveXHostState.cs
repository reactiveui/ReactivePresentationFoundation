// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>The states of the OLE activation of a hosted ActiveX control, in the order the host moves through them. This type is an RPF addition to WPF.</summary>
[Flags]
public enum ActiveXHostState
{
    /// <summary>The control does not exist.</summary>
    None = 0,

    /// <summary>The control object was created.</summary>
    Loaded = 1,

    /// <summary>The control is running and has its client site.</summary>
    Running = 2,

    /// <summary>The control is active in place and has a window.</summary>
    InPlaceActive = 4,

    /// <summary>The control is active in place and has the user interface focus.</summary>
    UIActive = 8,

    /// <summary>The control is open in its own window; the host never enters this state.</summary>
    Open = 16,
}
