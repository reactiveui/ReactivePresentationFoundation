using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

public static class FceNameServiceCalls
{
    public static int Control()
    {
        var target = new Paragraph();
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(target, scope);
        scope.RegisterName("value", expected);
        return target.Dispatcher.CheckAccess() && ReferenceEquals(scope.FindName("value"), expected) ? 31 : 0;
    }

    public static int BaseAndDerivedEntryPoints()
    {
        FrameworkContentElement target = new Paragraph();
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(target, scope);
        target.RegisterName(name: "value", scopedElement: expected);
        var found = target.FindName(name: "value");
        target.UnregisterName(name: "value");
        var derived = new CustomContent();
        NameScope.SetNameScope(derived, scope);
        derived.RegisterName(name: "derived", scopedElement: expected);
        return ReferenceEquals(found, expected) && target.FindName("value") is null && ReferenceEquals(derived.Resolve("derived"), expected) ? 31 : 0;
    }

    public static int LogicalHostScope()
    {
        var paragraph = new Paragraph();
        var host = new ContentControl { Content = paragraph };
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(host, scope);
        paragraph.RegisterName("value", expected);
        var found = paragraph.FindName("value");
        paragraph.UnregisterName("value");
        return ReferenceEquals(found, expected) && scope.FindName("value") is null ? 31 : 0;
    }

    public static int DocumentReparentAndDetachedLookup()
    {
        var leaf = new Span(new Run("content"));
        var paragraph = new Paragraph(leaf);
        var first = new FlowDocument(paragraph);
        var second = new FlowDocument();
        var firstScope = new NameScope();
        var secondScope = new NameScope();
        var firstValue = new object();
        var secondValue = new object();
        NameScope.SetNameScope(first, firstScope);
        NameScope.SetNameScope(second, secondScope);
        firstScope.RegisterName("value", firstValue);
        secondScope.RegisterName("value", secondValue);
        var before = leaf.FindName("value");
        first.Blocks.Remove(paragraph);
        var detached = leaf.FindName("value");
        second.Blocks.Add(paragraph);
        var after = leaf.FindName("value");
        return ReferenceEquals(before, firstValue) && detached is null && ReferenceEquals(after, secondValue) ? 31 : 0;
    }

    public static int AuthoritativeNearestMiss()
    {
        var leaf = new Span();
        var paragraph = new Paragraph(leaf);
        var host = new ContentControl { Content = paragraph };
        var outer = new NameScope();
        var inner = new NameScope();
        var outerValue = new object();
        var innerValue = new object();
        NameScope.SetNameScope(host, outer);
        NameScope.SetNameScope(paragraph, inner);
        outer.RegisterName("value", outerValue);
        var missed = leaf.FindName("value") is null;
        leaf.RegisterName("value", innerValue);
        var found = leaf.FindName("value");
        leaf.UnregisterName("value");
        return missed && ReferenceEquals(found, innerValue) && inner.FindName("value") is null && ReferenceEquals(outer.FindName("value"), outerValue) ? 31 : 0;
    }

    public static int NullableForwarding()
    {
        var target = new Paragraph();
        var scope = new NameScope();
        var expected = new object();
        NameScope.SetNameScope(target, scope);
        ForwardRegister(target, "value", expected);
        var found = ForwardFind(target, "value");
        ForwardUnregister(target, "value");
        return ReferenceEquals(found, expected) && target.FindName("value") is null ? 31 : 0;
    }

    public static object ForwardFind(FrameworkContentElement target, string? name) => target.FindName(name: name);

    public static void ForwardRegister(FrameworkContentElement target, string? name, object? value) => target.RegisterName(name: name, scopedElement: value);

    public static void ForwardUnregister(FrameworkContentElement target, string? name) => target.UnregisterName(name: name);

    private sealed class CustomContent : FrameworkContentElement
    {
        public object Resolve(string? name) => FindName(name: name);
    }
}
