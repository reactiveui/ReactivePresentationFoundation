// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Selects an optional desktop viewport backend without coupling scene objects to a GPU runtime.</summary>
public static class ViewportServices
{
    /// <summary>Stores provider for the retained viewport.</summary>
    private static IViewportFrameProvider? _provider;

    /// <summary>Gets or sets the backend used when a desktop renderer has no explicit provider.</summary>
    public static IViewportFrameProvider? Provider
    {
        get => Volatile.Read(ref _provider);
        set => Volatile.Write(ref _provider, value);
    }

    /// <summary>Changes provider registration only while its current reference is the expected owner.</summary>
    /// <param name="value">The replacement provider, or null to remove registration.</param>
    /// <param name="comparand">The exact expected registered reference, or null to admit an absent default.</param>
    /// <returns>The prior provider reference, whether or not the exchange succeeded.</returns>
    /// <remarks>Registration changes do not transfer frame ownership or dispose either provider.</remarks>
    public static IViewportFrameProvider? CompareExchangeProvider(IViewportFrameProvider? value, IViewportFrameProvider? comparand) =>
        Interlocked.CompareExchange(ref _provider, value, comparand);
}
