// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Specifies how much a control should scroll.</summary>
[ComVisible(true)]
[Guid("bd52d3c7-f990-4c52-9ae3-5c377e9eb772")]
public enum ScrollAmount
{
    /// <summary>Scroll backward by a large amount, typically the visible window.</summary>
    LargeDecrement = 0,

    /// <summary>Scroll backward by a small amount, typically one line or step.</summary>
    SmallDecrement = 1,

    /// <summary>Do not scroll in the specified direction.</summary>
    NoAmount = 2,

    /// <summary>Scroll forward by a large amount, typically the visible window.</summary>
    LargeIncrement = 3,

    /// <summary>Scroll forward by a small amount, typically one line or step.</summary>
    SmallIncrement = 4,
}
