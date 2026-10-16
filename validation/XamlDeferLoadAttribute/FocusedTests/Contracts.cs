using System.Reflection;
using System.Windows.Markup;

public sealed class Contracts
{
    [Test]
    public void NamesStayOpaqueAndRetainIdentity()
    {
        foreach (var loader in new[] { "", " ", "System.String", "missing.Type, missing.Assembly", "\0" })
        foreach (var content in new[] { "", " ", "System.String", "missing.Type, missing.Assembly", "\0" })
        {
            var attribute = new XamlDeferLoadAttribute(loader, content);
            Require(ReferenceEquals(loader, attribute.LoaderTypeName) && ReferenceEquals(content, attribute.ContentTypeName));
            Require(attribute.LoaderType is null && attribute.ContentType is null);
        }
    }

    [Test]
    public void TypesRetainIdentityAndSnapshotNamesInOrder()
    {
        foreach (var loader in new[] { typeof(string), typeof(void), typeof(List<>), typeof(int).MakeByRefType(), typeof(Dictionary<string, int>) })
        foreach (var content in new[] { typeof(string), typeof(void), typeof(List<>), typeof(int[]) })
        {
            var attribute = new XamlDeferLoadAttribute(loader, content);
            Require(ReferenceEquals(loader, attribute.LoaderType) && ReferenceEquals(content, attribute.ContentType));
            Require(attribute.LoaderTypeName == loader.AssemblyQualifiedName && attribute.ContentTypeName == content.AssemblyQualifiedName);
        }
        var tracking = new TrackingType();
        var tracked = new XamlDeferLoadAttribute(tracking, tracking);
        Require(tracking.Calls == 2 && tracked.LoaderTypeName == "tracked-1" && tracked.ContentTypeName == "tracked-2");
        Require(tracked.LoaderTypeName == "tracked-1" && tracking.Calls == 2);
        var unnamed = new XamlDeferLoadAttribute(new UnnamedType(), new UnnamedType());
        Require(unnamed.LoaderTypeName is null && unnamed.ContentTypeName is null);
    }

    [Test]
    public void NullArgumentsAndOrdering()
    {
        Throws(() => new XamlDeferLoadAttribute((string)null!, null!), "loaderType");
        Throws(() => new XamlDeferLoadAttribute("", null!), "contentType");
        Throws(() => new XamlDeferLoadAttribute((Type)null!, null!), "loaderType");
        var tracking = new TrackingType();
        Throws(() => new XamlDeferLoadAttribute(tracking, null!), "contentType");
        Require(tracking.Calls == 0);
    }

    private static void Throws(Action action, string parameter)
    {
        try { action(); }
        catch (ArgumentNullException error) { Require(error.ParamName == parameter); return; }
        throw new InvalidOperationException("Expected ArgumentNullException.");
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Contract mismatch.");
    }

    private sealed class TrackingType() : TypeDelegator(typeof(string))
    {
        public int Calls { get; private set; }
        public override string? AssemblyQualifiedName => "tracked-" + ++Calls;
    }

    private sealed class UnnamedType() : TypeDelegator(typeof(string))
    {
        public override string? AssemblyQualifiedName => null;
    }
}
