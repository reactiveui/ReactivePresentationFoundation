namespace RPF.Native.Tests;

/// <summary>Verifies the compiled Rust C ABI through source-generated interop.</summary>
public sealed class NativeGeometryTests
{
    /// <summary>Checks the loaded ABI and advertised geometry-only capability.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReportsGeometryOnly()
    {
        await Assert.That(NativeGeometry.AbiVersion).IsEqualTo(1u);
        await Assert.That(NativeGeometry.Capabilities).IsEqualTo(1u);
    }

    /// <summary>Checks rectangle edge, empty rectangle, and invalid point behavior.</summary>
    /// <param name="width">Rectangle width.</param>
    /// <param name="height">Rectangle height.</param>
    /// <param name="px">Point horizontal coordinate.</param>
    /// <param name="py">Point vertical coordinate.</param>
    /// <param name="expected">Expected native status.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(10d, 10d, 0d, 0d, 1)]
    [Arguments(10d, 10d, 9d, 9d, 1)]
    [Arguments(10d, 10d, 10d, 0d, 0)]
    [Arguments(10d, 10d, 0d, 10d, 0)]
    [Arguments(10d, 10d, -1d, 0d, 0)]
    [Arguments(0d, 10d, 0d, 0d, 0)]
    [Arguments(-1d, 10d, 0d, 0d, -1)]
    [Arguments(10d, -1d, 0d, 0d, -1)]
    [Arguments(10d, 10d, double.NaN, 0d, -1)]
    [Arguments(10d, 10d, 0d, double.PositiveInfinity, -1)]
    public async Task ContainsHonorsGeometry(double width, double height, double px, double py, int expected) =>
        await Assert.That(NativeGeometry.Contains(0, 0, width, height, px, py)).IsEqualTo(expected);

    /// <summary>Rejects overflowing rectangle bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RejectsOverflowingBounds() =>
        await Assert.That(NativeGeometry.Contains(double.MaxValue, 0, double.MaxValue, 1, 0, 0)).IsEqualTo(-1);
}
