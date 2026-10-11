// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>A screen in logical units.</summary>
/// <param name="X">The left edge in the global space.</param>
/// <param name="Y">The top edge in the global space.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal readonly record struct NativeScreen(double X, double Y, double Width, double Height);
