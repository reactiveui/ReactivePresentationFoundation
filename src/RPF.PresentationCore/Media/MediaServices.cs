// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Supplies the optional desktop media provider registered by platform integration.</summary>
public static class MediaServices
{
    /// <summary>The optional provider selected for subsequently created players.</summary>
    private static IMediaProvider? _provider;

    /// <summary>The last positive globally allocated source identity.</summary>
    private static long _sourceGeneration;

    /// <summary>Gets or sets the provider used by subsequently created players.</summary>
    /// <remarks>Replacing registration does not change existing session ownership.</remarks>
    public static IMediaProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set => Volatile.Write(ref _provider, value);
    }

    /// <summary>Changes provider registration only while its current reference is the expected owner.</summary>
    /// <param name="value">The replacement provider, or null to remove registration.</param>
    /// <param name="comparand">The exact expected registered reference, or null to admit an absent default.</param>
    /// <returns>The prior provider reference, whether or not the exchange succeeded.</returns>
    /// <remarks>Registration changes do not transfer ownership of admitted sessions or dispose either provider.</remarks>
    public static IMediaProvider? CompareExchangeProvider(IMediaProvider? value, IMediaProvider? comparand) =>
        Interlocked.CompareExchange(ref _provider, value, comparand);

    /// <summary>Allocates a positive globally monotonic source identity without wrapping on exhaustion.</summary>
    /// <returns>A never-reused source identity.</returns>
    internal static ulong AllocateSourceGeneration() => AllocateSourceGeneration(ref _sourceGeneration);

    /// <summary>Runs the same monotonic allocator algorithm over an isolated counter for deterministic exhaustion tests.</summary>
    /// <param name="sourceGeneration">The positive monotonic identity counter.</param>
    /// <returns>The next identity, without modifying the counter if arithmetic would overflow.</returns>
    internal static ulong AllocateSourceGeneration(ref long sourceGeneration)
    {
        while (true)
        {
            var current = Volatile.Read(ref sourceGeneration);
            var next = checked(current + 1);
            if (Interlocked.CompareExchange(ref sourceGeneration, next, current) == current)
            {
                return checked((ulong)next);
            }
        }
    }
}
