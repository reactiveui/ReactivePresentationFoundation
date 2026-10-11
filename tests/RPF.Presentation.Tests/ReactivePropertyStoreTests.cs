using RPF.Core;
namespace RPF.Presentation.Tests;
public sealed class ReactivePropertyStoreTests
{
    [Test]
    public async Task ObserveValueDetachesWhenInitialObserverThrows()
    {
        var store = new ReactivePropertyStore();
        var property = new ReactiveProperty<int>("Count", 0);
        var calls = 0;
        var stream = store.ObserveValue(property);
        Exception? error = null;
        try { stream.Subscribe(new Observer<int>(_ => { calls++; throw new InvalidOperationException("observer"); })); }
        catch (InvalidOperationException exception) { error = exception; }
        store.SetValue(property, 1);
        await Assert.That(error).IsNotNull();
        await Assert.That(calls).IsEqualTo(1);
    }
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
