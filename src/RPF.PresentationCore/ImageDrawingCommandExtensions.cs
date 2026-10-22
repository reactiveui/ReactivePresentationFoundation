// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Samples retained image commands for rendering backends.</summary>
public static class ImageDrawingCommandExtensions
{
    /// <summary>Provides image command sampling.</summary>
    /// <param name="command">The retained image command.</param>
    extension(ImageDrawCommand command)
    {
        /// <summary>Gets the destination at the retained animation clock's current time.</summary>
        /// <returns>The current destination rectangle.</returns>
        public Rect GetCurrentRectangle()
        {
            ArgumentNullException.ThrowIfNull(command);
            return command.GetRectangle();
        }
    }
}
