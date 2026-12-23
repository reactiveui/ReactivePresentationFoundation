// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Exercises native input source observation without selecting an input source.</summary>
[NotInParallel]
public sealed class MacInputSourceNativeTests
{
    /// <summary>A native notification reads the current TIS source once, and disposal detaches the observer.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SelectionNotificationReadsNativeStateAndDisposalDetaches()
    {
        var observed = await AppKitThread.RunAsync(static () =>
        {
            var calls = 0;
            bool? asciiCapable = null;
            using var observer = new MacInputSourceObserver(value =>
            {
                calls++;
                asciiCapable = value;
            });
            observer.Start();
            observer.Start();
            var beforeNotification = calls;
            var expected = MacTextInputSources.IsCurrentAsciiCapable();
            NSNotificationCenter.DefaultCenter.PostNotificationName(NSTextInputContext.KeyboardSelectionDidChangeNotification, null);
            var afterNotification = calls;
            observer.Dispose();
            observer.Dispose();
            NSNotificationCenter.DefaultCenter.PostNotificationName(NSTextInputContext.KeyboardSelectionDidChangeNotification, null);
            return (beforeNotification, afterNotification, FinalCalls: calls, asciiCapable, expected);
        });

        await Assert.That(observed.beforeNotification).IsEqualTo(0);
        await Assert.That(observed.afterNotification).IsEqualTo(1);
        await Assert.That(observed.FinalCalls).IsEqualTo(1);
        await Assert.That(observed.asciiCapable).IsEqualTo((bool?)observed.expected);
    }
}
