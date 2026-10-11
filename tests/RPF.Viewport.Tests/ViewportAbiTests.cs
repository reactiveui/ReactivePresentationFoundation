// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport.Tests;

/// <summary>Checks exact frozen ABI layouts and row-vector precision without loading native libraries.</summary>
public sealed class ViewportAbiTests
{
    /// <summary>Defines camera matrix offset for the retained viewport.</summary>
    private const long CameraMatrixOffset = 24;

    /// <summary>Defines instance matrix offset for the retained viewport.</summary>
    private const long InstanceMatrixOffset = 48;

    /// <summary>Defines image pointer offset for the retained viewport.</summary>
    private const long ImagePointerOffset = 48;

    /// <summary>Defines the brush offset after the unchanged version-one material layer.</summary>
    private const long ExtendedBrushOffset = 64;

    /// <summary>Defines expected matrix bytes for the retained viewport.</summary>
    private const int ExpectedMatrixBytes = 128;

    /// <summary>Defines scale x for the retained viewport.</summary>
    private const double ScaleX = 2;

    /// <summary>Defines scale y for the retained viewport.</summary>
    private const double ScaleY = 3;

    /// <summary>Defines scale z for the retained viewport.</summary>
    private const double ScaleZ = 4;

    /// <summary>Defines translation x for the retained viewport.</summary>
    private const double TranslationX = 5;

    /// <summary>Defines translation y for the retained viewport.</summary>
    private const double TranslationY = 7;

    /// <summary>Defines translation z for the retained viewport.</summary>
    private const double TranslationZ = 11;

    /// <summary>Defines point light kind for the retained viewport.</summary>
    private const uint PointLightKind = 2;

    /// <summary>Checks all exact record sizes and alignment-sensitive fields.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RecordSizesAndOffsetsMatchNativeHeader()
    {
        NativeAbi.ValidateLayouts();
        await Assert.That(Marshal.OffsetOf<NativeCamera>("_view").ToInt64()).IsEqualTo(CameraMatrixOffset);
        await Assert.That(Marshal.OffsetOf<NativeInstance>("_world").ToInt64()).IsEqualTo(InstanceMatrixOffset);
        await Assert.That(Marshal.OffsetOf<NativeImage>("_pixels").ToInt64()).IsEqualTo(ImagePointerOffset);
        await Assert.That(Marshal.OffsetOf<NativeMaterialLayerExtended>("<Brush>k__BackingField").ToInt64()).IsEqualTo(ExtendedBrushOffset);
        await Assert.That(Unsafe.SizeOf<NativeMatrix>()).IsEqualTo(ExpectedMatrixBytes);
    }

    /// <summary>Checks asymmetric translation and nonuniform scale are neither transposed nor narrowed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatrixPacketPreservesDoubleRowOrder()
    {
        var matrix = new Matrix3D(ScaleX, 0, 0, 0, 0, ScaleY, 0, 0, 0, 0, ScaleZ, 0, TranslationX, TranslationY, TranslationZ, 1);
        var packet = ViewportPackets.Matrix(matrix);
        await Assert.That(packet.M11).IsEqualTo(ScaleX);
        await Assert.That(packet.M22).IsEqualTo(ScaleY);
        await Assert.That(packet.M33).IsEqualTo(ScaleZ);
        await Assert.That(packet.OffsetX).IsEqualTo(TranslationX);
        await Assert.That(packet.OffsetY).IsEqualTo(TranslationY);
        await Assert.That(packet.OffsetZ).IsEqualTo(TranslationZ);
        await Assert.That(packet.M14).IsEqualTo(0.0);
    }

    /// <summary>Checks ordinary default unlimited point-light range uses native zero without rejecting infinity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InfinitePointLightRangeMapsToUnlimitedNativeRange()
    {
        var light = new ViewportLight(
            PointLightKind,
            new(1, 1, 1, 1),
            new(0, 0, 1),
            default,
            double.PositiveInfinity,
            1,
            0,
            0,
            0,
            0);
        var packet = ViewportPackets.Light(light);
        await Assert.That(packet.Range).IsEqualTo(0.0F);
        await Assert.That(packet.ConstantAttenuation).IsEqualTo(1.0F);
        await Assert.That(packet.Kind).IsEqualTo(PointLightKind);
    }

    /// <summary>Checks provider construction and diagnostics do not create a native actor or load a device.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructionAndDiagnosticsAreLazy()
    {
        var calls = 0;
        await using var provider = new SoftwareViewportProvider(() =>
        {
            _ = Interlocked.Increment(ref calls);
            return new Software.SoftwareViewportApi();
        });
        var threads = provider.ActiveNativeClientThreads;
        var generation = provider.Statistics.DeviceGeneration;
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(threads).IsEqualTo(0);
        await Assert.That(generation).IsEqualTo(0UL);
    }
}
