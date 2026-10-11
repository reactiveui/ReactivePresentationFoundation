// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies reactive property store tests.</summary>
public sealed class ReactivePropertyStoreTests
{
    /// <summary>Verifies observe value detaches when initial observer throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValueDetachesWhenInitialObserverThrows()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var calls = 0;
        var stream = store.ObserveValue(property);
        Exception? error = null;
        try
        {
            _ = stream.Subscribe(new Observer<int>(_ =>
            {
                calls++;
                throw new InvalidOperationException("observer");
            }));
        }
        catch (InvalidOperationException exception)
        {
            error = exception;
        }

        store.SetValue(property, 1);
        await Assert.That(error).IsNotNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Verifies observe changes dispose on another thread detaches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveChangesDisposeOnAnotherThreadDetaches()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var calls = 0;
        var subscription = store.ObserveChanges(property).Subscribe(new Observer<ReactivePropertyChange<int>>(_ => calls++));
        var thread = new Thread(subscription.Dispose);
        thread.Start();
        thread.Join();
        store.SetValue(property, 1);
        await Assert.That(calls).IsEqualTo(0);
    }
}
