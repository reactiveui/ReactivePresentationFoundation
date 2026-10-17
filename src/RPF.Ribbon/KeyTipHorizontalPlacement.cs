// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
namespace System.Windows.Controls;

/// <summary>Specifies the horizontal placement of a key tip relative to its target.</summary>
public enum KeyTipHorizontalPlacement
{
    /// <summary>Aligns the key tip left edge with the target left edge.</summary>
    KeyTipLeftAtTargetLeft = 0,
    /// <summary>Aligns the key tip left edge with the target center.</summary>
    KeyTipLeftAtTargetCenter = 1,
    /// <summary>Aligns the key tip left edge with the target right edge.</summary>
    KeyTipLeftAtTargetRight = 2,
    /// <summary>Aligns the key tip center with the target left edge.</summary>
    KeyTipCenterAtTargetLeft = 3,
    /// <summary>Aligns the key tip center with the target center.</summary>
    KeyTipCenterAtTargetCenter = 4,
    /// <summary>Aligns the key tip center with the target right edge.</summary>
    KeyTipCenterAtTargetRight = 5,
    /// <summary>Aligns the key tip right edge with the target left edge.</summary>
    KeyTipRightAtTargetLeft = 6,
    /// <summary>Aligns the key tip right edge with the target center.</summary>
    KeyTipRightAtTargetCenter = 7,
    /// <summary>Aligns the key tip right edge with the target right edge.</summary>
    KeyTipRightAtTargetRight = 8,
}
