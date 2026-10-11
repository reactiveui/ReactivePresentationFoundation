// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Releases the real native runtime on its owner thread before the test process exits.</summary>
public static class ServoEngineLifecycle
{
    /// <summary>Stops Servo's worker threads after the real-engine fixtures finish.</summary>
    /// <returns>The queued owner-thread cleanup operation.</returns>
    [After(HookType.Assembly)]
    public static Task ShutdownRuntime() => ServoEngineThread.InvokeAsync(static () =>
    {
        ServoBrowserSession.ShutdownCurrentThreadRuntime();
        return true;
    });
}
