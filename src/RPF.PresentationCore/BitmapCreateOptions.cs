// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Defines the BitmapCreateOptions media values.</summary>
[Flags]
public enum BitmapCreateOptions
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies PreservePixelFormat.</summary>
    PreservePixelFormat = 1,

    /// <summary>Identifies DelayCreation.</summary>
    DelayCreation = 2,

    /// <summary>Identifies IgnoreColorProfile.</summary>
    IgnoreColorProfile = 4,

    /// <summary>Identifies IgnoreImageCache.</summary>
    IgnoreImageCache = 8,
}
