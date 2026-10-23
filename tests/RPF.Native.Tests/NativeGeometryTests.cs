// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Native.Tests;

/// <summary>NativeGeometryTests verifies native rendering behavior.</summary>
public sealed class NativeGeometryTests
{
    /// <summary>The Left test constant.</summary>
    private const double Left = -5;

    /// <summary>The Top test constant.</summary>
    private const double Top = -7;

    /// <summary>The Width test constant.</summary>
    private const double Width = 10;

    /// <summary>The Height test constant.</summary>
    private const double Height = 20;

    /// <summary>The Right test constant.</summary>
    private const double Right = 5;

    /// <summary>The Bottom test constant.</summary>
    private const double Bottom = 13;

    /// <summary>The ArgumentCount test constant.</summary>
    private const int ArgumentCount = 6;

    /// <summary>The SampleCount test constant.</summary>
    private const int SampleCount = 20_000;

    /// <summary>The RandomSeed test constant.</summary>
    private const ulong RandomSeed = 0x525046;

    /// <summary>The FirstShift test constant.</summary>
    private const int FirstShift = 13;

    /// <summary>The SecondShift test constant.</summary>
    private const int SecondShift = 7;

    /// <summary>The ThirdShift test constant.</summary>
    private const int ThirdShift = 17;

    /// <summary>The original Rust rectangle ABI signature.</summary>
    /// <param name="x">Rectangle left.</param>
    /// <param name="y">Rectangle top.</param>
    /// <param name="width">Rectangle width.</param>
    /// <param name="height">Rectangle height.</param>
    /// <param name="px">Point horizontal coordinate.</param>
    /// <param name="py">Point vertical coordinate.</param>
    /// <returns>The native containment status.</returns>
    [System.Runtime.InteropServices.UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private delegate int RectContains(double x, double y, double width, double height, double px, double py);

    /// <summary>Checks the loaded ABI and advertised geometry-only capability.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReportsGeometryOnly()
    {
        await Assert.That(NativeGeometry.AbiVersion).IsEqualTo(1U);
        await Assert.That(NativeGeometry.Capabilities).IsEqualTo(1U);
        await Assert.That(ManagedAbiVersion()).IsEqualTo(1U);
        await Assert.That(ManagedCapabilities()).IsEqualTo(1U);
    }

    /// <summary>Checks rectangle edge, empty rectangle, and invalid point behavior.</summary>
    /// <param name = "width">Rectangle width.</param>
    /// <param name = "height">Rectangle height.</param>
    /// <param name = "px">Point horizontal coordinate.</param>
    /// <param name = "py">Point vertical coordinate.</param>
    /// <param name = "expected">Expected native status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(10D, 10D, 0D, 0D, 1)]
    [Arguments(10D, 10D, 9D, 9D, 1)]
    [Arguments(10D, 10D, 10D, 0D, 0)]
    [Arguments(10D, 10D, 0D, 10D, 0)]
    [Arguments(10D, 10D, -1D, 0D, 0)]
    [Arguments(0D, 10D, 0D, 0D, 0)]
    [Arguments(-1D, 10D, 0D, 0D, -1)]
    [Arguments(10D, -1D, 0D, 0D, -1)]
    [Arguments(10D, 10D, double.NaN, 0D, -1)]
    [Arguments(10D, 10D, 0D, double.PositiveInfinity, -1)]
    public async Task ContainsHonorsGeometry(double width, double height, double px, double py, int expected) =>
        await Assert.That(Contains(0, 0, width, height, px, py)).IsEqualTo(expected);

    /// <summary>Rejects overflowing rectangle bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectsOverflowingBounds() => await Assert.That(Contains(double.MaxValue, 0, double.MaxValue, 1, 0, 0)).IsEqualTo(-1);

    /// <summary>Rejects nonfinite values in every ABI argument position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainsRejectsEveryNonfiniteArgument()
    {
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            for (var position = 0; position < ArgumentCount; position++)
            {
                var arguments = new[] { 0D, 0D, 10D, 10D, 1D, 1D };
                arguments[position] = value;
                await Assert.That(Contains(arguments[0], arguments[1], arguments[2], arguments[3], arguments[4], arguments[5])).IsEqualTo(-1);
            }
        }
    }

