// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ITransformProvider"/> over a native <c>ITransformProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeTransform(UiaNativePattern pattern) : ITransformProvider
{
    /// <summary>The slot of <c>ITransformProvider::Move</c>.</summary>
    private const int MoveSlot = 3;

    /// <summary>The slot of <c>ITransformProvider::Resize</c>.</summary>
    private const int ResizeSlot = 4;

    /// <summary>The slot of <c>ITransformProvider::Rotate</c>.</summary>
    private const int RotateSlot = 5;

    /// <summary>The slot of <c>ITransformProvider::get_CanMove</c>.</summary>
    private const int CanMoveSlot = 6;

    /// <summary>The slot of <c>ITransformProvider::get_CanResize</c>.</summary>
    private const int CanResizeSlot = 7;

    /// <summary>The slot of <c>ITransformProvider::get_CanRotate</c>.</summary>
    private const int CanRotateSlot = 8;

    /// <inheritdoc/>
    public bool CanMove => pattern.GetBool(CanMoveSlot);

    /// <inheritdoc/>
    public bool CanResize => pattern.GetBool(CanResizeSlot);

    /// <inheritdoc/>
    public bool CanRotate => pattern.GetBool(CanRotateSlot);

    /// <inheritdoc/>
    public void Move(double x, double y) => pattern.CallDoubles(MoveSlot, x, y);

    /// <inheritdoc/>
    public void Resize(double width, double height) => pattern.CallDoubles(ResizeSlot, width, height);

    /// <inheritdoc/>
    public void Rotate(double degrees) => pattern.SetDouble(RotateSlot, degrees);
}
