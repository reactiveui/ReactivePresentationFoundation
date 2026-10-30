// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>Specifies how the data of a compound file stream is compressed.</summary>
public enum CompressionOption
{
    /// <summary>The stream is compressed with the normal level.</summary>
    Normal = 0,

    /// <summary>The stream is compressed with the maximum level.</summary>
    Maximum = 1,

    /// <summary>The stream is compressed with the fast level.</summary>
    Fast = 2,

    /// <summary>The stream is compressed with the super-fast level.</summary>
    SuperFast = 3,

    /// <summary>The stream is stored without compression.</summary>
    NotCompressed = -1,
}
