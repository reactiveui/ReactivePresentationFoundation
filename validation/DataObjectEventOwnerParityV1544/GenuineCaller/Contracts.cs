using System.Reflection;
using System.Windows;

public static class DataObjectEventOwnerReferenceCaller
{
    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    public static void Verify() { Registration(); AttachedHandlers(); }

    public static void Registration()
    {
        var names = new[] { "Copying", "Pasting", "SettingData" };
        var events = new[] { DataObject.CopyingEvent, DataObject.PastingEvent, DataObject.SettingDataEvent };
        var handlers = new[] { typeof(DataObjectCopyingEventHandler), typeof(DataObjectPastingEventHandler), typeof(DataObjectSettingDataEventHandler) };
        Check(events.Distinct().Count() == 3, "distinct events");
        for (var i = 0; i < names.Length; i++)
        {
            var routedEvent = events[i];
            Check(routedEvent.Name == names[i] && routedEvent.OwnerType == typeof(DataObject), "owner identity");
            Check(routedEvent.RoutingStrategy == RoutingStrategy.Bubble && routedEvent.HandlerType == handlers[i], "event registration");
            Check(EventManager.GetRoutedEventsForOwner(typeof(DataObject)).Contains(routedEvent), "registered event");
            var field = typeof(DataObject).GetField(names[i] + "Event")!;
            Check(field.IsStatic && field.IsInitOnly && field.FieldType == typeof(RoutedEvent), "readonly field");
            foreach (var prefix in new[] { "Add", "Remove" })
            {
                var method = typeof(DataObject).GetMethod(prefix + names[i] + "Handler")!;
                Check(method.IsStatic && method.ReturnType == typeof(void), "static accessor");
                Check(method.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "element", "handler" }), "parameter names");
                Check(method.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(DependencyObject), handlers[i] }), "typed parameters");
                foreach (var parameter in method.GetParameters())
                    Check(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.NotNull, "canonical nonnullable signature");
            }
        }
    }

    public static void AttachedHandlers()
    {
        Exercise<DataObjectCopyingEventHandler>(DataObject.CopyingEvent, DataObject.AddCopyingHandler, DataObject.RemoveCopyingHandler,
            callback => (sender, e) => callback(sender, e), () => new DataObjectCopyingEventArgs(new DataObject("text"), false));
        Exercise<DataObjectPastingEventHandler>(DataObject.PastingEvent, DataObject.AddPastingHandler, DataObject.RemovePastingHandler,
            callback => (sender, e) => callback(sender, e), () => new DataObjectPastingEventArgs(new DataObject("text"), false, DataFormats.UnicodeText));
        Exercise<DataObjectSettingDataEventHandler>(DataObject.SettingDataEvent, DataObject.AddSettingDataHandler, DataObject.RemoveSettingDataHandler,
            callback => (sender, e) => callback(sender, e), () => new DataObjectSettingDataEventArgs(new DataObject("text"), DataFormats.UnicodeText));
    }

    private static void Exercise<T>(RoutedEvent routedEvent, Action<DependencyObject, T> add, Action<DependencyObject, T> remove,
        Func<Action<object, RoutedEventArgs>, T> wrap, Func<RoutedEventArgs> create) where T : Delegate
    {
        foreach (var element in new DependencyObject[] { new UIElement(), new ContentElement() })
        {
            var calls = new List<int>();
            var expected = create();
            void Raise()
            {
                if (element is UIElement visual) visual.RaiseEvent(expected);
                else ((ContentElement)element).RaiseEvent(expected);
            }
            var first = wrap((sender, e) =>
            {
                Check(ReferenceEquals(sender, element) && ReferenceEquals(e, expected), "real raise identities");
                Check(ReferenceEquals(e.RoutedEvent, routedEvent), "args event identity");
                calls.Add(1);
            });
            var second = wrap((_, _) => calls.Add(2));
            var multicast = (T)Delegate.Combine(first, second);
            remove(element, multicast);
            add(element, multicast); Raise();
            Check(calls.SequenceEqual(new[] { 1, 2 }), "multicast attached add");
            remove(element, multicast); Raise();
            Check(calls.SequenceEqual(new[] { 1, 2 }), "multicast attached remove");
            add(element, first); add(element, first); Raise();
            Check(calls.Count == 4, "duplicate add");
            remove(element, first); Raise(); Check(calls.Count == 5, "remove one occurrence");
            remove(element, first); Raise(); Check(calls.Count == 5, "remove last occurrence");
            Expect<ArgumentNullException>(() => add(element, null!));
            Expect<ArgumentNullException>(() => remove(element, null!));
        }
        foreach (var operation in new[] { add, remove })
        {
            foreach (var handler in new[] { wrap((_, _) => { }), null! })
            {
                try { operation(null!, handler); throw new InvalidOperationException("missing null failure"); }
                catch (ArgumentNullException ex) { Check(ex.ParamName == "d", "canonical internal parameter name"); }
                Expect<ArgumentException>(() => operation(new DependencyObject(), handler));
            }
        }
    }

    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}
