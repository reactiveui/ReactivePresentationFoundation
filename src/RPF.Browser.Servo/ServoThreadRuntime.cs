// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Completes all Servo runtimes belonging to one native owner thread.</summary>
internal sealed class ServoThreadRuntime : RPF.Presentation.IBrowserRuntimeLifetime
{
    /// <summary>The creating thread.</summary>
    private readonly int _ownerThread = Environment.CurrentManagedThreadId;

    /// <summary>Tracks completed final runtime shutdown.</summary>
    private bool _shutdown;

    /// <inheritdoc/>
    public object Identity => typeof(ServoThreadRuntime);

    /// <inheritdoc/>
    public void Shutdown()
    {
        if (Environment.CurrentManagedThreadId != _ownerThread)
        {
            throw new InvalidOperationException("Servo runtime shutdown requires its creating thread.");
        }

        if (_shutdown)
        {
            return;
        }

        ServoBrowserSession.ShutdownCurrentThreadRuntime();
        _shutdown = true;
    }
}
