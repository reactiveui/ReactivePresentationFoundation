// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Stores fake-call metadata only; it does not stand in for a GPU-render correctness gate.</summary>
internal sealed class TestNativeTarget
{
    /// <summary>Gets or sets the target descriptor.</summary>
    internal NativeViewport Descriptor { get; set; }

    /// <summary>Gets or sets the submitted scene revision.</summary>
    internal ulong SceneRevision { get; set; }

    /// <summary>Gets or sets the submitted camera revision.</summary>
    internal ulong CameraRevision { get; set; }

    /// <summary>Gets or sets the submitted light revision.</summary>
    internal ulong LightRevision { get; set; }
}
