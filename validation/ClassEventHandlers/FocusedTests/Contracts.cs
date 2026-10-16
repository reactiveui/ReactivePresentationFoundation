using System.Reflection;
using System.Windows;
using System.Windows.Input;

namespace ClassEventHandlers.Focused;

public sealed class Contracts
{
    [Test]
    public void HierarchyRoutingHandledAndMulticast()
    {
        foreach (var strategy in new[] { RoutingStrategy.Bubble, RoutingStrategy.Tunnel, RoutingStrategy.Direct })
        foreach (var handled in new[] { false, true })
        {
            var ev = Event(strategy); var trace = new List<string>();
            RoutedEventHandler mark = (_, e) => { trace.Add("mark"); e.Handled = true; };
            RoutedEventHandler skipped = (_, _) => trace.Add("forbidden");
            EventManager.RegisterClassHandler(typeof(Derived), ev, mark + skipped);
            EventManager.RegisterClassHandler(typeof(Derived), ev, new RoutedEventHandler((_, e) => { trace.Add("observe"); e.Handled = false; }), true);
            EventManager.RegisterClassHandler(typeof(Base), ev, new RoutedEventHandler((_, _) => trace.Add("base")));
            EventManager.RegisterClassHandler(typeof(Base), ev, new RoutedEventHandler((_, _) => trace.Add("base2")));
            var parent = new Base(); var child = new Derived(); parent.Add(child);
            parent.AddHandler(ev, new RoutedEventHandler((_, _) => trace.Add("parent-instance")), true);
            child.AddHandler(ev, new RoutedEventHandler((_, _) => trace.Add("instance")));
            var args = new ProbeArgs(ev) { Handled = handled }; child.RaiseEvent(args);
            var leaf = handled ? new[] { "observe", "base", "base2", "instance" } : ["mark", "observe", "base", "base2", "instance"];
            var root = handled && strategy == RoutingStrategy.Tunnel ? new[] { "parent-instance" } : ["base", "base2", "parent-instance"];
            Equal(trace, strategy == RoutingStrategy.Direct ? leaf : strategy == RoutingStrategy.Tunnel ? root.Concat(leaf) : leaf.Concat(root));
            Require(args.Seen.Count == trace.Count && !args.Handled);
            Require(args.Seen.Contains(mark) == !handled);
        }
    }

