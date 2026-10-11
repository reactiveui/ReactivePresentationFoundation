// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs.
using System.Windows.Media;
using MS.Internal.Media;

namespace System.Windows;

/// <summary>Pushes the rendering hint attached properties of an element into its visual.</summary>
public partial class UIElement
{
    /// <summary>Overrides the attached rendering hint metadata so that changes reach the visual.</summary>
    private static void RegisterRenderHintMetadata()
    {
        RenderOptions.EdgeModeProperty.OverrideMetadata(typeof(UIElement), new UIPropertyMetadata(EdgeMode.Unspecified, static (owner, _) => ((UIElement)owner).PushEdgeMode()));
        RenderOptions.BitmapScalingModeProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(BitmapScalingMode.Unspecified, static (owner, _) => ((UIElement)owner).PushBitmapScalingMode()));
        RenderOptions.ClearTypeHintProperty.OverrideMetadata(typeof(UIElement), new UIPropertyMetadata(ClearTypeHint.Auto, static (owner, _) => ((UIElement)owner).PushClearTypeHint()));
        TextOptionsInternal.TextHintingModeProperty.OverrideMetadata(
            typeof(UIElement),
            new UIPropertyMetadata(TextHintingMode.Auto, static (owner, _) => ((UIElement)owner).PushTextHintingMode()));
    }

    /// <summary>Publishes the edge mode to the visual.</summary>
    private void PushEdgeMode() => VisualEdgeMode = RenderOptions.GetEdgeMode(this);

    /// <summary>Publishes the bitmap scaling mode to the visual.</summary>
    private void PushBitmapScalingMode() => VisualBitmapScalingMode = RenderOptions.GetBitmapScalingMode(this);

    /// <summary>Publishes the ClearType hint to the visual.</summary>
    private void PushClearTypeHint() => VisualClearTypeHint = RenderOptions.GetClearTypeHint(this);

    /// <summary>Publishes the text hinting mode to the visual.</summary>
    private void PushTextHintingMode() => VisualTextHintingMode = (TextHintingMode)GetValue(TextOptionsInternal.TextHintingModeProperty)!;

    /// <summary>Publishes the cache mode to the visual.</summary>
    private void PushCacheMode() => VisualCacheMode = CacheMode;
}
