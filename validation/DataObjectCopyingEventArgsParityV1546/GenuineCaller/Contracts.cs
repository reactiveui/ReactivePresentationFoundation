using System.Reflection;
using System.Windows;

public static class DataObjectCopyingEventArgsReferenceCaller
{
    private static readonly MethodInfo DispatchMethod = typeof(DataObjectCopyingEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); }
    public static void Construction()
    {
        Check(typeof(DataObjectCopyingEventArgs).IsSealed && typeof(DataObjectCopyingEventArgs).BaseType == typeof(DataObjectEventArgs), "sealed base contract");
        Check(typeof(DataObjectCopyingEventArgs).GetConstructors().Single().GetParameters().Select(p => p.Name).SequenceEqual(new[] { "dataObject", "isDragDrop" }), "canonical constructor");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override slot");
        Check(typeof(DataObjectCopyingEventArgs).GetProperty("DataObject")!.SetMethod is null, "read-only payload");
        foreach (var drag in new[] { false, true })
        {
            foreach (var data in new IDataObject[] { new DataObject(), new UnreadableDataObject() })
            {
                var e = new DataObjectCopyingEventArgs(data, drag);
                Check(ReferenceEquals(e.DataObject, data) && e.IsDragDrop == drag && !e.CommandCancelled, "payload and base flags");
                Check(e.Source is null && e.OriginalSource is null && !e.Handled, "base routed fields");
                var routed = e.RoutedEvent;
                Check(ReferenceEquals(routed, DataObject.CopyingEvent), "real owner identity");
                Check(routed.Name == "Copying" && routed.OwnerType == typeof(DataObject) && routed.HandlerType == typeof(DataObjectCopyingEventHandler) && routed.RoutingStrategy == RoutingStrategy.Bubble, "owner registration");
                Check(EventManager.GetRoutedEventsForOwner(typeof(DataObject)).Contains(routed), "owner event registration");
                var source = new object(); e.Source = source;
                Check(ReferenceEquals(e.Source, source) && ReferenceEquals(e.OriginalSource, source), "source state");
                e.CancelCommand(); e.CancelCommand(); e.Handled = true; e.Handled = false;
                Check(e.CommandCancelled && !e.Handled && ReferenceEquals(e.DataObject, data), "sticky independent cancellation");
            }
            try { _ = new DataObjectCopyingEventArgs(null!, drag); throw new InvalidOperationException("missing null failure"); }
            catch (ArgumentNullException ex) { Check(ex.ParamName == "dataObject", "null parameter name"); }
        }
        var invoke = typeof(DataObjectCopyingEventHandler).GetMethod("Invoke")!;
        Check(invoke.ReturnType == typeof(void) && invoke.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "sender", "e" }), "delegate signature");
        foreach (var parameter in invoke.GetParameters().Concat(DispatchMethod.GetParameters()).Concat(typeof(DataObjectCopyingEventArgs).GetConstructors().Single().GetParameters()).Where(p => !p.ParameterType.IsValueType))
            Check(new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown, "oblivious parameters");
    }
    public static void Dispatch()
    {
        var e = new DataObjectCopyingEventArgs(new UnreadableDataObject(), true);
        var invoke = DispatchMethod.CreateDelegate<Action<DataObjectCopyingEventArgs, Delegate, object?>>();
        var sender = new object(); var calls = 0;
        DataObjectCopyingEventHandler first = (s, a) => { Check(ReferenceEquals(s, sender) && ReferenceEquals(a, e), "dispatch identities"); calls++; a.Handled = true; a.CancelCommand(); };
        DataObjectCopyingEventHandler second = (_, a) => { Check(calls == 1 && a.Handled && a.CommandCancelled, "multicast state and order"); calls++; };
        invoke(e, first + second, sender); Check(calls == 2, "multicast count");
        invoke(e, new DataObjectCopyingEventHandler((s, a) => Check(s is null && ReferenceEquals(a, e), "null sender")), null);
        Expect<NullReferenceException>(() => invoke(e, null!, sender));
        Expect<InvalidCastException>(() => invoke(e, new RoutedEventHandler((_, _) => { }), sender));
        Expect<InvalidCastException>(() => invoke(e, new EventHandler<DataObjectCopyingEventArgs>((_, _) => { }), sender));
        var failure = new ApplicationException("handler failure");
        DataObjectCopyingEventHandler throwing = (_, _) => throw failure;
        DataObjectCopyingEventHandler unreachable = (_, _) => throw new InvalidOperationException("multicast continued after failure");
        try { invoke(e, throwing + unreachable, sender); throw new InvalidOperationException("missing failure"); }
        catch (ApplicationException ex) { Check(ReferenceEquals(ex, failure), "exception identity"); }
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private sealed class UnreadableDataObject : IDataObject
    {
        public object GetData(Type format) => throw new InvalidOperationException();
        public object GetData(string format) => throw new InvalidOperationException();
        public object GetData(string format, bool autoConvert) => throw new InvalidOperationException();
        public bool GetDataPresent(Type format) => throw new InvalidOperationException();
        public bool GetDataPresent(string format) => throw new InvalidOperationException();
        public bool GetDataPresent(string format, bool autoConvert) => throw new InvalidOperationException();
        public string[] GetFormats() => throw new InvalidOperationException();
        public string[] GetFormats(bool autoConvert) => throw new InvalidOperationException();
        public void SetData(Type format, object data) => throw new InvalidOperationException();
        public void SetData(object data) => throw new InvalidOperationException();
        public void SetData(string format, object data) => throw new InvalidOperationException();
        public void SetData(string format, object data, bool autoConvert) => throw new InvalidOperationException();
    }
}
