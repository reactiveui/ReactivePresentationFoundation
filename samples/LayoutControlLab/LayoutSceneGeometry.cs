// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Samples.LayoutControlLab;

/// <summary>Defines the shared scene's input sizes and independently expected sample coordinates.</summary>
internal static class LayoutSceneGeometry
{
    /// <summary>The initial requested width.</summary>
    internal const int SmallWidth = 20;

    /// <summary>The initial requested height.</summary>
    internal const int SmallHeight = 10;

    /// <summary>The resized requested width.</summary>
    internal const int LargeWidth = 30;

    /// <summary>The resized requested height.</summary>
    internal const int LargeHeight = 18;

    /// <summary>The allocated layout width.</summary>
    internal const int SlotWidth = 60;

    /// <summary>The allocated layout height.</summary>
    internal const int SlotHeight = 40;

    /// <summary>The layout slot's left edge.</summary>
    internal const int SlotX = 2;

    /// <summary>The layout slot's top edge.</summary>
    internal const int SlotY = 4;

    /// <summary>The output image width.</summary>
    internal const int SurfaceWidth = 64;

    /// <summary>The output image height.</summary>
    internal const int SurfaceHeight = 48;

    /// <summary>The initial centered content's left edge.</summary>
    internal const int SmallX = 22;

    /// <summary>The initial centered content's top edge.</summary>
    internal const int SmallY = 19;

    /// <summary>The resized centered content's left edge.</summary>
    internal const int LargeX = 17;

    /// <summary>The resized centered content's top edge.</summary>
    internal const int LargeY = 15;

    /// <summary>The sample inside both red rectangles.</summary>
    internal const int RedInsideX = 23;

    /// <summary>The red rectangle sample's vertical coordinate.</summary>
    internal const int RedSampleY = 20;

    /// <summary>The sample admitted only by the resized rectangle.</summary>
    internal const int ExpandedX = 43;

    /// <summary>The sample beyond both red rectangles.</summary>
    internal const int OutsideX = 48;

    /// <summary>The white background sample coordinate.</summary>
    internal const int BackgroundSample = 5;

    /// <summary>The sample inside the blue template child.</summary>
    internal const int TemplateInsideX = 3;

    /// <summary>The actual owner remeasurement count after first template attachment.</summary>
    internal const int TemplateMeasureCalls = 2;

    /// <summary>The number of requests after resizing.</summary>
    internal const int ResizedCalls = 2;

    /// <summary>The PNG encoder's quality argument.</summary>
    internal const int PngQuality = 100;
}
