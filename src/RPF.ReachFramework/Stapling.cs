// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Printing;

/// <summary>Specifies the Stapling enumeration contract.</summary>
public enum Stapling
{
    /// <summary>The Unknown value.</summary>
    Unknown = 0,

    /// <summary>The SaddleStitch value.</summary>
    SaddleStitch = 1,

    /// <summary>The StapleBottomLeft value.</summary>
    StapleBottomLeft = 2,

    /// <summary>The StapleBottomRight value.</summary>
    StapleBottomRight = 3,

    /// <summary>The StapleDualLeft value.</summary>
    StapleDualLeft = 4,

    /// <summary>The StapleDualRight value.</summary>
    StapleDualRight = 5,

    /// <summary>The StapleDualTop value.</summary>
    StapleDualTop = 6,

    /// <summary>The StapleDualBottom value.</summary>
    StapleDualBottom = 7,

    /// <summary>The StapleTopLeft value.</summary>
    StapleTopLeft = 8,

    /// <summary>The StapleTopRight value.</summary>
    StapleTopRight = 9,

    /// <summary>The None value.</summary>
    None = 10,
}
