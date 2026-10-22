// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace MS.Internal.Media;

/// <summary>Shares the core hinting property with framework text options.</summary>
internal static class TextOptionsInternal
{
    /// <summary>Identifies the non-inherited text hinting property.</summary>
    internal static readonly DependencyProperty TextHintingModeProperty = DependencyProperty.RegisterAttached(
        nameof(TextHintingMode),
        typeof(TextHintingMode),
        typeof(TextOptionsInternal),
        new UIPropertyMetadata(TextHintingMode.Auto),
        static value => value is TextHintingMode.Auto or TextHintingMode.Fixed or TextHintingMode.Animated);
}
