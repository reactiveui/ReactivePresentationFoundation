// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises the WPF dispatcher on the current thread after Native AOT publication.</summary>
public sealed class DispatcherSmokeTests
{
    /// <summary>The value the delegate returns on the owning dispatcher.</summary>
    private const int InvokedValue = 42;

    /// <summary>Checks that synchronous invocation returns the delegate result on the owning dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentDispatcherInvokeReturnsDelegateResult()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        await Assert.That(dispatcher.Thread).IsEqualTo(Thread.CurrentThread);
        await Assert.That(Dispatcher.FromThread(Thread.CurrentThread)).IsEqualTo(dispatcher);

        var value = dispatcher.Invoke(static () => InvokedValue);
        await Assert.That(value).IsEqualTo(InvokedValue);
    }
}
