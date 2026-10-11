// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Printing;

/// <summary>Specifies Print Schema's standard duplexing option.</summary>
public enum Duplexing
{
    /// <summary>Duplexing setting is unknown.</summary>
    Unknown = 0,

    /// <summary>One sided printing.</summary>
    OneSided = 1,

    /// <summary>Two sided printing such that the page is flipped parallel to the MediaSizeWidth direction.</summary>
    TwoSidedShortEdge = 2,

    /// <summary>Two sided printing such that the page is flipped parallel to the MediaSizeHeight direction.</summary>
    TwoSidedLongEdge = 3,
}
