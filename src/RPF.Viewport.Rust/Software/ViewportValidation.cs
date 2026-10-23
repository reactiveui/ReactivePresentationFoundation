// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Validates caller-supplied records and arrays before any state changes.</summary>
internal static unsafe class ViewportValidation
{
    /// <summary>The smallest resident byte limit a context may request.</summary>
    internal const ulong MinimumResidentBytes = 4096;

    /// <summary>The largest resident byte limit a context may request.</summary>
    private const ulong MaximumResidentBytes = 16UL * 1024 * 1024 * 1024;

    /// <summary>The largest count of meshes, materials, textures or instances a context may allow.</summary>
    private const uint MaximumResourceCount = 65_536;

    /// <summary>The largest light count a context may allow.</summary>
    private const uint MaximumLights = 256;

    /// <summary>The largest viewport count a context may allow.</summary>
    private const uint MaximumViewports = 32;

    /// <summary>The largest vertex count a mesh limit may allow.</summary>
    private const uint MaximumVertices = 16_000_000;

    /// <summary>The largest index count a mesh limit may allow.</summary>
    private const uint MaximumIndices = 48_000_000;

    /// <summary>The largest texture or viewport dimension a limit may allow.</summary>
    private const uint MaximumDimension = 16_384;

    /// <summary>The largest number of readback slots per viewport.</summary>
    private const uint MaximumSlots = 4;

    /// <summary>The longest wait a call may request in milliseconds.</summary>
    private const uint MaximumWaitMilliseconds = 1000;

    /// <summary>The mask of the backend bits that exist.</summary>
    private const uint BackendBits = 7;

    /// <summary>Checks a record header.</summary>
    /// <typeparam name="T">The record the header belongs to.</typeparam>
    /// <param name="header">The header.</param>
    /// <exception cref="ViewportStatusException">The version or size does not match.</exception>
    internal static void RequireHeader<T>(NativeHeader header)
        where T : unmanaged =>
        ViewportStatusException.Require(header.Version == NativeAbi.Version && header.Size == Unsafe.SizeOf<T>(), ViewportStatus.AbiMismatch);

    /// <summary>Requires every value to be finite and within the scalar limit.</summary>
    /// <param name="values">The values.</param>
    /// <exception cref="ViewportStatusException">A value is out of range.</exception>
    internal static void RequireFinite(params ReadOnlySpan<float> values)
    {
        foreach (var value in values)
        {
            ViewportStatusException.Require(float.IsFinite(value) && Math.Abs((double)value) <= NativeAbi.ScalarLimit, ViewportStatus.InvalidArgument);
        }
    }

    /// <summary>Requires a colour whose channels lie in zero through one.</summary>
    /// <param name="color">The colour.</param>
    /// <param name="opaque">Whether the alpha channel must be exactly one.</param>
    /// <exception cref="ViewportStatusException">A channel is out of range, or alpha is not one when it must be.</exception>
    internal static void RequireColor(NativeColor color, bool opaque)
    {
        foreach (var channel in (ReadOnlySpan<float>)[color.Red, color.Green, color.Blue, color.Alpha])
        {
            ViewportStatusException.Require(float.IsFinite(channel) && channel is >= 0 and <= 1, ViewportStatus.InvalidArgument);
        }

        ViewportStatusException.Require(!opaque || color.Alpha is 1, ViewportStatus.Unsupported);
    }

    /// <summary>Requires a matrix whose elements are finite, bounded and survive narrowing.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <exception cref="ViewportStatusException">An element is out of range.</exception>
    internal static void RequireMatrix(double[] matrix)
    {
        foreach (var value in matrix)
        {
            ViewportStatusException.Require(double.IsFinite(value) && Math.Abs(value) <= NativeAbi.ScalarLimit, ViewportStatus.InvalidArgument);
        }

        ViewportMath.RequireNarrowable(matrix);
    }

