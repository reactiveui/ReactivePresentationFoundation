using System.Reflection;
using System.Windows;
using System.Windows.Controls;

public static class ToolTipEventArgsReferenceCaller
{
    private static readonly ConstructorInfo Constructor = typeof(ToolTipEventArgs).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null)!;
    private static readonly MethodInfo DispatchMethod = typeof(ToolTipEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static ToolTipEventArgs New(bool opening) => (ToolTipEventArgs)Constructor.Invoke(new object[] { opening });
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); AttachedHandlers(); }
    public static void Construction()
    {
        Check(typeof(ToolTipEventArgs).IsSealed && typeof(ToolTipEventArgs).BaseType == typeof(RoutedEventArgs), "sealed routed args");
        Check(Constructor.IsAssembly && Constructor.GetParameters()[0].Name == "opening" && typeof(ToolTipEventArgs).GetConstructors().Length == 0, "internal canonical constructor");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override slot");
        foreach (var opening in new[] { true, false })
        {
            var e = New(opening);
            var routedEvent = opening ? ToolTipService.ToolTipOpeningEvent : ToolTipService.ToolTipClosingEvent;
            Check(ReferenceEquals(e.RoutedEvent, routedEvent) && e.Source is null && e.OriginalSource is null && !e.Handled, "canonical owner identity and initial state");
            Check(routedEvent.Name == (opening ? "ToolTipOpening" : "ToolTipClosing") && routedEvent.OwnerType == typeof(ToolTipService) && routedEvent.HandlerType == typeof(ToolTipEventHandler) && routedEvent.RoutingStrategy == RoutingStrategy.Direct, "registration metadata");
            Check(EventManager.GetRoutedEventsForOwner(typeof(ToolTipService)).Contains(routedEvent), "registered owner");
        }
        var invoke = typeof(ToolTipEventHandler).GetMethod("Invoke")!;
        Check(invoke.ReturnType == typeof(void) && invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "delegate signature");
        foreach (var p in invoke.GetParameters().Concat(DispatchMethod.GetParameters()))
            Check(new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown, "oblivious canonical parameters");
    }
    public static void Dispatch()
    {
        var e = New(true);
        var invoke = DispatchMethod.CreateDelegate<Action<ToolTipEventArgs, Delegate, object?>>();
        var sender = new object(); var calls = 0;
        ToolTipEventHandler first = (s, a) => { Check(ReferenceEquals(s, sender) && ReferenceEquals(a, e), "dispatch identities"); calls++; a.Handled = true; };
        ToolTipEventHandler second = (_, a) => { Check(calls == 1 && a.Handled, "multicast order"); calls++; };
        invoke(e, first + second, sender); Check(calls == 2, "multicast count");
        invoke(e, new ToolTipEventHandler((s, a) => Check(s is null && ReferenceEquals(a, e), "null sender")), null);
        Expect<NullReferenceException>(() => invoke(e, null!, sender));
        Expect<InvalidCastException>(() => invoke(e, new RoutedEventHandler((_, _) => { }), sender));
        Expect<InvalidCastException>(() => invoke(e, new EventHandler<ToolTipEventArgs>((_, _) => { }), sender));
        var failure = new ApplicationException("handler failure");
        try { invoke(e, new ToolTipEventHandler((_, _) => throw failure), sender); throw new InvalidOperationException("missing failure"); }
        catch (ApplicationException ex) { Check(ReferenceEquals(ex, failure), "exception identity"); }
    }
    public static void AttachedHandlers()
    {
        foreach (var opening in new[] { true, false })
        {
            Action<DependencyObject, ToolTipEventHandler> add = opening ? ToolTipService.AddToolTipOpeningHandler : ToolTipService.AddToolTipClosingHandler;
            Action<DependencyObject, ToolTipEventHandler> remove = opening ? ToolTipService.RemoveToolTipOpeningHandler : ToolTipService.RemoveToolTipClosingHandler;
            foreach (var element in new DependencyObject[] { new UIElement(), new ContentElement() })
            {
                var calls = 0;
                ToolTipEventHandler handler = (sender, e) => { Check(ReferenceEquals(sender, element) && ReferenceEquals(e.RoutedEvent, opening ? ToolTipService.ToolTipOpeningEvent : ToolTipService.ToolTipClosingEvent), "route identities"); calls++; };
                void Raise() { if (element is UIElement visual) visual.RaiseEvent(New(opening)); else ((ContentElement)element).RaiseEvent(New(opening)); }
                remove(element, handler); add(element, handler); Raise(); Check(calls == 1, "attached add");
                remove(element, handler); Raise(); Check(calls == 1, "attached remove");
                Expect<ArgumentNullException>(() => add(element, null!));
                Expect<ArgumentNullException>(() => remove(element, null!));
            }
            ToolTipEventHandler empty = (_, _) => { };
            foreach (var operation in new[] { add, remove })
            {
                try { operation(null!, empty); throw new InvalidOperationException("missing null failure"); }
                catch (ArgumentNullException ex) { Check(ex.ParamName == "d", "canonical internal element parameter"); }
                Expect<ArgumentNullException>(() => operation(null!, null!));
                Expect<ArgumentException>(() => operation(new DependencyObject(), empty));
                Expect<ArgumentException>(() => operation(new DependencyObject(), null!));
            }
        }
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}
