using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Xml.Linq;

public static class ResourceExpressionConverterReferenceCaller
{
    public static void VerifyAll()
    {
        VerifyCapabilities();
        VerifyConversions();
        VerifyValidation();
        VerifyCultures();
        VerifyDiscovery();
    }

    public static void VerifyCapabilities()
    {
        TypeConverter converter = new DerivedConverter();
        var context = new UnusedContext();
        Type?[] sourceTypes = [null, typeof(object), typeof(string), typeof(int), typeof(MarkupExtension), typeof(DynamicResourceExtension), Expression("key").GetType()];
        foreach (var type in sourceTypes)
        {
            Check(!converter.CanConvertFrom(context, type!), "Resource expressions cannot be created by type conversion.");
            Check(!converter.CanConvertFrom(type!), "The convenience overload must use the same conversion contract.");
        }

        foreach (var type in new[] { typeof(MarkupExtension), typeof(DynamicResourceExtension), typeof(object), typeof(string), typeof(InstanceDescriptor), typeof(int) })
        {
            var expected = type == typeof(MarkupExtension);
            Check(converter.CanConvertTo(context, type) == expected, "Only the exact MarkupExtension destination is supported.");
            Check(converter.CanConvertTo(type) == expected, "Convenience capability overload differs.");
        }

        Throws<ArgumentNullException>(() => converter.CanConvertTo(context, null!), "destinationType");
        Throws<ArgumentNullException>(() => converter.CanConvertTo(null!), "destinationType");
    }

    public static void VerifyConversions()
    {
        var converter = new DerivedConverter();
        object[] keys = [new object(), new HostileKey(), typeof(ResourceExpressionConverterReferenceCaller), "opaque key", 42, DependencyProperty.UnsetValue];
        foreach (var key in keys)
        {
            var original = new DynamicResourceExtension(key);
            var expression = original.ProvideValue(null!);
            Check(expression.GetType().FullName == "System.Windows.ResourceReferenceExpression", "The fixture must use the real expression returned by ProvideValue.");
            original.ResourceKey = new object();
            var first = (DynamicResourceExtension)converter.ConvertTo(new UnusedContext(), CultureInfo.GetCultureInfo("tr-TR"), expression, typeof(MarkupExtension));
            var second = (DynamicResourceExtension)converter.ConvertTo(expression, typeof(MarkupExtension))!;
            Check(ReferenceEquals(first.ResourceKey, key) && ReferenceEquals(second.ResourceKey, key), "Conversion must preserve the captured key reference.");
            Check(!ReferenceEquals(first, second) && !ReferenceEquals(first, original), "Each conversion must return a new extension.");
            first.ResourceKey = new object();
            var third = (DynamicResourceExtension)converter.ConvertTo(null!, null!, expression, typeof(MarkupExtension));
            Check(ReferenceEquals(third.ResourceKey, key), "Editing a converted extension must not alter the expression.");
            var roundTrip = second.ProvideValue(null!);
            var restored = (DynamicResourceExtension)converter.ConvertTo(roundTrip, typeof(MarkupExtension))!;
            Check(!ReferenceEquals(roundTrip, expression) && ReferenceEquals(restored.ResourceKey, key), "A converted extension must recreate a fresh real expression with the same key.");
        }
    }

    public static void VerifyValidation()
    {
        var converter = new ResourceReferenceExpressionConverter();
        var context = new UnusedContext();
        object?[] invalidValues = [null, "text", 17, new object(), new DynamicResourceExtension("key"), new HostileKey()];
        Type?[] destinations = [null, typeof(MarkupExtension), typeof(string), typeof(DynamicResourceExtension)];
        foreach (var value in invalidValues)
        foreach (var destination in destinations)
        {
            var failure = Throws<ArgumentException>(() => converter.ConvertTo(context, CultureInfo.InvariantCulture, value!, destination!), null);
            Check(failure.GetType() == typeof(ArgumentException), "Wrong value validation must precede null destination validation.");
            Check(failure.Message == OfficialMessage(), "Wrong value diagnostic must match the canonical resource.");
        }

        var expression = Expression("actual expression");
        Throws<ArgumentNullException>(() => converter.ConvertTo(context, null!, expression, null!), "destinationType");
        foreach (var destination in new[] { typeof(string), typeof(object), typeof(int), typeof(DynamicResourceExtension), typeof(InstanceDescriptor) })
        {
            var expected = Capture(() => new ExpressionConverter().ConvertTo(context, null!, expression, destination));
            var actual = Capture(() => converter.ConvertTo(context, null!, expression, destination));
            SameException(expected, actual);
            Check(actual is NotSupportedException, "Unsupported expression serialization must preserve the base failure.");
        }

        foreach (var value in invalidValues.Append(expression))
        {
            var expected = Capture(() => new ExpressionConverter().ConvertFrom(context, CultureInfo.InvariantCulture, value!));
            var actual = Capture(() => converter.ConvertFrom(context, CultureInfo.InvariantCulture, value!));
            SameException(expected, actual);
            Check(actual is NotSupportedException, "ConvertFrom must retain ExpressionConverter behavior.");
        }
    }

