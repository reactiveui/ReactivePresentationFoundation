using System.Reflection;
using System.Windows.Navigation;

public static class NavigationProgressEventArgsReferenceCaller
{
    public static void Verify()
    {
        Shape();
        SignedCounts();
        UriIdentity();
        NavigatorIdentity();
        DelegateBehavior();
    }

    public static void Shape()
    {
        var type = typeof(NavigationProgressEventArgs);
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(EventArgs), "Public extensible EventArgs");
        Require(type.Assembly.GetName().Name == "PresentationFramework", "Physical PresentationFramework owner");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Require(constructors.Length == 1 && constructors[0].IsAssembly, "Only internal constructor");
        var parameters = constructors[0].GetParameters();
        Require(parameters.Select(p => p.Name).SequenceEqual(new[] { "uri", "bytesRead", "maxBytes", "Navigator" }), "Canonical constructor parameter names");
        Require(parameters.Select(p => p.ParameterType).SequenceEqual(new[] { typeof(Uri), typeof(long), typeof(long), typeof(object) }), "Canonical constructor types");
        foreach (var pair in new[] { ("Uri", typeof(Uri)), ("BytesRead", typeof(long)), ("MaxBytes", typeof(long)), ("Navigator", typeof(object)) })
        {
            var property = type.GetProperty(pair.Item1)!;
            Require(property.PropertyType == pair.Item2 && property.GetMethod!.IsPublic && !property.GetMethod.IsVirtual && property.SetMethod is null, "Read-only property " + pair.Item1);
        }
    }

    public static void SignedCounts()
    {
        long[] values = [long.MinValue, long.MinValue + 1, -4294967296L, -1, 0, 1, 4294967296L, long.MaxValue - 1, long.MaxValue];
        foreach (var read in values)
        {
            foreach (var maximum in values)
            {
                var args = Create(null, read, maximum, null);
                Require(args.BytesRead == read, "Read count retains all signed bits independently");
                Require(args.MaxBytes == maximum, "Maximum retains all signed bits independently");
                Require(args.Uri is null && args.Navigator is null, "Null references preserved");
            }
        }
    }

    public static void UriIdentity()
    {
        Uri?[] uris = [null, new Uri("../relative/page.xaml?x=1#fragment", UriKind.Relative), new Uri("https://example.test/path?q=1#fragment")];
        foreach (var uri in uris)
        {
            var args = Create(uri, 17, -23, new object());
            Require(ReferenceEquals(uri, args.Uri), "Original URI identity and null retained");
            Require(args.BytesRead == 17 && args.MaxBytes == -23, "URI does not change counts");
        }
    }

    public static void NavigatorIdentity()
    {
        object?[] navigators = [null, new object(), "navigator", new List<int> { 1 }];
        foreach (var navigator in navigators)
        {
            var first = Create(null, 0, 0, navigator);
            var second = Create(null, 0, 0, navigator);
            Require(ReferenceEquals(first.Navigator, navigator), "Navigator identity preserved");
            Require(!ReferenceEquals(first, second) && !first.Equals(second), "Independent event args retain reference equality");
        }
    }

    public static void DelegateBehavior()
    {
        var sender = new object();
        var args = Create(new Uri("relative", UriKind.Relative), long.MinValue, long.MaxValue, sender);
        var calls = new List<int>();
        NavigationProgressEventHandler first = (s, e) => { Require(ReferenceEquals(s, sender) && ReferenceEquals(e, args), "Delegate forwards identity"); calls.Add(1); };
        NavigationProgressEventHandler second = (s, e) => { Require(ReferenceEquals(s, sender) && ReferenceEquals(e, args), "Second forwards identity"); calls.Add(2); };
        var combined = first + second;
        combined(sender, args);
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast invocation order");
        calls.Clear();
        combined -= first;
        combined!(sender, args);
        Require(calls.SequenceEqual(new[] { 2 }), "Delegate removal");
        NavigationProgressEventHandler nulls = (s, e) => Require(s is null && e is null, "Null delegate arguments pass through");
        nulls(null!, null!);
        var failure = new InvalidOperationException("sentinel");
        NavigationProgressEventHandler throws = (_, _) => throw failure;
        try { throws(sender, args); throw new Exception("Exception not propagated"); }
        catch (InvalidOperationException actual) { Require(ReferenceEquals(failure, actual), "Original exception identity"); }
        Require(typeof(NavigationProgressEventHandler).Assembly == typeof(NavigationProgressEventArgs).Assembly, "Delegate assembly owner");
    }

    private static NavigationProgressEventArgs Create(Uri? uri, long read, long maximum, object? navigator) =>
        (NavigationProgressEventArgs)typeof(NavigationProgressEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(Uri), typeof(long), typeof(long), typeof(object)], null)!.Invoke([uri, read, maximum, navigator]);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
