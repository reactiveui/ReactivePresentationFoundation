// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Identifies the kind of layer paint an effect produces.</summary>
internal enum SkiaEffectKind
{
    /// <summary>A Gaussian blur.</summary>
    GaussianBlur,

    /// <summary>A box blur.</summary>
    BoxBlur,

    /// <summary>A drop shadow.</summary>
    DropShadow,
}
