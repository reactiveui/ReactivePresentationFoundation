// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>A presenter that records each presentation and creates a recording surface for it.</summary>
internal sealed class SplashScreenParityPresenter : SplashScreenPresentation.IPresenter
{
    /// <summary>The surfaces that were presented, in order.</summary>
    private readonly List<SplashScreenParitySurface> _surfaces = [];

    /// <summary>Gets or sets the exception that the next presentation throws, or null to present normally.</summary>
    internal Exception? FailureToThrow { get; set; }

    /// <summary>Gets or sets a value indicating whether presentations return null instead of a surface.</summary>
    internal bool ReturnsNullSurface { get; set; }

    /// <summary>Gets the number of presentation attempts.</summary>
    internal int PresentCount { get; private set; }

    /// <summary>Gets the image bytes of the most recent presentation attempt.</summary>
    internal byte[] LastImage { get; private set; } = [];

    /// <summary>Gets a value indicating whether the most recent presentation requested a topmost window.</summary>
    internal bool LastTopMost { get; private set; }

    /// <summary>Gets the assembly that the most recent presentation named.</summary>
    internal Assembly? LastAssembly { get; private set; }

    /// <summary>Gets the surfaces that were presented successfully, in order.</summary>
    internal IReadOnlyList<SplashScreenParitySurface> Surfaces => _surfaces;

    /// <inheritdoc/>
    public SplashScreenPresentation.ISurface? Present(ReadOnlySpan<byte> encodedImage, Assembly resourceAssembly, bool topMost)
    {
        PresentCount++;
        LastImage = encodedImage.ToArray();
        LastTopMost = topMost;
        LastAssembly = resourceAssembly;
        if (FailureToThrow is not null)
        {
            throw FailureToThrow;
        }

        if (ReturnsNullSurface)
        {
            return null;
        }

        var surface = new SplashScreenParitySurface();
        _surfaces.Add(surface);
        return surface;
    }
}
