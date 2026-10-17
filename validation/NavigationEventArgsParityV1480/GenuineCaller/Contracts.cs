using System.Net;
using System.Reflection;
using System.Windows.Navigation;

public static class NavigationEventArgsReferenceCaller
{
    public static void Verify()
    {
        Shape();
        RawStorage();
        NullStorage();
        Delegates();
    }

    public static void Shape()
    {
        var type = typeof(NavigationEventArgs);
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical owner");
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Public unsealed EventArgs");
        Require(type.GetConstructors().Length == 0, "No public construction");
        var constructor = Constructor();
        Require(constructor.IsAssembly, "Internal constructor");
        Require(string.Join(",", constructor.GetParameters().Select(p => p.Name)) == "uri,content,extraData,response,Navigator,isNavigationInitiator", "Canonical constructor names");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(properties.Length == 6 && properties.All(p => p.CanRead && !p.CanWrite), "Six read-only properties");
        Require(type.Assembly.GetType("System.Windows.Navigation.NavigationEventHandler") is null, "No invented NavigationEventHandler");
    }

    public static void RawStorage()
    {
        foreach (var uri in new[] { new Uri("relative.xaml", UriKind.Relative), new Uri("https://example.invalid/page") })
        foreach (var initiator in new[] { false, true })
        {
            var content = new object();
            var extra = new object();
            var navigator = new object();
            using var response = new FakeResponse();
            var value = Create(uri, content, extra, response, navigator, initiator);
            Require(ReferenceEquals(uri, value.Uri), "URI identity");
            Require(ReferenceEquals(content, value.Content), "Content and URI coexist unchanged");
            Require(ReferenceEquals(extra, value.ExtraData), "Extra data identity");
            Require(ReferenceEquals(response, value.WebResponse), "Response identity without I/O");
            Require(ReferenceEquals(navigator, value.Navigator), "Navigator identity");
            Require(value.IsNavigationInitiator == initiator, "Initiator value");
        }
    }

    public static void NullStorage()
    {
        foreach (var initiator in new[] { false, true })
        {
            var value = Create(null, null, null, null, null, initiator);
            Require(value.Uri is null && value.Content is null && value.ExtraData is null && value.WebResponse is null && value.Navigator is null, "Null inputs preserved");
            Require(value.IsNavigationInitiator == initiator, "Null payload initiator");
        }
    }

    public static void Delegates()
    {
        var value = Create(null, new object(), null, null, new object(), true);
        var sender = new object();
        var calls = 0;
        void Handler(object actualSender, NavigationEventArgs e)
        {
            Require(ReferenceEquals(sender, actualSender) && ReferenceEquals(value, e), "Delegate payload identity");
            calls++;
        }
        NavigatedEventHandler navigated = Handler;
        LoadCompletedEventHandler completed = Handler;
        NavigationStoppedEventHandler stopped = Handler;
        navigated(sender, value);
        completed(sender, value);
        stopped(sender, value);
        Require(calls == 3, "Three distinct delegate contracts");
        foreach (var type in new[] { typeof(NavigatedEventHandler), typeof(LoadCompletedEventHandler), typeof(NavigationStoppedEventHandler) })
        {
            Require(type.Assembly == typeof(NavigationEventArgs).Assembly && type.BaseType == typeof(MulticastDelegate), "Delegate owner and base");
            Require(string.Join(",", type.GetMethod("Invoke")!.GetParameters().Select(p => p.Name)) == "sender,e", "Canonical delegate parameter names");
        }
    }

    private static ConstructorInfo Constructor() => typeof(NavigationEventArgs).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Uri), typeof(object), typeof(object), typeof(WebResponse), typeof(object), typeof(bool) }, null)!;
    private static NavigationEventArgs Create(Uri? uri, object? content, object? extra, WebResponse? response, object? navigator, bool initiator) => (NavigationEventArgs)Constructor().Invoke(new object?[] { uri, content, extra, response, navigator, initiator });
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class FakeResponse : WebResponse { }
}
