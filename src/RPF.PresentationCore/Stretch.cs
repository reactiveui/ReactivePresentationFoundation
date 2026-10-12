// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Controls how an image fills its available space.</summary>
public enum Stretch
{
    /// <summary>Uses the natural size.</summary>
    None,
    /// <summary>Fills the available size.</summary>
    Fill,
    /// <summary>Preserves aspect ratio inside the available size.</summary>
    Uniform,
    /// <summary>Preserves aspect ratio while filling the available size.</summary>
    UniformToFill,
}
