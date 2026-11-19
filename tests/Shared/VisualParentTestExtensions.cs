// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Tests.Common;

/// <summary>Reads the visual parent of a visual through the public WPF API, because <c>Visual.VisualParent</c> is protected.</summary>
public static class VisualParentTestExtensions
{
    /// <summary>Adds the visual parent to every visual outside its derived classes.</summary>
    /// <param name="visual">The visual.</param>
    extension(Visual visual)
    {
        /// <summary>Gets the visual parent through <see cref="VisualTreeHelper.GetParent"/>.</summary>
        public Visual? VisualParent => VisualTreeHelper.GetParent(visual) as Visual;
    }
}
