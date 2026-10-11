// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies the expand or collapse state of an element.</summary>
[ComVisible(true)]
[Guid("76d12d7e-b227-4417-9ce2-42642ffa896a")]
public enum ExpandCollapseState
{
    /// <summary>The element is collapsed.</summary>
    Collapsed = 0,

    /// <summary>The element is expanded.</summary>
    Expanded = 1,

    /// <summary>The element is partially expanded.</summary>
    PartiallyExpanded = 2,

    /// <summary>The element is a leaf node.</summary>
    LeafNode = 3,
}
