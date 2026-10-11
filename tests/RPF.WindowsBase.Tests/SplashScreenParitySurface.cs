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

    /// <summary>Raised after each activation, opacity change and disposal, so that owner-thread waits end on the event.</summary>
    internal event EventHandler<EventArgs>? Changed;

    /// <summary>Gets or sets a value indicating whether activation finds a previous active window.</summary>
    internal bool ActivationSucceeds { get; set; } = true;

    /// <summary>Gets or sets the action that disposal runs after it has recorded the disposal. A test sets it to throw, which simulates a failing window.</summary>
    internal Action? DisposeBehavior { get; set; }

    /// <summary>Gets the number of activation attempts.</summary>
    internal int ActivationCount { get; private set; }

    /// <summary>Gets the opacities that were set, in order.</summary>
    internal IReadOnlyList<byte> Opacities => _opacities;

    /// <summary>Gets the number of times the window was disposed.</summary>
    internal int DisposeCount { get; private set; }

    /// <summary>Gets the managed thread identifier on which the window was last disposed, or -1 when it was never disposed.</summary>
    internal int DisposeThreadId { get; private set; } = -1;

    /// <inheritdoc/>
    public bool TryActivate()
    {
        ActivationCount++;
        RaiseChanged();
        return ActivationSucceeds;
    }

    /// <inheritdoc/>
    public void SetOpacity(byte alpha)
    {
        _opacities.Add(alpha);
        RaiseChanged();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        DisposeCount++;
        DisposeThreadId = Environment.CurrentManagedThreadId;
        RaiseChanged();
        DisposeBehavior?.Invoke();
    }

    /// <summary>Raises the change event for the owner-thread waits.</summary>
    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
