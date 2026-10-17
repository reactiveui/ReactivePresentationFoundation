using System.Reflection;
using System.Windows;

public static class DataObjectPastingEventArgsReferenceCaller
{
    public static void Verify() { Construction(); Mutation(); Dispatch(); ProductionData(); }
    private static void Check(bool condition) { if (!condition) throw new InvalidOperationException("Pasting contract failed"); }
    private static void Throws<T>(Action action, string? parameter = null) where T : Exception
    {
        try { action(); } catch (T error) when (error.GetType() == typeof(T))
        {
            if (error is ArgumentException argument) Check(argument.ParamName == parameter);
            return;
        }
        throw new InvalidOperationException("Expected " + typeof(T));
    }
    public static void Construction()
    {
        var data = new RecordingData();
        Throws<ArgumentNullException>(() => new DataObjectPastingEventArgs(null!, false, null!), "dataObject");
        Throws<ArgumentNullException>(() => new DataObjectPastingEventArgs(data, false, null!), "formatToApply");
        Throws<ArgumentException>(() => new DataObjectPastingEventArgs(data, false, ""));
        Check(data.Calls.Count == 0);
        data.Present = false;
        Throws<ArgumentException>(() => new DataObjectPastingEventArgs(data, false, "missing"));
        Check(data.Calls.SequenceEqual(new[] { "present:missing" }));
        data.Failure = new ApplicationException();
        Throws<ApplicationException>(() => new DataObjectPastingEventArgs(data, false, "x"));
        data.Failure = null; data.Present = true;
        foreach (var drag in new[] { false, true })
        {
            var e = new DataObjectPastingEventArgs(data, drag, "x");
            Check(ReferenceEquals(e.DataObject, data) && ReferenceEquals(e.SourceDataObject, data));
            Check(e.FormatToApply == "x" && e.IsDragDrop == drag && !e.CommandCancelled);
            Check(ReferenceEquals(e.RoutedEvent, DataObject.PastingEvent));
        }
    }
    public static void Mutation()
    {
        var source = new RecordingData();
        var e = new DataObjectPastingEventArgs(source, false, "initial");
        Throws<ArgumentNullException>(() => e.DataObject = null!, "value");
        Throws<ArgumentNullException>(() => e.FormatToApply = null!, "value");
        var replacement = new RecordingData();
        foreach (var formats in new string[][] { null!, Array.Empty<string>() })
        {
            replacement.Formats = formats;
            Throws<ArgumentException>(() => e.DataObject = replacement);
            Check(ReferenceEquals(e.DataObject, source) && e.FormatToApply == "initial");
        }
        replacement.Failure = new ApplicationException();
        Throws<ApplicationException>(() => e.DataObject = replacement);
        Check(ReferenceEquals(e.DataObject, source) && e.FormatToApply == "initial");
        replacement.Failure = null; replacement.Formats = new[] { "first", "second" };
        e.DataObject = replacement;
        Check(e.FormatToApply == "first" && ReferenceEquals(e.SourceDataObject, source));
        Check(replacement.Calls.All(call => call == "formats:False"));
        replacement.Present = false;
        Throws<ArgumentException>(() => e.FormatToApply = "missing");
        Check(e.FormatToApply == "first");
        replacement.Failure = new ApplicationException();
        Throws<ApplicationException>(() => e.FormatToApply = "throw");
        Check(e.FormatToApply == "first");
        replacement.Failure = null; replacement.Present = true;
        e.FormatToApply = "";
        Check(e.FormatToApply == "" && replacement.Calls.Last() == "present:");
        e.FormatToApply = "second";
        Check(e.FormatToApply == "second" && replacement.Calls.Last() == "present:second");
        replacement.Formats = new string[] { null! };
        e.DataObject = replacement;
        Check(e.FormatToApply == null && ReferenceEquals(e.DataObject, replacement));
        e.CancelCommand(); e.CancelCommand(); e.Handled = false;
        e.DataObject = source; e.FormatToApply = "after";
        Check(e.CommandCancelled && e.FormatToApply == "after");
    }
    public static void Dispatch()
    {
        var e = new DataObjectPastingEventArgs(new RecordingData(), false, "x");
        var method = typeof(DataObjectPastingEventArgs).GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var sender = new object(); int calls = 0;
        DataObjectPastingEventHandler handler = (s, args) => { Check(ReferenceEquals(sender, s) && ReferenceEquals(args, e)); calls++; args.CancelCommand(); };
        method.Invoke(e, new object?[] { handler, sender });
        method.Invoke(e, new object?[] { handler, sender });
        Check(calls == 2 && e.CommandCancelled);
        try { method.Invoke(e, new object?[] { (EventHandler)((_, _) => { }), sender }); throw new Exception(); }
        catch (TargetInvocationException error) { Check(error.InnerException is InvalidCastException); }
        try { method.Invoke(e, new object?[] { null, sender }); throw new Exception(); }
        catch (TargetInvocationException error) { Check(error.InnerException is NullReferenceException); }
    }
    public static void ProductionData()
    {
        var empty = new DataObject();
        Throws<ArgumentException>(() => new DataObjectPastingEventArgs(empty, false, "absent"));
        var data = new DataObject(); data.SetData("custom", "value");
        var e = new DataObjectPastingEventArgs(data, false, "custom");
        var next = new DataObject(); next.SetData("replacement", 42);
        Throws<ArgumentException>(() => e.DataObject = empty);
        Check(ReferenceEquals(e.DataObject, data) && e.FormatToApply == "custom");
        e.DataObject = next;
        Check(e.FormatToApply == next.GetFormats(false)[0] && ReferenceEquals(e.SourceDataObject, data));
        e.FormatToApply = "replacement";
        Check((int)e.DataObject.GetData("replacement") == 42);
    }
    private sealed class RecordingData : IDataObject
    {
        public List<string> Calls = new();
        public string[] Formats = new[] { "x" };
        public bool Present = true;
        public Exception? Failure;
        private void Record(string call) { Calls.Add(call); if (Failure != null) throw Failure; }
        public bool GetDataPresent(string format) { Record("present:" + format); return Present; }
        public bool GetDataPresent(string format, bool autoConvert) { Record("present-bool:" + autoConvert); return Present; }
        public bool GetDataPresent(Type format) => throw new NotSupportedException();
        public string[] GetFormats(bool autoConvert) { Record("formats:" + autoConvert); return Formats; }
        public string[] GetFormats() => throw new NotSupportedException();
        public object GetData(string format) => throw new NotSupportedException();
        public object GetData(string format, bool autoConvert) => throw new NotSupportedException();
        public object GetData(Type format) => throw new NotSupportedException();
        public void SetData(string format, object data) => throw new NotSupportedException();
        public void SetData(string format, object data, bool autoConvert) => throw new NotSupportedException();
        public void SetData(Type format, object data) => throw new NotSupportedException();
        public void SetData(object data) => throw new NotSupportedException();
    }
}
