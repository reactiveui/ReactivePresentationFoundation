// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;
using MS.Internal.Ink.GestureRecognition;

namespace RPF.Media.Tests;

/// <summary>Verifies how the engine of the gesture recognizer is selected.</summary>
public sealed class GestureRecognizerEnginesTests
{
    /// <summary>Without a Tablet PC component, which is every system but a Windows system that has it, the engine of the process is the managed recognizer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheProcessEngineIsTheManagedRecognizerWithoutTheComponent()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        await Assert.That(GestureRecognizerEngines.Current).IsSameReferenceAs(GestureRecognizerEngines.Managed);
        using var recognizer = new GestureRecognizer();
        await Assert.That(recognizer.IsRecognizerAvailable).IsTrue();
    }

    /// <summary>A replacement engine is used for new recognizers until it is removed, and an engine without a recognizer makes the recognizer unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AReplacementEngineIsUsedUntilItIsRemoved()
    {
        var process = GestureRecognizerEngines.Current;
        GestureRecognizerEngines.Override = GestureRecognizerEngines.None;
        try
        {
            using var without = new GestureRecognizer();
            await Assert.That(without.IsRecognizerAvailable).IsFalse();
            await Assert.That(GestureRecognizerEngines.Current).IsSameReferenceAs(GestureRecognizerEngines.None);
        }
        finally
        {
            GestureRecognizerEngines.Override = null;
        }

        await Assert.That(GestureRecognizerEngines.Current).IsSameReferenceAs(process);
    }

    /// <summary>The engine without a recognizer creates no context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheEngineWithoutARecognizerCreatesNoContext()
    {
        await Assert.That(GestureRecognizerEngines.None.CreateContext()).IsNull();
        using var context = GestureRecognizerEngines.Managed.CreateContext();
        await Assert.That(context).IsNotNull();
    }
}
