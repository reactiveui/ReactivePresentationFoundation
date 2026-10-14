// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust.Tests;

/// <summary>Owns a small unmanaged test allocation until the actor executes its release.</summary>
/// <param name="image">The image.</param>
internal sealed class TestNativeFrame(NativeImage image)
{
    /// <summary>Gets immutable test image metadata.</summary>
    internal NativeImage Image { get; } = image;
}
