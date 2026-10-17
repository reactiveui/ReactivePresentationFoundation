using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Net.Cache;
using System.Text.Json;
using System.Windows.Media;

public static class RequestCachePolicyConverterReferenceCalls
{
    public static string Availability() => JsonSerializer.Serialize(new[] { Capture("construct", () => new RequestCachePolicyConverter().GetType().FullName), Capture("parse", () => Describe(new RequestCachePolicyConverter().ConvertFromInvariantString("Default"))) });

    public static string Run()
    {
        var rows = new List<object>();
        var c = new RequestCachePolicyConverter();
        foreach (var locale in new[] { "en-US", "fr-FR", "de-DE", "tr-TR", "ja-JP", "" })
        {
            var culture = CultureInfo.GetCultureInfo(locale);
            // Keep UI resources in English while varying the supplied conversion culture.
            using var scope = new CultureScope(culture);
            foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(InstanceDescriptor), typeof(RequestCachePolicy), typeof(HttpRequestCachePolicy) })
            {
                Add("from/" + type, () => c.CanConvertFrom(null, type!));
                Add("to/" + type, () => c.CanConvertTo(null, type!));
            }
            foreach (var input in new object?[] { null, 42, new object(), new InstanceDescriptor(null, null), "", " ", "Default", "default", " ReVaLiDaTe ", "CacheOnly", "CacheIfAvailable", "CacheOrNextCacheOnly", "Refresh", "NoCacheNoStore", "Reload", "BypassCache", "0", "8", "-1", "9", "2147483648", "Unknown", "Default, Reload", "1,2", "1.0", "１" })
                Add("parse/" + input?.GetType().FullName + "/" + input, () => Describe(c.ConvertFrom(null, culture, input!)));
            foreach (var level in Enum.GetValues<HttpRequestCacheLevel>())
                Conversions(new HttpRequestCachePolicy(level), "http/" + level);
            foreach (var level in Enum.GetValues<RequestCacheLevel>())
                Conversions(new RequestCachePolicy(level), "request/" + level);
            Conversions(null, "null");
            Conversions(42, "integer");
            Conversions("Default", "text");
            Add("invariant-from", () => Describe(c.ConvertFromInvariantString("reload")));
            Add("invariant-to", () => c.ConvertToInvariantString(new HttpRequestCachePolicy(HttpRequestCacheLevel.Refresh)));
            Add("valid", () => c.IsValid("Default"));
            Add("invalid", () => c.IsValid("bad"));
            Add("properties", () => c.GetPropertiesSupported());
            Add("standard-values", () => c.GetStandardValuesSupported());
            void Add(string id, Func<object?> action) => rows.Add(Capture(locale + "/" + id, action));
            void Conversions(object? value, string id)
            {
                foreach (var destination in new Type?[] { typeof(string), typeof(InstanceDescriptor), typeof(int), null })
                    Add(id + "/" + destination, () => Describe(c.ConvertTo(null, culture, value, destination!)));
            }
        }
        foreach (var ui in new[] { "", "fr-FR", "fr-CA", "tr-TR", "tr-CY" })
        {
            using var scope = new CultureScope(CultureInfo.InvariantCulture);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(ui);
            rows.Add(Capture("ui/" + ui, () => c.ConvertFrom(null, null, 42)));
        }
        return JsonSerializer.Serialize(rows);
    }

    private static object? Describe(object? value) => value switch
    {
        HttpRequestCachePolicy policy => new { type = policy.GetType().FullName, level = policy.Level.ToString() },
        RequestCachePolicy policy => new { type = policy.GetType().FullName, level = policy.Level.ToString() },
        InstanceDescriptor descriptor => new { type = typeof(InstanceDescriptor).FullName, member = descriptor.MemberInfo?.ToString(), arguments = descriptor.Arguments.Cast<object>().Select(v => v.ToString()).ToArray(), complete = descriptor.IsComplete },
        _ => value,
    };

    private static object Capture(string id, Func<object?> action)
    {
        try { return new { id, value = action(), error = (object?)null }; }
        catch (Exception e) { return new { id, value = (object?)null, error = (object)new { type = e.GetType().FullName, e.Message, e.HResult, parameter = (e as ArgumentException)?.ParamName } }; }
    }

    private sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo original = CultureInfo.CurrentCulture;
        private readonly CultureInfo originalUi = CultureInfo.CurrentUICulture;
        public CultureScope(CultureInfo culture) { CultureInfo.CurrentCulture = culture; CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US"); }
        public void Dispose() { CultureInfo.CurrentCulture = original; CultureInfo.CurrentUICulture = originalUi; }
    }
}