    /// <summary>Preserves half-open bounds, degenerates, signed zeros, and subnormal extents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainsHonorsFloatingPointBoundaries()
    {
        await Assert.That(Contains(Left, Top, Width, Height, Left, Top)).IsEqualTo(1);
        await Assert.That(Contains(Left, Top, Width, Height, Math.BitDecrement(Right), Math.BitDecrement(Bottom))).IsEqualTo(1);
        await Assert.That(Contains(Left, Top, Width, Height, Right, 0)).IsEqualTo(0);
        await Assert.That(Contains(Left, Top, Width, Height, 0, Bottom)).IsEqualTo(0);
        await Assert.That(Contains(Left, Top, Width, Height, Math.BitDecrement(Left), Top)).IsEqualTo(0);
        await Assert.That(Contains(Left, Top, Width, Height, Left, Math.BitDecrement(Top))).IsEqualTo(0);
        await Assert.That(Contains(0, 0, Width, 0, 0, 0)).IsEqualTo(0);
        await Assert.That(Contains(-0D, -0D, -0D, -0D, 0, 0)).IsEqualTo(0);
        await Assert.That(Contains(-0D, -0D, 1, 1, -0D, -0D)).IsEqualTo(1);
        await Assert.That(Contains(0, 0, double.Epsilon, double.Epsilon, 0, 0)).IsEqualTo(1);
        await Assert.That(Contains(0, 0, double.Epsilon, double.Epsilon, double.Epsilon, 0)).IsEqualTo(0);
        await Assert.That(Contains(double.MaxValue, 0, 1, 1, double.MaxValue, 0)).IsEqualTo(0);
        await Assert.That(Contains(0, double.MaxValue, 1, double.MaxValue, 0, 0)).IsEqualTo(-1);
        await Assert.That(Contains(0, 0, -double.Epsilon, 1, 0, 0)).IsEqualTo(-1);
    }

    /// <summary>Compares raw IEEE-754 inputs with the separately built original Rust ABI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainsMatchesRustOracle()
    {
        var path = Environment.GetEnvironmentVariable("RPF_RUST_GEOMETRY_ORACLE");
        if (string.IsNullOrEmpty(path))
        {
            Skip.Test("Set RPF_RUST_GEOMETRY_ORACLE to the original Rust shared library for differential ABI validation.");
        }

        var handle = System.Runtime.InteropServices.NativeLibrary.Load(path);
        try
        {
            var contains = System.Runtime.InteropServices.Marshal.GetDelegateForFunctionPointer<RectContains>(System.Runtime.InteropServices.NativeLibrary.GetExport(handle, "rpf_rect_contains"));
            await Assert.That(ReadOracleMetadata(handle, "rpf_abi_version")).IsEqualTo(NativeGeometry.AbiVersion);
            await Assert.That(ReadOracleMetadata(handle, "rpf_capabilities")).IsEqualTo(NativeGeometry.Capabilities);
            for (var coordinate = -SampleCount; coordinate < SampleCount; coordinate++)
            {
                var point = coordinate / Width;
                await Assert.That(Contains(Left, Top, Width, Height, point, point)).IsEqualTo(contains(Left, Top, Width, Height, point, point));
            }

            var state = RandomSeed;
            var arguments = new double[ArgumentCount];
            for (var iteration = 0; iteration < SampleCount; iteration++)
            {
                for (var position = 0; position < arguments.Length; position++)
                {
                    state ^= state << FirstShift;
                    state ^= state >> SecondShift;
                    state ^= state << ThirdShift;
                    arguments[position] = BitConverter.Int64BitsToDouble(unchecked((long)state));
                }

                await Assert.That(Contains(arguments[0], arguments[1], arguments[2], arguments[3], arguments[4], arguments[5]))
                    .IsEqualTo(contains(arguments[0], arguments[1], arguments[2], arguments[3], arguments[4], arguments[5]));
            }
        }
        finally
        {
            System.Runtime.InteropServices.NativeLibrary.Free(handle);
        }
    }

    /// <summary>Calls a metadata export from the original Rust shared library.</summary>
    /// <param name="handle">The original library handle.</param>
    /// <param name="name">The ABI export name.</param>
    /// <returns>The metadata value.</returns>
    private static unsafe uint ReadOracleMetadata(nint handle, string name) => ((delegate* unmanaged[Cdecl]<uint>)System.Runtime.InteropServices.NativeLibrary.GetExport(handle, name))();

    /// <summary>Calls the instrumented source counterpart through its unmanaged ABI.</summary>
    /// <returns>The ABI version.</returns>
    private static unsafe uint ManagedAbiVersion() => ((delegate* unmanaged[Cdecl]<uint>)&NativeExports.AbiVersion)();

    /// <summary>Calls the instrumented capability export.</summary>
    /// <returns>The capabilities.</returns>
    private static unsafe uint ManagedCapabilities() => ((delegate* unmanaged[Cdecl]<uint>)&NativeExports.Capabilities)();

    /// <summary>Checks real native calls against the instrumented source counterpart.</summary>
    /// <param name="x">Rectangle left.</param>
    /// <param name="y">Rectangle top.</param>
    /// <param name="width">Rectangle width.</param>
    /// <param name="height">Rectangle height.</param>
    /// <param name="px">Point horizontal coordinate.</param>
    /// <param name="py">Point vertical coordinate.</param>
    /// <returns>The native containment status.</returns>
    private static unsafe int Contains(double x, double y, double width, double height, double px, double py)
    {
        var native = NativeGeometry.Contains(x, y, width, height, px, py);
        var managed = ((delegate* unmanaged[Cdecl]<double, double, double, double, double, double, int>)&NativeExports.RectContains)(x, y, width, height, px, py);
        return native == managed ? native : int.MinValue;
    }
}
