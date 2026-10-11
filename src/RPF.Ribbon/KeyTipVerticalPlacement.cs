// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
namespace System.Windows.Controls;

/// <summary>Specifies the vertical alignment of a key tip relative to its target.</summary>
public enum KeyTipVerticalPlacement
{
    /// <summary>Aligns the key tip top with the target top.</summary>
    KeyTipTopAtTargetTop = 0,

    /// <summary>Aligns the key tip top with the target center.</summary>
    KeyTipTopAtTargetCenter = 1,

    /// <summary>Aligns the key tip top with the target bottom.</summary>
    KeyTipTopAtTargetBottom = 2,

    /// <summary>Aligns the key tip center with the target top.</summary>
    KeyTipCenterAtTargetTop = 3,

    /// <summary>Aligns the key tip center with the target center.</summary>
    KeyTipCenterAtTargetCenter = 4,

    /// <summary>Aligns the key tip center with the target bottom.</summary>
    KeyTipCenterAtTargetBottom = 5,

    /// <summary>Aligns the key tip bottom with the target top.</summary>
    KeyTipBottomAtTargetTop = 6,

    /// <summary>Aligns the key tip bottom with the target center.</summary>
    KeyTipBottomAtTargetCenter = 7,

    /// <summary>Aligns the key tip bottom with the target bottom.</summary>
    KeyTipBottomAtTargetBottom = 8,
}
