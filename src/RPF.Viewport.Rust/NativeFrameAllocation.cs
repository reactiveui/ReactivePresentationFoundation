// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Rust;

/// <summary>Shares immutable native pixels among independently disposable frame wrappers.</summary>
/// <param name="handle">The handle.</param>
/// <param name="image">The image.</param>
internal sealed class NativeFrameAllocation(NativeFrameHandle handle, NativeImage image) : IDisposable
{
    /// <summary>Gets the synchronized reference-count gate.</summary>
    internal object Gate { get; } = new();

    /// <summary>Gets the thread-affine safe frame owner.</summary>
    internal NativeFrameHandle Handle { get; } = handle;

    /// <summary>Gets immutable native image metadata.</summary>
    internal NativeImage Image { get; } = image;

    /// <summary>Gets or sets the independent wrapper reference count.</summary>
    internal int References { get; set; } = 1;

    /// <inheritdoc/>
    public void Dispose()
    {
        Handle.Dispose();
    }
}
