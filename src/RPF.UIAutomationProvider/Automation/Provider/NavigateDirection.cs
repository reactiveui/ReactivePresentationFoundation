// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Provider;

/// <summary>Specifies a direction for navigating the UI Automation tree.</summary>
[ComVisible(true)]
[Guid("670c3006-bf4c-428b-8534-e1848f645122")]
public enum NavigateDirection
{
    /// <summary>Navigates to the parent.</summary>
    Parent = 0,

    /// <summary>Navigates to the next sibling.</summary>
    NextSibling = 1,

    /// <summary>Navigates to the previous sibling.</summary>
    PreviousSibling = 2,

    /// <summary>Navigates to the first child.</summary>
    FirstChild = 3,

    /// <summary>Navigates to the last child.</summary>
    LastChild = 4,
}
