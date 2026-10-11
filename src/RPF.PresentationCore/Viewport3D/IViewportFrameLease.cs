// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Retains a bounded, top-row-first BGRA8888 premultiplied sRGB viewport image until independent disposal.</summary>
/// <remarks>
/// As with WPF's Pbgra32 3D output, additive lighting can produce color channels greater than alpha,
/// including nonzero color with zero alpha. Consumers must preserve those values for source-over composition.
/// </remarks>
public interface IViewportFrameLease : IDisposable
{
    /// <summary>Gets the immutable frame identity used to cache copied image data.</summary>
    object CacheIdentity { get; }

    /// <summary>Gets the positive pixel width.</summary>
    int PixelWidth { get; }

    /// <summary>Gets the positive pixel height.</summary>
    int PixelHeight { get; }

    /// <summary>Gets the immutable row stride in bytes.</summary>
    int RowBytes { get; }

    /// <summary>Gets the total readable byte length.</summary>
    long ByteLength { get; }

    /// <summary>Gets the BGRA premultiplied pixels, valid until this lease is disposed.</summary>
    IntPtr PixelAddress { get; }

    /// <summary>Gets the independent native frame sequence.</summary>
    ulong Sequence { get; }

    /// <summary>Acquires an independent lease without changing pixel identity.</summary>
    /// <returns>An independently disposable lease for the same immutable pixels.</returns>
    IViewportFrameLease Retain();
}
