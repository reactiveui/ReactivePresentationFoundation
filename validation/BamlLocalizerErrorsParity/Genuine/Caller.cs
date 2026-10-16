using System.Text.Json;
using System.Windows.Markup.Localizer;
public static class Caller
{
    public static string Observe()
    {
        var rows = new List<object>();
        foreach (var error in Enum.GetValues<BamlLocalizerError>()) Record("enum:" + (int)error, () => new { name = error.ToString(), value = (int)error });
        Record("undefined", () => new { negative = ((BamlLocalizerError)(-1)).ToString(), maximum = ((BamlLocalizerError)int.MaxValue).ToString() });
        Record("delegate-null", () => { object? sender = new object(); BamlLocalizerErrorNotifyEventArgs? received = null; var count = 0; BamlLocalizerErrorNotifyEventHandler d = (s, e) => { sender = s; received = e; count++; }; d(null!, null!); return new { senderNull = sender is null, argsNull = received is null, count }; });
        Record("delegate-multicast", () => { var trace = new List<string>(); var sender = new object(); BamlLocalizerErrorNotifyEventHandler first = (s, e) => trace.Add("first:" + ReferenceEquals(sender, s) + ":" + (e is null)); BamlLocalizerErrorNotifyEventHandler second = (s, e) => trace.Add("second:" + ReferenceEquals(sender, s)); var combined = first + second; combined(sender, null!); combined -= second; combined!(sender, null!); return trace; });
        Record("eventargs-public-construction", () => new { publicConstructors = typeof(BamlLocalizerErrorNotifyEventArgs).GetConstructors().Length, construction = "Inaccessible; no genuine private construction or IL inspection" });
        Record("delegate-exception", () => { BamlLocalizerErrorNotifyEventHandler d = (_, _) => throw new ArgumentException("sentinel", "e"); try { d(null!, null!); } catch (ArgumentException ex) { return new { type = ex.GetType().FullName, ex.ParamName }; } throw new InvalidOperationException(); });
        return JsonSerializer.Serialize(rows);
        void Record(string key, Func<object> action) { try { rows.Add(new { key, value = action() }); } catch (Exception ex) { rows.Add(new { key, failure = ex.ToString() }); } }
    }
}
