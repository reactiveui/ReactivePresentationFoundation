// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies the orientation of an element.</summary>
[ComVisible(true)]
[Guid("5F8A77B4-E685-48c1-94D0-8BB6AFA43DF9")]
public enum OrientationType
{
    /// <summary>The element has no orientation.</summary>
    None = 0,

    /// <summary>The element has a horizontal orientation.</summary>
    Horizontal = 1,

    /// <summary>The element has a vertical orientation.</summary>
    Vertical = 2,
}
