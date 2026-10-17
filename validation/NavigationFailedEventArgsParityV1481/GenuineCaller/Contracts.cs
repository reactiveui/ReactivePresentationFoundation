using System.Net;
using System.Reflection;
using System.Windows.Navigation;

public static class NavigationFailedReferenceCaller
{
    public static void Verify()
    {
        Shape();
        Payload();
        NullPayload();
        Handled();
        Delegates();
    }

    public static void Shape()
    {
        var type = typeof(NavigationFailedEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Public extensible EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical owner");
        var ctor = Constructor();
        Require(ctor.IsAssembly && type.GetConstructors().Length == 0, "Internal construction only");
        Require(ctor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "uri", "extraData", "navigator", "request", "response", "e" }), "Canonical parameter names");
        foreach (var name in new[] { "Uri", "ExtraData", "Navigator", "WebRequest", "WebResponse", "Exception" })
            Require(type.GetProperty(name)!.SetMethod is null, "Read-only payload " + name);
    }

    public static void Payload()
    {
        var uri = new Uri("relative#fragment", UriKind.Relative);
        var extra = new object();
        var navigator = new object();
        var request = new Request();
        var response = new Response();
        var error = new InvalidOperationException("unthrown error");
        var value = Create(uri, extra, navigator, request, response, error);
        Require(ReferenceEquals(uri, value.Uri) && ReferenceEquals(extra, value.ExtraData) && ReferenceEquals(navigator, value.Navigator), "Object payload identity");
        Require(ReferenceEquals(request, value.WebRequest) && ReferenceEquals(response, value.WebResponse) && ReferenceEquals(error, value.Exception), "Request response exception identity");
        Require(error.StackTrace is null && !value.Handled, "No throw execution; default unhandled");
    }

    public static void NullPayload()
    {
        var value = Create(null, null, null, null, null, null);
        Require(value.Uri is null && value.ExtraData is null && value.Navigator is null && value.WebRequest is null && value.WebResponse is null && value.Exception is null && !value.Handled, "Null payload accepted without validation");
    }

    public static void Handled()
    {
        var first = Create(null, null, null, null, null, null);
        var second = Create(null, null, null, null, null, null);
        first.Handled = true;
        Require(first.Handled && !second.Handled, "Independent handled state");
        first.Handled = true;
        first.Handled = false;
        Require(!first.Handled && !second.Handled, "Handled reversible and idempotent");
    }

    public static void Delegates()
    {
        var sender = new object();
        var value = Create(null, null, null, null, null, null);
        var calls = new List<int>();
        NavigationFailedEventHandler first = (s, e) => { Require(ReferenceEquals(s, sender) && ReferenceEquals(e, value), "Delegate identity"); calls.Add(1); e.Handled = true; };
        NavigationFailedEventHandler second = (s, e) => { Require(e.Handled, "Multicast observes mutation"); calls.Add(2); e.Handled = false; };
        var combined = first + second;
        combined(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2 }) && !value.Handled, "Delegate ordering and state");
        combined -= second;
        combined!(sender, value);
        Require(calls.SequenceEqual(new[] { 1, 2, 1 }) && value.Handled, "Delegate removal");
        NavigationFailedEventHandler nullablePayload = (s, e) => Require(s is null && e is null, "Delegate forwards null arguments");
        nullablePayload(null!, null!);
    }

    private static ConstructorInfo Constructor() => typeof(NavigationFailedEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
        new[] { typeof(Uri), typeof(object), typeof(object), typeof(WebRequest), typeof(WebResponse), typeof(Exception) }, null)!;
    private static NavigationFailedEventArgs Create(Uri? uri, object? extraData, object? navigator, WebRequest? request, WebResponse? response, Exception? error) =>
        (NavigationFailedEventArgs)Constructor().Invoke(new object?[] { uri, extraData, navigator, request, response, error });
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class Request : WebRequest
    {
#pragma warning disable SYSLIB0014 // WPF exposes WebRequest; this inert subclass never creates or sends requests.
        internal Request() { }
#pragma warning restore SYSLIB0014
    }
    private sealed class Response : WebResponse { }
}