    [Test]
    public void InputHooksKeepPrecedence()
    {
        var trace = new List<string>(); var node = new Hook { Trace = trace };
        EventManager.RegisterClassHandler(typeof(Hook), UIElement.KeyDownEvent, new KeyEventHandler((_, _) => trace.Add("ordinary")));
        EventManager.RegisterClassHandler(typeof(Hook), UIElement.KeyDownEvent, new KeyEventHandler((_, e) => { trace.Add("class"); e.Handled = false; }), true);
        node.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => trace.Add("instance")));
        node.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent });
        Equal(trace, ["hook", "class", "instance"]);
        trace.Clear(); node.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent, Handled = true });
        Equal(trace, ["class", "instance"]);
    }

    [Test]
    public void SnapshotMutationReentrancyAndFailureCleanup()
    {
        foreach (var strategy in new[] { RoutingStrategy.Bubble, RoutingStrategy.Tunnel })
        {
            var ev = Event(strategy); var trace = new List<string>(); var root = new Base(); var leaf = new Derived(); root.Add(leaf);
            var first = strategy == RoutingStrategy.Bubble ? leaf : root; var last = strategy == RoutingStrategy.Bubble ? root : leaf;
            var mutate = true;
            RoutedEventHandler removed = (_, _) => trace.Add("old");
            last.AddHandler(ev, removed);
            EventManager.RegisterClassHandler(typeof(Base), ev, new RoutedEventHandler((sender, _) =>
            {
                if (!ReferenceEquals(sender, first)) return;
                trace.Add("first");
                if (mutate)
                {
                    mutate = false;
                    EventManager.RegisterClassHandler(typeof(Base), ev, new RoutedEventHandler((_, _) => trace.Add("new-class")));
                    last.RemoveHandler(ev, removed); last.AddHandler(ev, new RoutedEventHandler((_, _) => trace.Add("new-instance")));
                    root.Remove(leaf);
                }
            }));
            leaf.RaiseEvent(new(ev)); Equal(trace, ["first", "old"]);
            trace.Clear(); root.Add(leaf); leaf.RaiseEvent(new(ev)); Equal(trace, ["first", "new-class", "new-class", "new-instance"]);
        }

        var direct = Event(RoutingStrategy.Direct); var node = new Derived(); var args = new ProbeArgs(direct); var depth = 0; var seen = 0; var observerCalls = 0;
        RoutedEventHandler observer = (_, _) => observerCalls++;
        RoutedEventHandler nested = (_, e) =>
        {
            seen++;
            if (depth++ == 0)
            {
                EventManager.RegisterClassHandler(typeof(Derived), direct, observer);
                node.RaiseEvent(e);
            }
        };
        EventManager.RegisterClassHandler(typeof(Derived), direct, nested);
        node.RaiseEvent(args); CheckCount(seen, 2); CheckCount(observerCalls, 1); Require(args.Seen.SequenceEqual(new Delegate[] { nested, nested, observer }));
        var failing = Event(RoutingStrategy.Direct); var marker = new Marker();
        EventManager.RegisterClassHandler(typeof(Base), failing, new RoutedEventHandler((_, _) => throw marker));
        args.RoutedEvent = failing;
        try { node.RaiseEvent(args); throw new InvalidOperationException(); } catch (Marker caught) { Require(caught == marker); }
        args.RoutedEvent = direct; node.RaiseEvent(args); CheckCount(seen, 3); CheckCount(observerCalls, 2);
    }

    [Test]
    public void ValidationCompatibilityAndDelegateIdentity()
    {
        var ev = Event(RoutingStrategy.Direct); RoutedEventHandler handler = (_, _) => { };
        Throws<ArgumentNullException>(() => EventManager.RegisterClassHandler(null!, ev, handler), "classType");
        Throws<ArgumentNullException>(() => EventManager.RegisterClassHandler(typeof(Base), null!, handler), "routedEvent");
        Throws<ArgumentNullException>(() => EventManager.RegisterClassHandler(typeof(Base), ev, null!), "handler");
        foreach (var type in new[] { typeof(object), typeof(int), typeof(IDisposable) })
            Throws<ArgumentException>(() => EventManager.RegisterClassHandler(type, ev, handler), "classType");
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), ev, new Custom((_, _) => { })), "handler");
        EventManager.RegisterClassHandler(typeof(ContentElement), ev, handler);
        var customEvent = EventManager.RegisterRoutedEvent(Guid.NewGuid().ToString(), RoutingStrategy.Direct, typeof(Custom), typeof(Contracts));
        var node = new Derived(); var args = new ProbeArgs(customEvent); var count = 0;
        Custom custom = (_, _) => count++; RoutedEventHandler universal = (_, _) => count += 10;
        EventManager.RegisterClassHandler(typeof(Base), customEvent, custom);
        EventManager.RegisterClassHandler(typeof(Base), customEvent, custom);
        EventManager.RegisterClassHandler(typeof(Base), customEvent, universal);
        node.RaiseEvent(args); CheckCount(count, 12); Require(args.Seen.SequenceEqual(new Delegate[] { custom, custom, universal }));
        var synthetic = new RoutedEvent("synthetic", RoutingStrategy.Direct);
        EventHandler<RoutedEventArgs> compatibility = (_, _) => count += 100;
        EventManager.RegisterClassHandler(typeof(Base), synthetic, compatibility, true);
        node.RaiseEvent(new(synthetic) { Handled = true }); CheckCount(count, 112);
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), synthetic, new Action(() => { })), "type");
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), synthetic, new Action<string, RoutedEventArgs>((_, _) => { })), "type");
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), synthetic, new Action<object, object>((_, _) => { })), "type");
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), synthetic, new Func<object, RoutedEventArgs, int>((_, _) => 0)), "type");
        node.RaiseEvent(new());
        var wrongSignature = EventManager.RegisterRoutedEvent(Guid.NewGuid().ToString(), RoutingStrategy.Direct, typeof(Action), typeof(Contracts));
        Throws<ArgumentException>(() => EventManager.RegisterClassHandler(typeof(Base), wrongSignature, new Action(() => { })), "type");
    }

    [Test]
    public void GenuineCallerAndDeclarations()
    {
        Require(Genuine.Calls.Run() == 1011);
        var methods = typeof(EventManager).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.Name == "RegisterClassHandler").OrderBy(m => m.GetParameters().Length).ToArray();
        Require(methods.Length == 2);
        foreach (var method in methods)
        {
            Require(!method.IsVirtual && method.ReturnType == typeof(void));
            Require(method.GetParameters().Select(p => p.Name).SequenceEqual(method.GetParameters().Length == 3 ? new[] { "classType", "routedEvent", "handler" } : ["classType", "routedEvent", "handler", "handledEventsToo"]));
            var nullable = new NullabilityInfoContext();
            Require(method.GetParameters().Take(3).All(p => nullable.Create(p).ReadState == NullabilityState.Unknown && nullable.Create(p).WriteState == NullabilityState.Unknown));
        }
    }

    private delegate void Custom(object sender, RoutedEventArgs e);
    private sealed class Marker : Exception;
    private static RoutedEvent Event(RoutingStrategy strategy) => EventManager.RegisterRoutedEvent(Guid.NewGuid().ToString(), strategy, typeof(RoutedEventHandler), typeof(Contracts));
    private static void Equal(IEnumerable<string> actual, IEnumerable<string> expected) => Require(actual.SequenceEqual(expected), string.Join(",", actual));
    private static void CheckCount(int actual, int expected) => Require(actual == expected);
    private static void Require(bool condition, string message = "Contract failed") { if (!condition) throw new InvalidOperationException(message); }
    private static void Throws<T>(Action action, string parameter) where T : ArgumentException { try { action(); } catch (T e) { Require(e.ParamName == parameter); return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private class Base : UIElement
    {
        public void Add(Base child) => AttachVisual(child);
        public void Remove(Base child) => DetachVisual(child);
    }
    private sealed class Derived : Base;
    private sealed class Hook : UIElement
    {
        public List<string> Trace { get; init; } = [];
        protected override void OnKeyDown(KeyEventArgs e) { Trace.Add("hook"); e.Handled = true; }
    }
    private sealed class ProbeArgs(RoutedEvent ev) : RoutedEventArgs(ev)
    {
        public List<Delegate> Seen { get; } = [];
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) { Seen.Add(genericHandler); base.InvokeEventHandler(genericHandler, genericTarget); }
    }
}