    /// <summary>Requires a revision that is newer than the current one.</summary>
    /// <param name="revision">The proposed revision.</param>
    /// <param name="current">The current revision; zero when nothing exists yet.</param>
    /// <exception cref="ViewportStatusException">The revision is zero or not newer.</exception>
    internal static void RequireNewer(ulong revision, ulong current) =>
        ViewportStatusException.Require(revision != 0 && revision > current, ViewportStatus.StaleRevision);

    /// <summary>Checks a context description.</summary>
    /// <param name="description">The description.</param>
    /// <exception cref="ViewportStatusException">The description is invalid.</exception>
    internal static void RequireContext(NativeContext description)
    {
        RequireHeader<NativeContext>(description.Header);
        ViewportStatusException.Require(
            HasValidBackend(description) && HasValidCounts(description) && HasValidDimensions(description),
            ViewportStatus.InvalidArgument);
    }

    /// <summary>Views a caller-owned array after checking its address, alignment, stride and size.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="address">The address of the first element.</param>
    /// <param name="count">The element count.</param>
    /// <param name="stride">The caller's element size, which must equal the contract's.</param>
    /// <param name="alignment">The alignment in bytes that the address must have.</param>
    /// <returns>A view that is valid only while the caller keeps the memory alive.</returns>
    /// <exception cref="ViewportStatusException">The array is malformed.</exception>
    internal static ReadOnlySpan<T> ReadArray<T>(ulong address, uint count, uint stride, uint alignment)
        where T : unmanaged
    {
        ViewportStatusException.Require(stride == (uint)sizeof(T), ViewportStatus.AbiMismatch);
        var bytes = (ulong)count * stride;
        ViewportStatusException.Require(bytes <= int.MaxValue, ViewportStatus.InvalidArgument);
        if (count == 0)
        {
            return default;
        }

        ViewportStatusException.Require(address != 0 && address <= (ulong)nint.MaxValue && address % alignment == 0, ViewportStatus.InvalidArgument);
        return new((void*)(nint)address, checked((int)count));
    }

    /// <summary>Checks the backend selection, reserved fields and resident byte limit.</summary>
    /// <param name="d">The description.</param>
    /// <returns>Whether they are valid.</returns>
    private static bool HasValidBackend(NativeContext d) =>
        d.BackendMask is not 0 and <= BackendBits
        && d.ForceFallbackAdapter <= 1
        && d.Reserved0 == 0
        && d.Reserved1 == 0
        && d.MaxResidentBytes is >= MinimumResidentBytes and <= MaximumResidentBytes;

    /// <summary>Checks the resource count limits.</summary>
    /// <param name="d">The description.</param>
    /// <returns>Whether they are valid.</returns>
    private static bool HasValidCounts(NativeContext d) =>
        IsBetween(d.MaxMeshes, MaximumResourceCount)
        && IsBetween(d.MaxMaterials, MaximumResourceCount)
        && IsBetween(d.MaxTextures, MaximumResourceCount)
        && IsBetween(d.MaxInstances, MaximumResourceCount)
        && IsBetween(d.MaxLights, MaximumLights)
        && IsBetween(d.MaxViewports, MaximumViewports);

    /// <summary>Checks the mesh, texture, viewport and wait limits.</summary>
    /// <param name="d">The description.</param>
    /// <returns>Whether they are valid.</returns>
    private static bool HasValidDimensions(NativeContext d) =>
        IsBetween(d.MaxVerticesPerMesh, MaximumVertices)
        && IsBetween(d.MaxIndicesPerMesh, MaximumIndices)
        && IsBetween(d.MaxTextureDimension, MaximumDimension)
        && IsBetween(d.MaxViewportDimension, MaximumDimension)
        && IsBetween(d.ReadbackSlotsPerViewport, MaximumSlots)
        && d.MaxWaitMilliseconds <= MaximumWaitMilliseconds;

    /// <summary>Checks that a limit is at least one and at most a maximum.</summary>
    /// <param name="value">The limit.</param>
    /// <param name="maximum">The maximum.</param>
    /// <returns>Whether the limit is in range.</returns>
    private static bool IsBetween(uint value, uint maximum) => value is not 0 && value <= maximum;
}
