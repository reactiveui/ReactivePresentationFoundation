namespace RPF.Presentation.Tests;
public sealed class UIElementTests
{
    [Test]
    public async Task ObserveClickBubblesAndDetachesWithoutRemovingOrdinaryEvents()
    {
        var parent = new Grid();
        var button = new Button();
        parent.Children.Add(button);
        var ordinary = 0;
        button.Click += (_, _) => ordinary++;
        var clicks = new List<RoutedEventArgs>();
        var bubbled = new List<RoutedEventArgs>();
        var subscription = button.ObserveClick().Subscribe(new Observer<RoutedEventArgs>(clicks.Add));
        var parentSubscription = parent.ObserveEvent(Button.ClickEvent).Subscribe(new Observer<RoutedEventArgs>(bubbled.Add));
        var args = new RoutedEventArgs(Button.ClickEvent);
        button.RaiseEvent(args);
        subscription.Dispose();
        button.RaiseEvent(new(Button.ClickEvent));
        parentSubscription.Dispose();
        await Assert.That(ordinary).IsEqualTo(2);
        await Assert.That(clicks.Count).IsEqualTo(1);
        await Assert.That(bubbled.Count).IsEqualTo(2);
        await Assert.That(args.Source).IsEqualTo(button);
    }
    [Test]
    public async Task ObserveEventDisposeOnAnotherThreadStopsBeforeDispatcherDetach()
    {
        var button = new Button();
        var count = 0;
        var subscription = button.ObserveClick().Subscribe(new Observer<RoutedEventArgs>(_ => count++));
        var thread = new Thread(subscription.Dispose);
        thread.Start();
        thread.Join();
        button.RaiseEvent(new(Button.ClickEvent));
        button.Dispatcher.Pump();
        button.RaiseEvent(new(Button.ClickEvent));
        await Assert.That(count).IsEqualTo(0);
    }
}

