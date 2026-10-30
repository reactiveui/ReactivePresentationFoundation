// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>A presented window that records activation, opacity and disposal.</summary>
internal sealed class SplashScreenParitySurface : SplashScreenPresentation.ISurface
{
    /// <summary>The opacities that were set, in order.</summary>
    private readonly List<byte> _opacities = [];

    /// <summary>Gets or sets a value indicating whether activation finds a previous active window.</summary>
    internal bool ActivationSucceeds { get; set; } = true;

    /// <summary>Gets the number of activation attempts.</summary>
    internal int ActivationCount { get; private set; }

    /// <summary>Gets the opacities that were set, in order.</summary>
    internal IReadOnlyList<byte> Opacities => _opacities;

    /// <summary>Gets the number of times the window was disposed.</summary>
    internal int DisposeCount { get; private set; }

    /// <inheritdoc/>
    public bool TryActivate()
    {
        ActivationCount++;
        return ActivationSucceeds;
    }

    /// <inheritdoc/>
    public void SetOpacity(byte alpha) => _opacities.Add(alpha);

    /// <inheritdoc/>
    public void Dispose() => DisposeCount++;
}
