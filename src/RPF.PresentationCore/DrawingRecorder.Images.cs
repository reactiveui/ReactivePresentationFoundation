// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

#nullable disable annotations

/// <summary>Records images with live destination clocks.</summary>
public partial class DrawingRecorder
{
    /// <summary>Draws an image with an optional rectangle animation.</summary>
    /// <param name="imageSource">The image source.</param>
    /// <param name="rectangle">The base destination rectangle.</param>
    /// <param name="rectangleAnimations">The optional rectangle clock.</param>
    public override void DrawImage(ImageSource imageSource, Rect rectangle, AnimationClock rectangleAnimations)
    {
        VerifyApiNonstructuralChange();
        if (imageSource is null)
        {
            return;
        }

        if (rectangleAnimations is null)
        {
            DrawImage(imageSource, rectangle);
            return;
        }

        rectangleAnimations.VerifyAccess();
        if (rectangleAnimations.Timeline.TargetPropertyType != typeof(Rect))
        {
            throw new ArgumentException("The animation must produce rectangles.", nameof(rectangleAnimations));
        }

        _commands.Add(new ImageDrawCommand(imageSource, rectangle) { RectangleClock = rectangleAnimations });
    }
}
