// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>The depth buffer and image slots of one viewport size, shared by the viewport and the frames still using them.</summary>
internal sealed class RenderTargets
{
    /// <summary>The bytes per pixel of both the image and the depth buffer.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The slots frames render into.</summary>
    private readonly FrameSlot[] _slots;

    /// <summary>The budget charge for the depth buffer and slots.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>The number of owners: the viewport and every frame that has not been released.</summary>
    private int _references = 1;

    /// <summary>Initializes a new instance of the <see cref="RenderTargets"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="slotCount">The number of image slots.</param>
    /// <param name="charge">The budget charge.</param>
    private RenderTargets(int width, int height, int slotCount, BudgetCharge charge)
    {
        Width = width;
        Height = height;
        Depth = new float[checked(width * height)];
        _slots = new FrameSlot[slotCount];
        for (var i = 0; i < slotCount; i++)
        {
            _slots[i] = new(checked(width * height * BytesPerPixel));
        }

        _charge = charge;
    }

    /// <summary>Gets the width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Gets the depth buffer, one float per pixel.</summary>
    internal float[] Depth { get; }

    /// <summary>Allocates targets and charges their memory.</summary>
    /// <param name="budget">The budget to charge.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="slotCount">The number of image slots.</param>
    /// <returns>The targets, owned once by the caller.</returns>
    /// <exception cref="ViewportStatusException">The memory exceeds the budget.</exception>
    internal static RenderTargets Create(ViewportBudget budget, int width, int height, int slotCount)
    {
        var pixelBytes = (ulong)width * (ulong)height * BytesPerPixel;
        var charge = budget.Reserve(pixelBytes * (ulong)(slotCount + 1));
        return new(width, height, slotCount, charge);
    }

    /// <summary>Adds an owner.</summary>
    internal void Retain() => _references++;

    /// <summary>Removes an owner and frees the budget when the last one leaves.</summary>
    internal void Release()
    {
        _references--;
        if (_references != 0)
        {
            return;
        }

        _charge.Dispose();
    }

    /// <summary>Claims an idle slot.</summary>
    /// <returns>The slot, now marked busy.</returns>
    /// <exception cref="ViewportStatusException">Every slot is in use.</exception>
    internal FrameSlot Claim()
    {
        foreach (var slot in _slots)
        {
            if (!slot.Busy)
            {
                slot.Busy = true;
                return slot;
            }
        }

        throw new ViewportStatusException(ViewportStatus.Busy);
    }
}
