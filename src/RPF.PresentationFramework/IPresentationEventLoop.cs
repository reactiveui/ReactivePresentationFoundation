// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Lets a desktop host factory wait for native input and managed dispatcher work together.</summary>
public interface IPresentationEventLoop
{
    /// <summary>Gets whether the current platform supports an interruptible native wait.</summary>
    bool SupportsEventWait { get; }

    /// <summary>Waits for work on the presentation thread.</summary>
    /// <param name="timeoutMilliseconds">The maximum wait, or minus one for no deadline.</param>
    void WaitForPresentationWork(int timeoutMilliseconds);

    /// <summary>Interrupts the current or next wait.</summary>
    /// <remarks>Must be thread-safe and must not dispatch application callbacks or throw. Multiple signals may coalesce.</remarks>
    void SignalPresentationWork();
}
