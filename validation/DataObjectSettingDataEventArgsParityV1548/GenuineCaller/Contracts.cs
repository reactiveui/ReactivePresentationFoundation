using System.Reflection;
using System.Windows;

public static class DataObjectSettingDataEventArgsReferenceCaller
{
    private static readonly MethodInfo DispatchMethod = typeof(DataObjectSettingDataEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Verify() { Construction(); Dispatch(); }
    public static void Construction()
    {
        var type = typeof(DataObjectSettingDataEventArgs);
        Check(type.IsSealed && type.BaseType == typeof(DataObjectEventArgs), "sealed data-object event args");
        var constructor = type.GetConstructor(new[] { typeof(IDataObject), typeof(string) })!;
        Check(type.GetConstructors().Length == 1 && constructor.GetParameters().Select(p => p.Name).SequenceEqual(new[] { "dataObject", "format" }), "constructor contract");
        Check(DispatchMethod.IsFamily && DispatchMethod.IsVirtual && DispatchMethod.GetBaseDefinition().DeclaringType == typeof(RoutedEventArgs), "protected override");
        foreach (var name in new[] { "DataObject", "Format" }) Check(type.GetProperty(name)!.SetMethod is null, "read-only payload");
        foreach (var p in constructor.GetParameters().Concat(DispatchMethod.GetParameters()).Concat(typeof(DataObjectSettingDataEventHandler).GetMethod("Invoke")!.GetParameters()))
            Check(new NullabilityInfoContext().Create(p).ReadState == NullabilityState.Unknown, "oblivious parameters");
        var data = new ArbitraryDataObject();
        foreach (var format in new[] { "", "Text", "custom/unicode-λ-😀", "\0\r\n", new string('x', 4096) })
        {
            var e = new DataObjectSettingDataEventArgs(data, format);
            Check(ReferenceEquals(e.DataObject, data) && ReferenceEquals(e.Format, format), "payload reference identity");
            Check(ReferenceEquals(e.RoutedEvent, DataObject.SettingDataEvent) && !e.IsDragDrop && !e.CommandCancelled && !e.Handled && e.Source is null && e.OriginalSource is null, "initial inherited state");
            Check(e.RoutedEvent.OwnerType == typeof(DataObject) && e.RoutedEvent.HandlerType == typeof(DataObjectSettingDataEventHandler) && e.RoutedEvent.RoutingStrategy == RoutingStrategy.Bubble, "real owner event");
            e.CancelCommand(); e.CancelCommand(); e.Handled = true; e.Source = new object();
            Check(e.CommandCancelled && ReferenceEquals(e.DataObject, data) && ReferenceEquals(e.Format, format) && !e.IsDragDrop, "sticky cancel and independent payload");
        }
        NullParameter(() => new DataObjectSettingDataEventArgs(null!, ""), "dataObject");
        NullParameter(() => new DataObjectSettingDataEventArgs(data, null!), "format");
        NullParameter(() => new DataObjectSettingDataEventArgs(null!, null!), "dataObject");
    }
    public static void Dispatch()
    {
        var e = new DataObjectSettingDataEventArgs(new ArbitraryDataObject(), "");
        var invoke = DispatchMethod.CreateDelegate<Action<DataObjectSettingDataEventArgs, Delegate, object?>>();
        var sender = new object(); var calls = 0;
        DataObjectSettingDataEventHandler first = (s, a) => { Check(ReferenceEquals(s, sender) && ReferenceEquals(a, e), "dispatch identity"); calls++; a.CancelCommand(); a.Handled = true; };
        DataObjectSettingDataEventHandler second = (_, a) => { Check(calls == 1 && a.CommandCancelled && a.Handled, "shared multicast state"); calls++; };
        invoke(e, first + second, sender); Check(calls == 2, "multicast count");
        invoke(e, new DataObjectSettingDataEventHandler((s, a) => Check(s is null && ReferenceEquals(a, e), "null sender")), null);
        Expect<NullReferenceException>(() => invoke(e, null!, sender));
        Expect<InvalidCastException>(() => invoke(e, new RoutedEventHandler((_, _) => { }), sender));
        Expect<InvalidCastException>(() => invoke(e, new EventHandler<DataObjectSettingDataEventArgs>((_, _) => { }), sender));
        Expect<InvalidCastException>(() => invoke(e, new Action(() => { }), sender));
        var failure = new ApplicationException("handler failure"); var later = false;
        DataObjectSettingDataEventHandler throwing = (_, _) => throw failure;
        DataObjectSettingDataEventHandler tail = (_, _) => later = true;
        try { invoke(e, throwing + tail, sender); throw new InvalidOperationException("missing failure"); }
        catch (ApplicationException ex) { Check(ReferenceEquals(ex, failure) && !later, "exception identity and short circuit"); }
    }
    private static void NullParameter(Action action, string parameter)
    {
        try { action(); } catch (ArgumentNullException ex) { Check(ex.ParamName == parameter, "null validation order"); return; }
        throw new InvalidOperationException("Expected null rejection");
    }
    private static void Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    private sealed class ArbitraryDataObject : IDataObject
    {
        public object GetData(Type format) => throw new InvalidOperationException("Unexpected producer access");
        public object GetData(string format) => throw new InvalidOperationException("Unexpected producer access");
        public object GetData(string format, bool autoConvert) => throw new InvalidOperationException("Unexpected producer access");
        public bool GetDataPresent(Type format) => throw new InvalidOperationException("Unexpected producer access");
        public bool GetDataPresent(string format) => throw new InvalidOperationException("Unexpected producer access");
        public bool GetDataPresent(string format, bool autoConvert) => throw new InvalidOperationException("Unexpected producer access");
        public string[] GetFormats() => throw new InvalidOperationException("Unexpected format enumeration");
        public string[] GetFormats(bool autoConvert) => throw new InvalidOperationException("Unexpected format enumeration");
        public void SetData(Type format, object data) => throw new InvalidOperationException("Unexpected producer access");
        public void SetData(object data) => throw new InvalidOperationException("Unexpected producer access");
        public void SetData(string format, object data) => throw new InvalidOperationException("Unexpected producer access");
        public void SetData(string format, object data, bool autoConvert) => throw new InvalidOperationException("Unexpected producer access");
    }
}
