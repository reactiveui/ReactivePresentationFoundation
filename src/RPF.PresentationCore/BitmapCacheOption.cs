// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Specifies bitmap cache behavior. All supported modes snapshot data during initialization.</summary>
public enum BitmapCacheOption
{
    /// <summary>Snapshots image data.</summary>
    Default = 0,
    /// <summary>Snapshots image data.</summary>
    OnDemand = Default,
    /// <summary>Loads image data during initialization.</summary>
    OnLoad = 1,
    /// <summary>Snapshots image data without retaining the input stream.</summary>
    None = 2,
}
