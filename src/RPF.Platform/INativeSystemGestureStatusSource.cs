// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Answers the questions of an operating system that asks which system gesture features apply at a position of a window.</summary>
internal interface INativeSystemGestureStatusSource
{
    /// <summary>Finds the features that the element at a position leaves on.</summary>
    /// <param name="position">The position in device-independent units, relative to the top left corner of the client area of the window.</param>
    /// <returns>The features that are on.</returns>
    NativeSystemGestureOptions Query(Point position);
}
