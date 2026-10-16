using System.Reflection;
using System.Windows;
using System.Windows.Input;

namespace HandledEventRouting.Focused;

public sealed class Contracts
{
    [Test]
    public void BubbleTunnelDirectAndHandledTransitions()
    {
        foreach (var strategy in new[] { RoutingStrategy.Bubble, RoutingStrategy.Tunnel, RoutingStrategy.Direct })
        foreach (var initiallyHandled in new[] { false, true })
        {
            var root = new Element(); var middle = new Element(); var leaf = new Element();
            root.Add(middle); middle.Add(leaf);
            var ev = new RoutedEvent("observed", strategy); var trace = new List<string>();
            foreach (var (node, name) in new[] { (root, "r"), (middle, "m"), (leaf, "l") })
            {
                node.AddHandler(ev, new RoutedEventHandler((_, _) => trace.Add(name + "ordinary")));
                node.AddHandler(ev, new RoutedEventHandler((_, e) => { trace.Add(name + "observe"); e.Handled = false; }), true);
                node.AddHandler(ev, new RoutedEventHandler((_, e) => { trace.Add(name + "clear"); e.Handled = true; }));
                node.AddHandler(ev, new RoutedEventHandler((_, _) => trace.Add("forbidden")));
            }
            var args = new RoutedEventArgs(ev) { Handled = initiallyHandled }; leaf.RaiseEvent(args);
            var names = strategy == RoutingStrategy.Direct ? new[] { "l" } : strategy == RoutingStrategy.Tunnel ? ["r", "m", "l"] : ["l", "m", "r"];
            var expected = names.SelectMany((name, index) => index == 0 && !initiallyHandled ? new[] { name + "ordinary", name + "observe", name + "clear" } : new[] { name + "observe", name + "clear" });
            Equal(trace, expected); Require(ReferenceEquals(args.Source, leaf) && args.Handled);
        }
    }

