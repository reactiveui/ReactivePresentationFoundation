// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.InteropServices;

namespace System.Windows.Automation.Text;

/// <summary>Specifies bullet styles for text.</summary>
[ComVisible(true)]
[Guid("814FAC6C-F8DE-4682-AF5F-37C4F720990C")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1154", Justification = "Preserve the genuine WPF declaration order, with Other = -1 last.")]
public enum BulletStyle
{
    /// <summary>No bullet.</summary>
    None = 0,

    /// <summary>A hollow round bullet.</summary>
    HollowRoundBullet = 1,

    /// <summary>A filled round bullet.</summary>
    FilledRoundBullet = 2,

    /// <summary>A hollow square bullet.</summary>
    HollowSquareBullet = 3,

    /// <summary>A filled square bullet.</summary>
    FilledSquareBullet = 4,

    /// <summary>A dash bullet.</summary>
    DashBullet = 5,

    /// <summary>Another bullet style.</summary>
    Other = -1,
}
