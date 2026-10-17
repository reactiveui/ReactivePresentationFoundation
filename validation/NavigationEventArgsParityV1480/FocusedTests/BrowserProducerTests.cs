using System.Reflection;
using System.Windows.Controls;
using System.Windows.Navigation;

public sealed class BrowserProducerTests
{
    [Test]
    public void ProducersPreservePayloadAndHandleMissingSubscribers()
    {
        using var browser = new WebBrowser();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var navigated = typeof(WebBrowser).GetMethod("RaiseNavigated", flags)!;
        var completed = typeof(WebBrowser).GetMethod("RaiseLoadCompleted", flags)!;
        var uri = new Uri("https://example.test/navigation");
        navigated.Invoke(browser, new object?[] { uri });
        completed.Invoke(browser, new object?[] { null });
        var navigatedCalls = 0;
        var completedCalls = 0;
        Uri? expected = uri;
        NavigationEventArgs? previous = null;
        void Check(object sender, NavigationEventArgs args)
        {
            Require(ReferenceEquals(sender, browser) && ReferenceEquals(args.Navigator, browser), "Browser sender and navigator");
            Require(ReferenceEquals(args.Uri, expected), "URI retained, including null");
            Require(args.Content is null && args.ExtraData is null && args.WebResponse is null, "Unavailable payload remains null");
            Require(args.IsNavigationInitiator, "Browser initiates navigation");
            Require(!ReferenceEquals(previous, args), "Each notification receives fresh event data");
            previous = args;
        }
        NavigatedEventHandler onNavigated = (sender, args) => { Check(sender, args); navigatedCalls++; };
        LoadCompletedEventHandler onCompleted = (sender, args) => { Check(sender, args); completedCalls++; };
        browser.Navigated += onNavigated;
        browser.LoadCompleted += onCompleted;
        navigated.Invoke(browser, new object?[] { uri });
        completed.Invoke(browser, new object?[] { uri });
        expected = null;
        navigated.Invoke(browser, new object?[] { null });
        completed.Invoke(browser, new object?[] { null });
        browser.Navigated -= onNavigated;
        browser.LoadCompleted -= onCompleted;
        navigated.Invoke(browser, new object?[] { uri });
        completed.Invoke(browser, new object?[] { uri });
        Require(navigatedCalls == 2 && completedCalls == 2, "Only subscribed handlers are invoked");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
