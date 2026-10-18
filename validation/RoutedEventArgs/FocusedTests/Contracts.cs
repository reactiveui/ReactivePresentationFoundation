using System.Windows;
using System.Windows.Input;
using RoutedEventArgsContract.Genuine;

namespace RoutedEventArgsContract.Focused;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void GenuineReferenceCompiledCallerExecutesCandidate() => Require(Calls.Run() == 1);

    [Test]
    public void SourceIdentityHistoryReentryAndExceptions()
    {
        var empty = new RoutedEventArgs(null, null);
        Require(empty.Source is null && empty.OriginalSource is null && empty.RoutedEvent is null && !empty.Handled);
        empty.Source = null; empty.Handled = true; empty.RoutedEvent = null;
        var original = new EqualSource(); var equalButDistinct = new EqualSource();
        var args = new ProbeArgs(null, null);
        args.Source = null; Require(args.Sources.Count == 0);
        args.SourceChanged = source =>
        {
            Require(ReferenceEquals(args.Source, source) && ReferenceEquals(args.OriginalSource, original));
            if (ReferenceEquals(source, original)) args.Source = equalButDistinct;
        };
        args.Source = original;
        Require(ReferenceEquals(args.Source, equalButDistinct) && ReferenceEquals(args.OriginalSource, original));
        Require(args.Sources.Count == 2 && ReferenceEquals(args.Sources[0], original) && ReferenceEquals(args.Sources[1], equalButDistinct));
        args.SourceChanged = null;
        args.Source = equalButDistinct; Require(args.Sources.Count == 2);
        args.Source = null; args.Source = original;
        Require(args.Sources.Count == 4 && ReferenceEquals(args.OriginalSource, original));
        var failure = new InvalidDataException("source callback");
        args.SourceChanged = _ => throw failure;
        SameFailure(() => args.Source = equalButDistinct, failure);
        Require(ReferenceEquals(args.Source, equalButDistinct) && ReferenceEquals(args.OriginalSource, original));
    }

    [Test]
    public void BaseHookCompatibleDelegatesTargetsMulticastAndFailures()
    {
        var args = new ProbeArgs(new RoutedEvent("base dispatch"), null); var sender = new object(); var count = 0;
        RoutedEventHandler routed = (target, e) => { Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args)); count++; };
        args.Invoke(routed + routed, sender);
        EventHandler<RoutedEventArgs> compatible = (target, e) => { Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args)); count++; };
        args.Invoke(compatible, sender);
        CustomHandler custom = (target, e) => { Require(ReferenceEquals(target, sender) && ReferenceEquals(e, args)); count++; };
        args.Invoke(custom + custom, sender); CheckCount(count, 5);
        Throws<ArgumentNullException>(() => args.Invoke(null!, sender));
        Throws<ArgumentNullException>(() => args.Invoke(routed, null));
        Throws<InvalidOperationException>(() => new ProbeArgs(null, null).Invoke(routed, sender));
        Throws<System.Reflection.TargetParameterCountException>(() => args.Invoke((Action)(() => { }), sender));
        var failure = new InvalidDataException("delegate callback");
        SameFailure(() => args.Invoke(new RoutedEventHandler((_, _) => throw failure), sender), failure);
        WrappedFailure(() => args.Invoke(new EventHandler<RoutedEventArgs>((_, _) => throw failure), sender), failure);
        WrappedFailure(() => args.Invoke(new CustomHandler((_, _) => throw failure), sender), failure);
    }

    [Test]
    public void RoutingLifecycleIncludesHooksNestedRoutesAndRecovery()
    {
        var node = new Element(); var outerEvent = new RoutedEvent("outer"); var replacement = new RoutedEvent("replacement");
        var args = new ProbeArgs(outerEvent, null); var calls = 0; var nested = false;
        args.SourceChanged = _ => Throws<InvalidOperationException>(() => args.RoutedEvent = replacement);
        args.Dispatching = (_, target) =>
        {
            Require(ReferenceEquals(target, node));
            Throws<InvalidOperationException>(() => args.RoutedEvent = null);
        };
        RoutedEventHandler callback = (_, e) =>
        {
            calls++;
            e.RoutedEvent = outerEvent;
            Throws<InvalidOperationException>(() => e.RoutedEvent = replacement);
            e.Source = new object(); e.Handled = true; e.Handled = false;
            if (!nested)
            {
                nested = true; node.RaiseEvent(e);
                Throws<InvalidOperationException>(() => e.RoutedEvent = replacement);
            }
        };
        node.AddHandler(outerEvent, callback);
        node.RaiseEvent(args);
        CheckCount(calls, 2); Require(args.Handlers.Count == 2 && args.Handlers.All(h => ReferenceEquals(h, callback)));
        Require(ReferenceEquals(args.OriginalSource, node));
        args.RoutedEvent = replacement; args.RoutedEvent = null; args.RoutedEvent = outerEvent;
        var failure = new InvalidDataException("dispatch hook");
        args.Dispatching = (_, _) => throw failure;
        SameFailure(() => node.RaiseEvent(args), failure);
        args.RoutedEvent = replacement;
        args = new ProbeArgs(outerEvent, null) { SourceChanged = _ => throw failure };
        SameFailure(() => node.RaiseEvent(args), failure);
        args.RoutedEvent = replacement;
        node.ThrowInputHook = failure;
        var input = new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent };
        SameFailure(() => node.RaiseEvent(input), failure);
        input.RoutedEvent = replacement;
    }

    [Test]
    public void RegistrationAdaptersPreserveTypedInputsAndCustomVirtualDispatch()
    {
        var node = new Element(); var ev = new RoutedEvent("registration"); var args = new ProbeArgs(ev, null); var count = 0;
        EventHandler<RoutedEventArgs> compatible = (_, _) => count++;
        CustomHandler custom = (_, _) => count++;
        node.AddHandler(ev, compatible); node.AddHandler(ev, (Delegate)custom);
        node.RaiseEvent(args);
        CheckCount(count, 2); Require(args.Handlers.Count == 1 && ReferenceEquals(args.Handlers[0], custom));
        node.RemoveHandler(ev, compatible); node.RemoveHandler(ev, (Delegate)custom);
        node.RaiseEvent(args); CheckCount(count, 2);
        node.KeyDown += (_, e) => { Require(e.Key == Key.A); count++; };
        node.TextInput += (_, e) => { Require(e.Text == "text"); count++; };
        node.MouseWheel += (_, e) => { Require(e.Delta == 120); count++; };
        node.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, _) => count++), true);
        node.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent });
        node.RaiseEvent(new TextCompositionEventArgs("text") { RoutedEvent = UIElement.TextInputEvent });
        node.RaiseEvent(new MouseWheelEventArgs(120) { RoutedEvent = UIElement.MouseWheelEvent });
        CheckCount(count, 6);
        node.RaiseEvent(new KeyEventArgs(Key.A) { RoutedEvent = UIElement.KeyDownEvent, Handled = true });
        CheckCount(count, 7);
        node.RaiseEvent(new RoutedEventArgs());
    }

    [Test]
    public void CustomAdapterReentryReplacementAndCleanup()
    {
        var outer = new Element(); var inner = new Element(); var ev = new RoutedEvent("adapters");
        var args = new ProbeArgs(ev, null); var calls = new List<string>(); var nesting = false;
        CustomHandler outerHandler = (_, _) => calls.Add("outer delegate");
        CustomHandler innerHandler = (_, _) => calls.Add("inner delegate");
        outer.AddCustom(ev, outerHandler, (_, _, _) => calls.Add("outer adapter"));
        inner.AddCustom(ev, innerHandler, (_, _, _) => calls.Add("inner adapter"));
        args.Dispatching = (handler, _) =>
        {
            if (!nesting && ReferenceEquals(handler, outerHandler))
            {
                nesting = true; inner.RaiseEvent(args);
            }
        };
        outer.RaiseEvent(args);
        Equal(calls, ["inner adapter", "outer adapter"]);
        args.Invoke(outerHandler, outer); args.Invoke(innerHandler, inner);
        Equal(calls, ["inner adapter", "outer adapter", "outer delegate", "inner delegate"]);
        calls.Clear(); args.Dispatching = null;
        args.ReplacementHandler = new RoutedEventHandler((_, _) => calls.Add("replacement"));
        outer.RaiseEvent(args); Equal(calls, ["replacement"]);
        calls.Clear(); args.ReplacementHandler = null;
        var failure = new InvalidDataException("adapter failure");
        var throwing = new Element(); throwing.AddCustom(ev, outerHandler, (_, _, _) => throw failure);
        SameFailure(() => throwing.RaiseEvent(args), failure);
        args.RoutedEvent = null;
        Throws<InvalidOperationException>(() => args.Invoke(outerHandler, outer));
        args.RoutedEvent = ev;
        args.Invoke(outerHandler, outer); Equal(calls, ["outer delegate"]);
        outer.RaiseEvent(args); Equal(calls, ["outer delegate", "outer adapter"]);
        calls.Clear(); nesting = false;
        args.Dispatching = (handler, _) =>
        {
            if (!nesting && ReferenceEquals(handler, outerHandler))
            {
                nesting = true;
                SameFailure(() => throwing.RaiseEvent(args), failure);
                Throws<InvalidOperationException>(() => args.RoutedEvent = null);
            }
        };
        outer.RaiseEvent(args); Equal(calls, ["outer adapter"]);
        args.RoutedEvent = null;
        Throws<InvalidOperationException>(() => args.Invoke(outerHandler, outer));
        args.RoutedEvent = ev;
        args.Invoke(outerHandler, outer); Equal(calls, ["outer adapter", "outer delegate"]);
    }

    [Test]
    public void SourceHistoryAcrossRoutesAndReuse()
    {
        foreach (var strategy in new[] { RoutingStrategy.Bubble, RoutingStrategy.Tunnel, RoutingStrategy.Direct })
        {
            var parent = new Element(); var child = new Element(); parent.Add(child);
            var ev = new RoutedEvent("history", strategy); var args = new ProbeArgs(ev, null);
            var trace = new List<string>(); var replacement = new object();
            child.AddHandler(ev, new RoutedEventHandler((_, e) => { trace.Add("child"); Require(ReferenceEquals(e.OriginalSource, child)); e.Source = replacement; }));
            parent.AddHandler(ev, new RoutedEventHandler((_, e) => { trace.Add("parent"); Require(ReferenceEquals(e.OriginalSource, child)); e.Source = replacement; }));
            child.RaiseEvent(args);
            Equal(trace, strategy == RoutingStrategy.Bubble ? ["child", "parent"] : strategy == RoutingStrategy.Tunnel ? ["parent", "child"] : ["child"]);
            Require(ReferenceEquals(args.Source, replacement) && ReferenceEquals(args.OriginalSource, child));
            args.Source = null; parent.RaiseEvent(args);
            Require(ReferenceEquals(args.OriginalSource, child) && ReferenceEquals(args.Source, replacement));
            child.RaiseEvent(new RoutedEventArgs(new RoutedEvent("no handlers", strategy)));
        }
    }

    private delegate void CustomHandler(object sender, RoutedEventArgs args);
    private sealed class EqualSource { public override bool Equals(object? obj) => obj is EqualSource; public override int GetHashCode() => 0; }
    private sealed class Element : UIElement
    {
        public InvalidDataException? ThrowInputHook { get; set; }
        public void Add(UIElement child) => AddVisualChild(child);
        public void AddCustom(RoutedEvent ev, CustomHandler handler, Action<CustomHandler, object, RoutedEventArgs> callback) => AddTypedHandler(ev, handler, callback);
        protected override void OnKeyDown(KeyEventArgs e) { if (ThrowInputHook is { } failure) throw failure; }
    }
    private static void CheckCount(int actual, int expected) => Require(actual == expected);
    private static void Equal(IEnumerable<string> actual, IEnumerable<string> expected) => Require(actual.SequenceEqual(expected));
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Contract failed."); }
    private static void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private static void SameFailure(Action action, Exception expected) { try { action(); } catch (Exception actual) { Require(ReferenceEquals(actual, expected)); return; } throw new InvalidOperationException("Expected failure."); }
    private static void WrappedFailure(Action action, Exception expected) { try { action(); } catch (System.Reflection.TargetInvocationException actual) { Require(ReferenceEquals(actual.InnerException, expected)); return; } throw new InvalidOperationException("Expected reflection-wrapped failure."); }
}
