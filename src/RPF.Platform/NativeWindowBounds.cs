// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Holds the outer bounds of a native window and the size of its client area, in logical screen units.</summary>
/// <param name="Left">The left edge of the outer bounds.</param>
/// <param name="Top">The top edge of the outer bounds.</param>
/// <param name="Width">The outer width.</param>
/// <param name="Height">The outer height.</param>
/// <param name="ClientWidth">The width of the client area.</param>
/// <param name="ClientHeight">The height of the client area.</param>
internal readonly record struct NativeWindowBounds(double Left, double Top, double Width, double Height, double ClientWidth, double ClientHeight);
