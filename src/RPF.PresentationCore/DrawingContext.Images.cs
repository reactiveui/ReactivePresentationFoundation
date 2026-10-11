// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides animated image drawing operations.</summary>
public abstract partial class DrawingContext
{
    /// <summary>Draws an image with an optional rectangle animation.</summary>
    /// <param name="imageSource">The image source.</param>
    /// <param name="rectangle">The base destination rectangle.</param>
    /// <param name="rectangleAnimations">The optional rectangle clock.</param>
    public abstract void DrawImage(ImageSource imageSource, Rect rectangle, AnimationClock rectangleAnimations);
}