    public static void VerifyCultures()
    {
        var oldCulture = CultureInfo.CurrentCulture;
        var oldUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "", "cs-CZ", "de-DE", "es-ES", "fr-FR", "it-IT", "ja-JP", "ko-KR", "pl-PL", "pt-BR", "ru-RU", "tr-TR", "zh-CN", "zh-TW", "fr-CA", "en-US" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                var converter = new ResourceReferenceExpressionConverter();
                var failure = Throws<ArgumentException>(() => converter.ConvertTo(new UnusedContext(), CultureInfo.GetCultureInfo("en-US"), null!, null!), null);
                Check(failure.Message == OfficialMessage(), "Wrong localized MustBeOfType diagnostic for " + culture);
                var expression = Expression(new HostileKey());
                var extension = (DynamicResourceExtension)converter.ConvertTo(null!, null!, expression, typeof(MarkupExtension));
                Check(extension.ResourceKey is HostileKey, "Conversion must remain culture independent.");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
            CultureInfo.CurrentUICulture = oldUiCulture;
        }
    }

    public static void VerifyDiscovery()
    {
        var key = new HostileKey();
        var expression = Expression(key);
        var converter = TypeDescriptor.GetConverter(expression);
        Check(converter.GetType() == typeof(ResourceReferenceExpressionConverter), "The real expression must advertise ResourceReferenceExpressionConverter.");
        Check(converter.CanConvertTo(typeof(MarkupExtension)), "TypeDescriptor converter must expose canonical serialization.");
        var extension = (DynamicResourceExtension)converter.ConvertTo(expression, typeof(MarkupExtension))!;
        Check(ReferenceEquals(extension.ResourceKey, key), "TypeDescriptor conversion must use the actual expression key.");
    }

    private static object Expression(object key) => new DynamicResourceExtension(key).ProvideValue(null!);

    private static string OfficialMessage()
    {
        var assembly = typeof(ResourceExpressionConverterReferenceCaller).Assembly;
        string? resource = null;
        for (var culture = CultureInfo.CurrentUICulture; !culture.Equals(CultureInfo.InvariantCulture); culture = culture.Parent)
        {
            var candidate = "OfficialResourceExpression.Strings." + culture.Name + ".xlf";
            if (assembly.GetManifestResourceNames().Contains(candidate))
            {
                resource = candidate;
                break;
            }
        }

        using var stream = assembly.GetManifestResourceStream(resource ?? "OfficialResourceExpression.Strings.resx.txt")!;
        var document = XDocument.Load(stream);
        var template = resource is null
            ? document.Descendants("data").Single(e => (string?)e.Attribute("name") == "MustBeOfType").Element("value")!.Value
            : document.Descendants().Single(e => e.Name.LocalName == "trans-unit" && (string?)e.Attribute("id") == "MustBeOfType").Elements().Single(e => e.Name.LocalName == "target").Value;
        return string.Format(CultureInfo.CurrentCulture, template, "value", "ResourceReferenceExpression");
    }

    private static void SameException(Exception expected, Exception actual)
    {
        // TypeConverter's protected exception factory interpolates the runtime converter name.
        var converterName = nameof(ExpressionConverter);
        var index = expected.Message.IndexOf(converterName, StringComparison.Ordinal);
        Check(index >= 0, "Base exception must name its converter.");
        var expectedMessage = string.Concat(expected.Message.AsSpan(0, index), nameof(ResourceReferenceExpressionConverter), expected.Message.AsSpan(index + converterName.Length));
        Check(expected.GetType() == actual.GetType() && expectedMessage == actual.Message, "Base exception type or message changed.");
        if (expected is ArgumentException argument) Check(argument.ParamName == ((ArgumentException)actual).ParamName, "Base exception parameter changed.");
    }

    private static Exception Capture(Action action)
    {
        try { action(); }
        catch (Exception exception) { return exception; }
        throw new InvalidOperationException("Expected conversion to throw.");
    }

    private static T Throws<T>(Action action, string? parameter) where T : ArgumentException
    {
        var failure = Capture(action);
        Check(failure is T, "Expected " + typeof(T).FullName + ", got " + failure.GetType().FullName);
        var typed = (T)failure;
        Check(typed.ParamName == parameter, "Unexpected exception parameter.");
        return typed;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    // Derivation is an ordinary SDK-compiled proof that the canonical class is unsealed.
    private sealed class DerivedConverter : ResourceReferenceExpressionConverter { }

    private sealed class HostileKey
    {
        public override bool Equals(object? obj) => throw new InvalidOperationException("The converter must not compare opaque keys.");
        public override int GetHashCode() => throw new InvalidOperationException("The converter must not hash opaque keys.");
        public override string ToString() => throw new InvalidOperationException("The converter must not stringify opaque keys.");
    }

    private sealed class UnusedContext : ITypeDescriptorContext
    {
        public IContainer Container => throw new InvalidOperationException("Context must remain unused.");
        public object Instance => throw new InvalidOperationException("Context must remain unused.");
        public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Context must remain unused.");
        public object GetService(Type serviceType) => throw new InvalidOperationException("Context must remain unused.");
        public void OnComponentChanged() => throw new InvalidOperationException("Context must remain unused.");
        public bool OnComponentChanging() => throw new InvalidOperationException("Context must remain unused.");
    }
}
