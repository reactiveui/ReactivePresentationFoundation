using System.Runtime.Serialization;
using System.Windows;

namespace ResourceReferenceException.Genuine;

public static class Calls
{
    public static void Run()
    {
        var causeAsKey = new InvalidDataException("key, not cause");
        var error = new ResourceReferenceKeyNotFoundException(null, causeAsKey);
        Require(ReferenceEquals(error.Key, causeAsKey) && error.InnerException is null);
        Require(new ResourceReferenceKeyNotFoundException().Key is null);
        Require(new ResourceReferenceKeyNotFoundException(null, null).Key is null);
        var info = new SerializationInfo(typeof(ResourceReferenceKeyNotFoundException), new FormatterConverter());
        error.GetObjectData(info, default);
        var restored = new Derived(info, default);
        Require(ReferenceEquals(restored.Key, causeAsKey) && restored.Message == error.Message);
        var node = new FrameworkElement();
        var value = new object();
        node.Resources["hit"] = value;
        node.Resources["null"] = null;
        Require(ReferenceEquals(node.FindResource("hit"), value) && ReferenceEquals(node.TryFindResource("hit"), value));
        Require(node.FindResource("null") is null);
        Require(node.TryFindResource("missing") is null);
        var key = new object();
        try { _ = node.FindResource(key); throw new InvalidOperationException("Expected missing resource."); }
        catch (ResourceReferenceKeyNotFoundException caught) { Require(ReferenceEquals(caught.Key, key)); }
        try { _ = node.FindResource(null); throw new InvalidOperationException("Expected null key validation."); }
        catch (ArgumentNullException caught) { Require(caught.ParamName == "resourceKey"); }
    }
    private static void Require(bool value) { if (!value) throw new InvalidOperationException("Unchanged reference-compiled caller failed."); }
    public class Derived(SerializationInfo info, StreamingContext context) : ResourceReferenceKeyNotFoundException(info, context);
}
