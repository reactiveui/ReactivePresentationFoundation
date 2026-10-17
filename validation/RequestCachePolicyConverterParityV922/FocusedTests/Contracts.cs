using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Net.Cache;
using System.Text.Json;
using System.Windows.Media;

public sealed class Contracts
{
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Contract failed."); }
    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T e) { return e; }
        throw new InvalidOperationException("Expected " + typeof(T));
    }

    [Test]
    public void CompleteConversionBranches()
    {
        var c = new RequestCachePolicyConverter();
        Require(c.CanConvertFrom(null, typeof(string)));
        Require(!c.CanConvertFrom(null, typeof(InstanceDescriptor)));
        Require(!c.CanConvertFrom(null, null!));
        Require(c.CanConvertTo(null, typeof(string)));
        Require(c.CanConvertTo(null, typeof(InstanceDescriptor)));
        Require(!c.CanConvertTo(null, typeof(int)));
        Require(!c.CanConvertTo(null, null!));
        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
        {
            foreach (var level in Enum.GetValues<HttpRequestCacheLevel>())
            {
                var policy = (HttpRequestCachePolicy)c.ConvertFrom(null, culture, " " + level.ToString().ToLowerInvariant() + " ")!;
                Require(policy.Level == level);
                Require((string)c.ConvertTo(null, culture, policy, typeof(string))! == level.ToString());
                var descriptor = (InstanceDescriptor)c.ConvertTo(null, culture, policy, typeof(InstanceDescriptor))!;
                // WPF requests a nonexistent copy constructor. Preserve its null member, rather than repairing it.
                Require(descriptor.MemberInfo is null && descriptor.IsComplete);
                Require(descriptor.Arguments.Count == 1 && descriptor.Arguments.Cast<object>().Single().Equals(level));
                Require(descriptor.Invoke() is null);
                Throws<NotSupportedException>(() => c.ConvertTo(null, culture, policy, typeof(int)));
            }
            foreach (var level in Enum.GetValues<RequestCacheLevel>())
            {
                var policy = new RequestCachePolicy(level);
                Require((string)c.ConvertTo(null, culture, policy, typeof(string))! == level.ToString());
                var descriptor = (InstanceDescriptor)c.ConvertTo(null, culture, policy, typeof(InstanceDescriptor))!;
                Require(descriptor.MemberInfo is null && descriptor.Arguments.Cast<object>().Single().Equals(level));
                Throws<NotSupportedException>(() => c.ConvertTo(null, culture, policy, typeof(int)));
            }
            Require(((HttpRequestCachePolicy)c.ConvertFrom(null, culture, "8")!).Level == HttpRequestCacheLevel.Refresh);
            Throws<ArgumentException>(() => c.ConvertFrom(null, culture, "Unknown"));
            Throws<ArgumentException>(() => c.ConvertFrom(null, culture, ""));
            Throws<ArgumentOutOfRangeException>(() => c.ConvertFrom(null, culture, "-1"));
            Throws<OverflowException>(() => c.ConvertFrom(null, culture, "2147483648"));
        }
        Throws<NotSupportedException>(() => c.ConvertFrom(null, null, null!));
        var bad = Throws<ArgumentException>(() => c.ConvertFrom(null, null, 42));
        Require(bad.ParamName == "value");
        Throws<ArgumentException>(() => c.ConvertFrom(null, null, new InstanceDescriptor(null, null)));
        foreach (var value in new object?[] { null, "Default", 42 })
        {
            Throws<NotSupportedException>(() => c.ConvertTo(null, null, value, typeof(string)));
            Throws<NotSupportedException>(() => c.ConvertTo(null, null, value, typeof(InstanceDescriptor)));
            Require(Throws<ArgumentNullException>(() => c.ConvertTo(null, null, value, null!)).ParamName == "destinationType");
        }
        Require(c.IsValid("Default") && !c.IsValid("bad"));
        Require(!c.GetPropertiesSupported() && !c.GetStandardValuesSupported());
        Require((string)c.ConvertToInvariantString(c.ConvertFromInvariantString("Reload"))! == "Reload");
    }

    [Test]
    public void LocalizedMessagesAndParentFallback()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var (locale, message) in new[]
            {
                ("", "The object passed to 'ConvertFrom' is not a valid type."),
                ("fr-FR", "Type de l'objet transmis à 'ConvertFrom' non valide."),
                ("fr-CA", "Type de l'objet transmis à 'ConvertFrom' non valide."),
                ("tr-TR", "'ConvertFrom' öğesine geçirilen nesne geçerli türde değil."),
                ("tr-CY", "'ConvertFrom' öğesine geçirilen nesne geçerli türde değil."),
            })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                var error = Throws<ArgumentException>(() => new RequestCachePolicyConverter().ConvertFrom(null, CultureInfo.GetCultureInfo("en-US"), 42));
                Require(error.ParamName == "value" && error.Message.StartsWith(message, StringComparison.Ordinal));
            }
        }
        finally { CultureInfo.CurrentUICulture = original; }
    }

    [Test]
    public void GenuineReferenceCompiledCallerExercisesActualActor()
    {
        using var available = JsonDocument.Parse(RequestCachePolicyConverterReferenceCalls.Availability());
        Require(available.RootElement.EnumerateArray().All(r => r.GetProperty("error").ValueKind == JsonValueKind.Null));
        using var rows = JsonDocument.Parse(RequestCachePolicyConverterReferenceCalls.Run());
        Require(rows.RootElement.GetArrayLength() > 500);
        Require(rows.RootElement.EnumerateArray().Any(r => r.GetProperty("error").ValueKind != JsonValueKind.Null));
    }
}