    [Test]
    public void TypedHooksAndAccessors()
    {
        var root = new Element(); var leaf = new Element(); root.Add(leaf);
        var count = 0;
        leaf.KeyDown += (_, _) => count += 100;
        root.KeyDown += (_, _) => count += 100;
        leaf.TextInput += (_, _) => count += 100;
        leaf.MouseWheel += (_, _) => count += 100;
        leaf.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => count++), true);
        root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => count++), true);
        leaf.AddHandler(UIElement.TextInputEvent, new TextCompositionEventHandler((_, _) => count++), true);
        leaf.AddHandler(UIElement.MouseWheelEvent, new MouseWheelEventHandler((_, _) => count++), true);
        leaf.HandleHook = true;
        leaf.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent });
        Require(leaf.Hooks == 1 && root.Hooks == 0); CheckCount(count, 2);
        leaf.RaiseEvent(new TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent, Handled = true });
        leaf.RaiseEvent(new MouseWheelEventArgs(120) { RoutedEvent = UIElement.MouseWheelEvent, Handled = true });
        Require(leaf.Hooks == 1); CheckCount(count, 4);
        leaf.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent, Handled = true });
        CheckCount(count, 6); Require(leaf.Hooks == 1);
        root.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler((_, _) => count++), false);
        leaf.HandleHook = false;
        leaf.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyUpEvent });
        CheckCount(count, 7); Require(root.Hooks == 1);
    }

    [Test]
    public void CompatibilityFlagsDuplicatesAndMulticastRemoval()
    {
        var node = new Element(); var ev = new RoutedEvent("x"); var trace = new List<string>();
        EventHandler<RoutedEventArgs> a = (_, _) => trace.Add("a");
        EventHandler<RoutedEventArgs> b = (_, _) => trace.Add("b");
        EventHandler<RoutedEventArgs> other = (_, _) => trace.Add("other");
        node.AddHandler(ev, a + b); node.AddHandler(ev, a); node.AddHandler(ev, b);
        node.RemoveHandler(ev, a + b); node.RaiseEvent(new(ev)); Equal(trace, ["a", "b"]);
        trace.Clear(); node.RemoveHandler(ev, other); node.RemoveHandler(ev, b + a); node.RemoveHandler(ev, a + b);
        node.RemoveHandler(ev, a); node.AddHandler(ev, (Delegate)(a + b), true);
        node.RaiseEvent(new(ev) { Handled = true }); Equal(trace, ["a", "b"]);
        node.RemoveHandler(ev, (Delegate)a); node.RemoveHandler(ev, (Delegate)b);
        trace.Clear(); node.RaiseEvent(new(ev)); Require(trace.Count == 0);
        node.AddHandler(ev, a); node.AddHandler(ev, (Delegate)b); node.RemoveHandler(ev, a); node.RaiseEvent(new(ev)); Equal(trace, ["b"]);
        node.RemoveHandler(ev, b);
        foreach (var firstIncludesHandled in new[] { false, true })
        {
            trace.Clear();
            node.AddHandler(ev, (Delegate)a, firstIncludesHandled);
            node.AddHandler(ev, (Delegate)a, !firstIncludesHandled);
            node.RemoveHandler(ev, a);
            node.RaiseEvent(new(ev) { Handled = true });
            Equal(trace, firstIncludesHandled ? ["a"] : []);
            node.RemoveHandler(ev, a);
        }
    }

    [Test]
    public void TypedMulticastDuplicatesAndRemoval()
    {
        var node = new Element(); var ev = new RoutedEvent("x"); var trace = new List<string>();
        RoutedEventHandler a = (_, _) => trace.Add("a"), b = (_, _) => trace.Add("b"), c = (_, _) => trace.Add("c");
        node.AddHandler(ev, a + b, true); node.AddHandler(ev, a + b, false); node.RemoveHandler(ev, a + b);
        node.RaiseEvent(new(ev) { Handled = true }); Equal(trace, ["a", "b"]);
        trace.Clear(); node.RemoveHandler(ev, b + a); node.RemoveHandler(ev, c); node.RemoveHandler(ev, a + b); node.RemoveHandler(ev, a);
        node.RaiseEvent(new(ev)); Require(trace.Count == 0);
        node.AddHandler(ev, a); node.AddHandler(ev, a); node.RemoveHandler(ev, a); node.RaiseEvent(new(ev)); Equal(trace, ["a"]);
        node.RemoveHandler(ev, a);
    }

    [Test]
    public void SnapshotMutationAndReentrancy()
    {
        foreach (var strategy in new[] { RoutingStrategy.Bubble, RoutingStrategy.Tunnel })
        {
            var root = new Element(); var leaf = new Element(); root.Add(leaf);
            var ev = new RoutedEvent("x", strategy); var trace = new List<string>(); var changed = false;
            RoutedEventHandler removed = (_, _) => trace.Add("old"); RoutedEventHandler added = (_, _) => trace.Add("new");
            var first = strategy == RoutingStrategy.Bubble ? leaf : root; var last = strategy == RoutingStrategy.Bubble ? root : leaf;
            first.AddHandler(ev, new RoutedEventHandler((_, _) =>
            {
                trace.Add("first");
                if (!changed) { changed = true; last.RemoveHandler(ev, removed); last.AddHandler(ev, added, true); root.Remove(leaf); }
            }), true);
            last.AddHandler(ev, removed, true);
            leaf.RaiseEvent(new(ev) { Handled = true }); Equal(trace, ["first", "old"]);
            trace.Clear(); root.Add(leaf); leaf.RaiseEvent(new(ev)); Equal(trace, ["first", "new"]);
        }
        var node = new Element(); var direct = new RoutedEvent("nested", RoutingStrategy.Direct); var depth = 0; var calls = 0;
        node.AddHandler(direct, new RoutedEventHandler((_, _) => { calls++; if (depth++ == 0) node.RaiseEvent(new(direct)); }));
        node.RaiseEvent(new(direct)); CheckCount(calls, 2);
    }

    [Test]
    public void ValidationOwnerExceptionsCustomDelegateAndNullRoute()
    {
        var node = new Element(); var ev = new RoutedEvent("x"); RoutedEventHandler h = (_, _) => { };
        Throws<ArgumentNullException>(() => node.AddHandler(null!, h, true));
        Throws<ArgumentNullException>(() => node.AddHandler(ev, (Delegate)null!, true));
        Throws<ArgumentNullException>(() => node.AddHandler(null!, (EventHandler<RoutedEventArgs>)((_, _) => { })));
        Throws<ArgumentNullException>(() => node.AddHandler(ev, (EventHandler<RoutedEventArgs>)null!));
        Throws<ArgumentNullException>(() => node.RemoveHandler(null!, h));
        Throws<ArgumentNullException>(() => node.RemoveHandler(ev, (Delegate)null!));
        Throws<ArgumentNullException>(() => node.RemoveHandler(ev, (EventHandler<RoutedEventArgs>)null!));
        Throws<ArgumentNullException>(() => node.RaiseEvent(null!));
        Throws<ArgumentException>(() => node.AddHandler(ev, new Action(() => { }), true));
        Throws<ArgumentNullException>(() => node.RegisterInvalidCallback(ev));
        var count = 0; Custom callback = (_, _) => count++;
        node.AddHandler(ev, callback, true); node.RaiseEvent(new(ev) { Handled = true }); CheckCount(count, 1); node.RemoveHandler(ev, callback);
        node.AddHandler(ev, new RoutedEventHandler((_, _) => throw new Marker()), true);
        Throws<Marker>(() => node.RaiseEvent(new(ev) { Handled = true }));
        node.RaiseEvent(new()); node.RaiseEvent(new() { Source = new object(), Handled = true });
        Exception? failure = null;
        var thread = new Thread(() => { try { node.AddHandler(ev, h, true); } catch (Exception e) { failure = e; } }); thread.Start(); thread.Join();
        Require(failure is InvalidOperationException);
    }

    [Test]
    public void GenuineReferenceCompiledCallerAndMetadata()
    {
        var node = new Element(); var ev = new RoutedEvent("genuine");
        Require(Genuine.Calls.ObserveHandled(node, ev, new(ev) { Handled = true }) == 1);
        var method = typeof(UIElement).GetMethod("AddHandler", [typeof(RoutedEvent), typeof(Delegate), typeof(bool)])!;
        Require(method.IsPublic && !method.IsStatic && !method.IsVirtual && method.ReturnType == typeof(void));
        Require(method.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "routedEvent", "handler", "handledEventsToo" }));
        var nullability = new NullabilityInfoContext();
        Require(method.GetParameters().Take(2).All(p => nullability.Create(p).ReadState == NullabilityState.Unknown && nullability.Create(p).WriteState == NullabilityState.Unknown));
        Require(typeof(IInputElement).GetMethods().All(m => m.Name != "AddHandler" || m.GetParameters().Length != 3));
    }

    private delegate void Custom(object sender, RoutedEventArgs e);
    private sealed class Marker : Exception;
    private static void CheckCount(int actual, int expected) => Require(actual == expected);
    private static void Equal(IEnumerable<string> actual, IEnumerable<string> expected) => Require(actual.SequenceEqual(expected), string.Join(",", actual));
    private static void Require(bool condition, string message = "Contract failed") { if (!condition) throw new InvalidOperationException(message); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class Element : UIElement
    {
        public bool HandleHook { get; set; }
        public int Hooks { get; private set; }
        public void Add(Element child) => AttachVisual(child);
        public void Remove(Element child) => DetachVisual(child);
        public void RegisterInvalidCallback(RoutedEvent routedEvent) => AddTypedHandler<RoutedEventHandler>(routedEvent, (_, _) => { }, null!);
        protected override void OnKeyDown(KeyEventArgs e) { Hooks++; e.Handled = HandleHook; }
        protected override void OnKeyUp(KeyEventArgs e) { Hooks++; }
        protected override void OnTextInput(TextCompositionEventArgs e) { Hooks++; e.Handled = HandleHook; }
        protected override void OnMouseWheel(MouseWheelEventArgs e) { Hooks++; e.Handled = HandleHook; }
    }
}
