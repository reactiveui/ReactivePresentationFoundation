// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Animation;

/// <summary>Identifies how a key frame's time is specified.</summary>
[SuppressMessage(
    "Design",
    "SST2313",
    Justification = "Canonical WPF metadata specifies Byte enum storage.")]
public enum KeyTimeType : byte
{
    /// <summary>Divides the available time equally between adjacent key frames.</summary>
    Uniform = 0,

    /// <summary>Specifies a fraction of the animation's duration.</summary>
    Percent = 1,

    /// <summary>Specifies an elapsed interval relative to the animation's beginning.</summary>
    TimeSpan = 2,

    /// <summary>Divides the available time in proportion to adjacent key frame lengths.</summary>
    Paced = 3,
}
