// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Samples.LayoutControlLab;

/// <summary>Exposes actual scene geometry and canonical callbacks to the headless and dashboard examples.</summary>
public interface IContentLayoutProbe
{
    /// <summary>Gets the actual control presented by this scene.</summary>
    Control Element { get; }

    /// <summary>Gets or sets the scene's requested content size.</summary>
    Size Extent { get; set; }

    /// <summary>Gets whether the canonical hooks call their inherited base implementation.</summary>
    bool ForwardToBase { get; }

    /// <summary>Gets actual canonical measurement entries.</summary>
    int MeasureCalls { get; }

    /// <summary>Gets actual canonical arrangement entries.</summary>
    int ArrangeCalls { get; }
}
