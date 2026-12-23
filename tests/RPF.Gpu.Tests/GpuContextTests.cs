// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Tests;

/// <summary>Renders on a real GPU device and reads the pixels back. Tests skip when the machine has no matching device.</summary>
/// <remarks>Keep device creation, readback and disposal isolated on runners sharing a single adapter.</remarks>
[NotInParallel]
public sealed class GpuContextTests
{
    /// <summary>The surface width and height in pixels.</summary>
    private const int Size = 64;

    /// <summary>The half of the surface that holds the foreground colour.</summary>
    private const int Half = Size / 2;

    /// <summary>The skip message for machines without a GPU.</summary>
    private const string NoGpu = "No GPU device is available on this machine.";

    /// <summary>A GPU-rendered fill reads back with the colour that was drawn.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GpuSurfaceReadsBackTheDrawnColour()
    {
        using var gpu = GpuContextFactory.TryCreate(false);
        if (gpu is null)
        {
            Skip.Test(NoGpu);
        }

        await AssertRendersCorrectly(gpu);
        await Assert.That(gpu.DeviceName).IsNotEmpty();
    }

    /// <summary>A software Vulkan implementation renders the same colours when it is allowed.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SoftwareVulkanRendersWhenAllowed()
    {
        using var gpu = GpuContextFactory.TryCreateVulkan(true);
        if (gpu is null)
        {
            Skip.Test(NoGpu);
        }

        await AssertRendersCorrectly(gpu);
        await Assert.That(gpu.Api).IsEqualTo(GpuApi.Vulkan);
    }

    /// <summary>The Direct3D 12 software adapter renders the same colours on Windows.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task Direct3D12RendersOnWindows()
    {
        using var gpu = GpuContextFactory.TryCreateDirect3D12(true);
        if (gpu is null)
        {
            Skip.Test("Direct3D 12 is not available on this machine.");
        }

        await AssertRendersCorrectly(gpu);
        await Assert.That(gpu.Api).IsEqualTo(GpuApi.Direct3D12);
        await Assert.That(gpu.Context.Backend).IsEqualTo(GRBackend.Direct3D);
    }

    /// <summary>The Metal device renders the same colours on macOS.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MetalRendersOnMacOS()
    {
        using var gpu = GpuContextFactory.TryCreateMetal();
        if (gpu is null)
        {
            Skip.Test("Metal is not available on this machine.");
        }

        await AssertRendersCorrectly(gpu);
        await Assert.That(gpu.Api).IsEqualTo(GpuApi.Metal);
    }

    /// <summary>A disposed context refuses to create surfaces.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DisposedContextRejectsSurfaces()
    {
        var gpu = GpuContextFactory.TryCreate(false);
        if (gpu is null)
        {
            Skip.Test(NoGpu);
        }

        gpu.Dispose();
        gpu.Dispose();

        await Assert.That(() => gpu.CreateSurface(Size, Size)).Throws<ObjectDisposedException>();
    }

    /// <summary>Draws two colours on the GPU, reads the surface back and checks both.</summary>
    /// <param name="gpu">The context to render on.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    private static async Task AssertRendersCorrectly(GpuContext gpu)
    {
        using var surface = gpu.CreateSurface(Size, Size);
        surface.Canvas.Clear(SKColors.Blue);
        using SKPaint paint = new() { Color = SKColors.Red };
        surface.Canvas.DrawRect(SKRect.Create(0, 0, Half, Size), paint);
        gpu.Context.Flush();

        using SKBitmap bitmap = new(new(Size, Size, SKColorType.Bgra8888, SKAlphaType.Premul));
        var read = surface.ReadPixels(bitmap.Info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);

        await Assert.That(read).IsTrue();
        await Assert.That(bitmap.GetPixel(1, Half)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(Size - 1, Half)).IsEqualTo(SKColors.Blue);
    }
}
