// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies a change in the logical structure of an automation element.</summary>
[ComVisible(true)]
[Guid("e4cfef41-071d-472c-a65c-c14f59ea81eb")]
public enum StructureChangeType
{
    /// <summary>A logical child was added.</summary>
    ChildAdded = 0,

    /// <summary>A logical child was removed.</summary>
    ChildRemoved = 1,

    /// <summary>The logical children were invalidated.</summary>
    ChildrenInvalidated = 2,

    /// <summary>Logical children were added in bulk.</summary>
    ChildrenBulkAdded = 3,

    /// <summary>Logical children were removed in bulk.</summary>
    ChildrenBulkRemoved = 4,

    /// <summary>The order of the children below their parent changed.</summary>
    ChildrenReordered = 5,
}
