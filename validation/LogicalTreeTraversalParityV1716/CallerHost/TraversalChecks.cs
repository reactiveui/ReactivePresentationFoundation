using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using C = LogicalTreeReferenceCaller;

internal static class TraversalChecks
{
    private static IEnumerator Iterator() { yield return new object(); }

    internal static void Verify()
    {
        static void Check(bool ok) { if (!ok) throw new InvalidOperationException("Traversal contract failed"); }
        static void Throws<T>(Action action, string? parameter = null) where T : Exception
        {
            try { action(); } catch (T error) { if (parameter is not null && (error as ArgumentException)?.ParamName != parameter) throw; return; }
            throw new InvalidOperationException("Expected " + typeof(T));
        }
        static object?[] Read(IEnumerable source) { var items = new List<object?>(); foreach (var value in source) items.Add(value); return items.ToArray(); }
        Throws<ArgumentNullException>(() => C.Parent(null!), "current");
        Throws<ArgumentNullException>(() => C.Children(null!), "current");
        Throws<ArgumentNullException>(() => C.ChildrenFE(null!), "current");
        Throws<ArgumentNullException>(() => C.ChildrenFCE(null!), "current");
        Throws<ArgumentNullException>(() => C.Find(null!, null!), "logicalTreeNode");
        Throws<ArgumentNullException>(() => C.Find(new DependencyObject(), null!), "elementName");
        Throws<ArgumentException>(() => C.Find(new DependencyObject(), ""), "elementName");
        Check(C.Find(new DependencyObject(), " ") is null);
        Check(C.Parent(new DependencyObject()) is null);
        var empty = C.Children(new DependencyObject());
        Check(ReferenceEquals(empty, C.Children(new DependencyObject())));
        var emptyCursor = empty.GetEnumerator();
        Check(!emptyCursor.MoveNext()); emptyCursor.Reset();
        Throws<InvalidOperationException>(() => _ = emptyCursor.Current);
        Check(C.Parent(new FrameworkElement()) is null && C.Parent(new FrameworkContentElement()) is null);
        Check(Read(C.ChildrenFE(new FrameworkElement())).Length == 0);
        Check(Read(C.ChildrenFCE(new C.BaseContent())).Length == 0 && new C.BaseContent().BaseChildren() is null);
        Check(C.Find(new FrameworkElement(), "absent") is null && C.Find(new FrameworkContentElement(), "absent") is null);
        var explicitName = new C.ExplicitNameContent { Name = "publicName" };
        Check(((IFrameworkInputElement)explicitName).Name == "interfaceName");
        Check(ReferenceEquals(C.Find(explicitName, "interfaceName"), explicitName));
        Check(C.Find(explicitName, "publicName") is null);
        var data = new object(); var leaf = new C.Element { Name = "target" };
        var cursor = new C.Cursor([data, null, leaf]);
        var root = new C.Element { Iterator = cursor };
        var enumerable = C.ChildrenFE(root);
        Check(root.Reads == 1 && cursor.Resets == 0 && cursor.Disposals == 0);
        Check(ReferenceEquals(enumerable.GetEnumerator(), cursor));
        Check(cursor.MoveNext() && ReferenceEquals(cursor.Current, data));
        Check(ReferenceEquals(enumerable.GetEnumerator(), cursor) && cursor.MoveNext() && cursor.Current is null);
        Check(ReferenceEquals(C.Find(root, "target"), leaf) && cursor.Resets == 1 && cursor.Disposals == 0);
        Check(ReferenceEquals(C.Children(root).GetEnumerator(), cursor));
        var disposalCursor = new C.Cursor([data]);
        Check(ReferenceEquals(Read(C.ChildrenFE(new C.Element { Iterator = disposalCursor }))[0], data));
        Check(disposalCursor.Disposals == 1 && disposalCursor.Resets == 0);
        var unsupportedReset = Iterator();
        Throws<NotSupportedException>(() => C.Find(new C.Element { Iterator = unsupportedReset }, "absent"));
        var content = new C.Content { Iterator = new C.Cursor([data, leaf]) };
        Check(ReferenceEquals(C.Children(content).GetEnumerator(), content.Iterator));
        Check(ReferenceEquals(C.ChildrenFCE(content).GetEnumerator(), content.Iterator));
        Check(ReferenceEquals(C.Find(content, "target"), leaf));
        Check(C.Find(content, "absent") is null);
        root.Name = "target"; root.ThrowGetter = true;
        Check(ReferenceEquals(C.Find(root, "target"), root));
        Throws<C.ProbeException>(() => C.Find(root, "other"));
        Throws<C.ProbeException>(() => C.ChildrenFE(root));
        content.Name = "target"; content.ThrowGetter = true;
        Check(ReferenceEquals(C.Find(content, "target"), content));
        Throws<C.ProbeException>(() => C.Find(content, "other"));
        Throws<C.ProbeException>(() => C.ChildrenFCE(content));
        foreach (var point in new[] { "Reset", "MoveNext", "Current" })
        {
            var failing = new C.Cursor([leaf]) { ThrowAt = point };
            var owner = new C.Element { Iterator = failing };
            Throws<C.ProbeException>(() => C.Find(owner, "target"));
            Check(failing.Disposals == 0);
        }
        var first = new C.Element { Name = "duplicate" }; var second = new C.Element { Name = "duplicate" };
        var branch = new C.Element { Iterator = new C.Cursor([first]) };
        var ordered = new C.Element { Iterator = new C.Cursor([branch, second]) };
        NameScope.SetNameScope(branch, new NameScope()); branch.RegisterName("registeredOnly", second);
        Check(ReferenceEquals(C.Find(ordered, "duplicate"), first));
        Check(C.Find(ordered, "registeredOnly") is null);
        var ownerFE = new C.Element(); var childFE = new FrameworkElement(); var childFCE = new FrameworkContentElement();
        ownerFE.Attach(childFE); ownerFE.Attach(childFCE);
        Check(ReferenceEquals(C.Parent(childFE), ownerFE) && ReferenceEquals(C.Parent(childFCE), ownerFE));
        ownerFE.Detach(childFE); ownerFE.Detach(childFCE);
        Check(C.Parent(childFE) is null && C.Parent(childFCE) is null);
        var visualOwner = new C.Element(); var visualChild = new C.Element { Name = "visualOnly" }; visualOwner.AttachVisual(visualChild);
        Check(C.Parent(visualChild) is null && C.Find(visualOwner, "visualOnly") is null);
        var decorator = new Decorator { Child = childFE };
        Check(ReferenceEquals(C.Parent(childFE), decorator) && ReferenceEquals(Read(C.ChildrenFE(decorator))[0], childFE));
        decorator.Child = null; Check(C.Parent(childFE) is null);
        var control = new ContentControl { Content = data };
        Check(ReferenceEquals(Read(C.ChildrenFE(control))[0], data));
        control.Content = childFCE; Check(ReferenceEquals(C.Parent(childFCE), control));
        control.Content = null; Check(C.Parent(childFCE) is null);
        var run = new Run("value") { Name = "run" }; var span = new Span(); span.Inlines.Add(run);
        var paragraph = new Paragraph(); paragraph.Inlines.Add(span);
        var section = new Section(); section.Blocks.Add(paragraph);
        var document = new FlowDocument(); document.Blocks.Add(section);
        Check(ReferenceEquals(C.Find(document, "run"), run));
        Check(ReferenceEquals(C.Parent(run), span));
        Check(ReferenceEquals(Read(C.ChildrenFCE(document))[0], section));
        var textChildren = C.ChildrenFCE(run);
        var textCursor = textChildren.GetEnumerator();
        Check(ReferenceEquals(textCursor, textChildren.GetEnumerator()));
        Throws<InvalidOperationException>(() => _ = textCursor.Current);
        Check(textCursor.MoveNext() && textCursor.Current is string text && text == "value");
        Check(!textCursor.MoveNext());
        Throws<InvalidOperationException>(() => _ = textCursor.Current);
        textCursor.Reset();
        Check(textCursor.MoveNext() && (string)textCursor.Current == "value" && !textCursor.MoveNext());
        Check(C.Find(run, "value") is null);
        Check(Read(C.Children(run)).SequenceEqual(new object?[] { "value" }));
        var emptyRunCursor = C.ChildrenFCE(new Run()).GetEnumerator();
        Check(!emptyRunCursor.MoveNext()); emptyRunCursor.Reset(); Check(!emptyRunCursor.MoveNext());
        Throws<InvalidOperationException>(() => _ = emptyRunCursor.Current);
        Check(Read(C.ChildrenFCE(new Run(""))).Length == 0);
        Check(Read(C.ChildrenFCE(new Run(" "))).SequenceEqual(new object?[] { " " }));
        Check(Read(C.ChildrenFCE(new LineBreak())).Length == 0);
        span.Inlines.Remove(run); Check(C.Find(document, "run") is null && C.Parent(run) is null);

        // Candidate boundary characterization, NOT canonical range-enumerator parity assertions.
        // Current does not inspect a document generation after structural mutation.
        var boundaryRun = new Run("before"); var boundarySpan = new Span(boundaryRun);
        var boundaryParagraph = new Paragraph(boundarySpan); var boundaryDocument = new FlowDocument(boundaryParagraph);
        var structureCursor = C.ChildrenFCE(boundarySpan).GetEnumerator();
        Check(structureCursor.MoveNext());
        boundarySpan.Inlines.Add(new Run("second"));
        Check(ReferenceEquals(structureCursor.Current, boundaryRun));
        Throws<InvalidOperationException>(() => structureCursor.MoveNext());
        Throws<InvalidOperationException>(() => structureCursor.Reset());
        var ancestorCursor = C.ChildrenFCE(boundarySpan).GetEnumerator();
        var runCursor = C.ChildrenFCE(boundaryRun).GetEnumerator();
        Check(ancestorCursor.MoveNext() && runCursor.MoveNext());
        boundaryRun.Text = "after";
        Check(ReferenceEquals(ancestorCursor.Current, boundaryRun));
        Check((string)runCursor.Current == "before");
        Check(ancestorCursor.MoveNext() && !runCursor.MoveNext());
        ancestorCursor.Reset(); runCursor.Reset();
        Check(ancestorCursor.MoveNext() && runCursor.MoveNext() && (string)runCursor.Current == "before");
        Check(Read(C.ChildrenFCE(boundaryRun)).SequenceEqual(new object?[] { "after" }));
        GC.KeepAlive(boundaryDocument);

        // Existing provider affinity is deliberately observed, not normalized by LogicalTreeHelper.
        var threadFE = new FrameworkElement(); var threadFCE = new FrameworkContentElement();
        var threadCustomFE = new C.Element { Iterator = new C.Cursor([data]) };
        var captured = C.ChildrenFE(threadCustomFE);
        Check(threadFE.CheckAccess() && threadFCE.CheckAccess());
        Exception? threadFailure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Check(!threadFE.CheckAccess() && !threadFCE.CheckAccess());
                Throws<InvalidOperationException>(() => C.Parent(threadFE));
                Check(C.Parent(threadFCE) is null);
                Throws<InvalidOperationException>(() => C.ChildrenFE(threadFE));
                Throws<InvalidOperationException>(() => C.Children(threadFE));
                Check(Read(C.ChildrenFCE(threadFCE)).Length == 0 && Read(C.Children(threadFCE)).Length == 0);
                Throws<InvalidOperationException>(() => C.Find(threadFE, "absent"));
                Throws<InvalidOperationException>(() => C.Find(threadFCE, "absent"));
                Check(ReferenceEquals(Read(captured)[0], data));
                Check(ReferenceEquals(C.ChildrenFE(threadCustomFE).GetEnumerator(), threadCustomFE.Iterator));
            }
            catch (Exception error) { threadFailure = error; }
        });
        thread.Start(); thread.Join();
        if (threadFailure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(threadFailure).Throw();
    }
}
