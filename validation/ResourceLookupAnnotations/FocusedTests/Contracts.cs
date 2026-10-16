using System.Windows;
namespace ResourceLookupAnnotations;
[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void FoundResourceReturnsSameObject()
    {
        var element = new FrameworkElement();
        var value = new object();
        element.Resources["present"] = value;
        Require(ReferenceEquals(Calls.Find(element, "present"), value));
        Require(ReferenceEquals(Calls.Try(element, "present"), value));
    }
    [Test]
    public void MissingResourceKeepsExistingResults()
    {
        var element = new FrameworkElement();
        Require(Calls.Try(element, "absent") is null);
        Throws<KeyNotFoundException>(() => Calls.Find(element, "absent"));
    }
    [Test]
    public void NullKeyKeepsExistingValidation()
    {
        var element = new FrameworkElement();
        Throws<ArgumentNullException>(() => Calls.Find(element, null));
        Throws<ArgumentNullException>(() => Calls.Try(element, null));
        Throws<ArgumentNullException>(() => Calls.LiteralNull(element));
    }
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Resource wrapper contract failed."); }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }
}
