// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies how a grid track is sized.</summary>
public enum GridUnitType
{
    /// <summary>Sizes the track to its content.</summary>
    Auto,
    /// <summary>Uses a fixed device-independent length.</summary>
    Pixel,
    /// <summary>Shares the remaining available length proportionally.</summary>
    Star,
}
