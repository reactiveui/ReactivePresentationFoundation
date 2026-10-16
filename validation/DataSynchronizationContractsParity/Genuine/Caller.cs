using System.Collections;
using System.Globalization;
using System.Runtime.Serialization;
using System.Text.Json;
using System.Windows.Data;

public static class Caller
{
    public static string Observe()
    {
        var rows = new List<object>();
        var original = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "", "en-US", "fr-FR", "tr-TR" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Record(culture + ":default", () => State(new ValueUnavailableException()));
                foreach (var message in new string?[] { null, "", "unavailable Ω\nline" })
                {
                    Record(culture + ":message:" + message, () => State(new ValueUnavailableException(message!)));
                    foreach (var inner in new Exception?[] { null, new ArgumentException("inner", "value") })
                        Record(culture + ":inner:" + message + ":" + (inner is null), () => State(new ValueUnavailableException(message!, inner!)));
                }
            }
            Record("serialize-roundtrip", () =>
            {
                var value = new ValueUnavailableException("saved", new Exception("inner")) { HelpLink = "https://example.org", Source = "consumer" };
                value.Data["key"] = "value";
#pragma warning disable SYSLIB0050, SYSLIB0051
                var info = new SerializationInfo(typeof(ValueUnavailableException), new FormatterConverter());
                value.GetObjectData(info, default);
                var restored = new Derived(info, default);
#pragma warning restore SYSLIB0050, SYSLIB0051
                return State(restored);
            });
            Record("serialize-null", () => { try { _ = new Derived(null!, default); return "none"; } catch (Exception ex) { return Failure(ex); } });
            Record("serialize-missing", () =>
            {
#pragma warning disable SYSLIB0050
                var info = new SerializationInfo(typeof(ValueUnavailableException), new FormatterConverter());
#pragma warning restore SYSLIB0050
                try { _ = new Derived(info, default); return "none"; } catch (Exception ex) { return Failure(ex); }
            });
            foreach (var write in new[] { false, true })
            {
                Record("delegate-consumer:" + write, () =>
                {
                    IEnumerable collection = new List<int> { 1, 2, 3 };
                    var context = new object(); var trace = new List<string>(); var total = 0;
                    CollectionSynchronizationCallback first = (c, s, a, w) => { trace.Add($"{ReferenceEquals(c, collection)}:{ReferenceEquals(s, context)}:{w}"); lock (s) { a(); } };
                    CollectionSynchronizationCallback second = (c, s, a, w) => trace.Add("second");
                    var combined = first + second;
                    combined(collection, context, () => { foreach (int value in collection) total += value; }, write);
                    combined -= second; combined!(collection, context, () => total++, write);
                    return new { trace, total };
                });
            }
            Record("delegate-null", () => { var count = 0; CollectionSynchronizationCallback callback = (c, s, a, w) => { if (c is null && s is null && a is null && !w) count++; }; callback(null!, null!, null!, false); return count; });
            Record("delegate-exception", () => { var sentinel = new InvalidOperationException("sentinel"); CollectionSynchronizationCallback callback = (_, _, a, _) => a(); try { callback(null!, null!, () => throw sentinel, true); return false; } catch (Exception ex) { return ReferenceEquals(ex, sentinel); } });
            Record("delegate-begin", () => { CollectionSynchronizationCallback callback = (_, _, _, _) => { }; try { callback.BeginInvoke(null!, null!, null!, false, null!, null!); return "none"; } catch (Exception ex) { return Failure(ex); } });
            Record("delegate-end", () => { CollectionSynchronizationCallback callback = (_, _, _, _) => { }; try { callback.EndInvoke(null!); return "none"; } catch (Exception ex) { return Failure(ex); } });
        }
        finally { CultureInfo.CurrentCulture = original; }
        return JsonSerializer.Serialize(rows);
        void Record(string key, Func<object> action) { try { rows.Add(new { key, value = action() }); } catch (Exception ex) { rows.Add(new { key, failure = ex.ToString() }); } }
    }
    private static object State(Exception value) => new { message = value.Message, value.HResult, innerType = value.InnerException?.GetType().FullName, innerMessage = value.InnerException?.Message, value.HelpLink, value.Source, data = value.Data["key"], target = value.TargetSite?.Name, stack = value.StackTrace, baseMessage = value.GetBaseException().Message };
    private static string Failure(Exception value) => value.GetType().FullName + ":" + (value is ArgumentException argument ? argument.ParamName : "");
    private sealed class Derived(SerializationInfo info, StreamingContext context) : ValueUnavailableException(info, context);
}
