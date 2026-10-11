// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Provides RPF recording conveniences outside the WPF drawing contract.</summary>
public static class DrawingContextExtensions
{
    /// <summary>Provides recorder convenience operations.</summary>
    /// <param name="context">The drawing context.</param>
    extension(DrawingContext context)
    {
        /// <summary>Records an attached visual.</summary>
        /// <param name="visual">The visual.</param>
        public void DrawVisual(Visual visual)
        {
            ArgumentNullException.ThrowIfNull(context);
            context.RecordVisual(visual);
        }

        /// <summary>Pushes a rectangular clip.</summary>
        /// <param name="rectangle">The clip rectangle.</param>
        public void PushClip(Rect rectangle)
        {
            ArgumentNullException.ThrowIfNull(context);
            context.RecordClip(rectangle);
        }

        /// <summary>Records presentation-specific text.</summary>
        /// <param name="text">The text.</param>
        /// <param name="foreground">The foreground brush.</param>
        /// <param name="fontSize">The font size.</param>
        /// <param name="origin">The origin.</param>
        public void DrawText(string text, Brush foreground, double fontSize, Point origin)
        {
            ArgumentNullException.ThrowIfNull(context);
            context.RecordText(text, foreground, fontSize, origin);
        }
    }
}
