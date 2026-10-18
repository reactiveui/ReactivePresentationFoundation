// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Printing;

/// <summary>Specifies the TrueTypeFontMode enumeration contract.</summary>
public enum TrueTypeFontMode
{
    /// <summary>The Unknown value.</summary>
    Unknown = 0,

    /// <summary>The Automatic value.</summary>
    Automatic = 1,

    /// <summary>The DownloadAsOutlineFont value.</summary>
    DownloadAsOutlineFont = 2,

    /// <summary>The DownloadAsRasterFont value.</summary>
    DownloadAsRasterFont = 3,

    /// <summary>The DownloadAsNativeTrueTypeFont value.</summary>
    DownloadAsNativeTrueTypeFont = 4,

    /// <summary>The RenderAsBitmap value.</summary>
    RenderAsBitmap = 5,
}
