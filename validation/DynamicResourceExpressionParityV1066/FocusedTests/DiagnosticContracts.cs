// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Xml.Linq;

/// <summary>Checks diagnostics against independent official XML source fixtures.</summary>
public class DiagnosticContracts
{
    /// <summary>A CLR property rejected by dynamic resource assignment.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Provides a reflected attached setter rejected by dynamic resource assignment.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="value">The assigned text.</param>
    public static void SetText(object target, string value)
    {
    }

    /// <summary>Checks all retained translations and independent formatting cultures.</summary>
    [Test]
    public void OfficialLocalizedDiagnostics()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "", "en-US", "cs", "de", "es", "fr-FR", "it", "ja", "ko", "pl", "pt-BR", "ru", "tr", "zh-Hans", "zh-Hant", "de-AT" })
            {
                foreach (var formatCulture in new[] { "en-US", "fr-FR" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(formatCulture);
                    var format = typeof(DynamicResourceExtension).Assembly.GetType("System.Windows.DynamicResourceResources", throwOnError: true)!
                        .GetMethod("Format", BindingFlags.Static | BindingFlags.NonPublic)!;
                    var numericArguments = new object[] { 1234.5m, 67.8m };
                    var formatted = (string)format.Invoke(null, new object[] { "MarkupExtensionDynamicOrBindingInCollection", numericArguments })!;
                    if (formatted != Expected(culture, "MarkupExtensionDynamicOrBindingInCollection", numericArguments))
                    {
                        throw new InvalidOperationException("Diagnostic formatting did not use CurrentCulture independently of CurrentUICulture.");
                    }

                    var extension = new DynamicResourceExtension();
                    Verify<InvalidOperationException>(() => extension.ProvideValue(null!), Expected(culture, "MarkupExtensionResourceKey"));
                    extension.ResourceKey = "key";
                    Verify<XamlParseException>(() => extension.ProvideValue(new Target(this, GetType().GetProperty(nameof(Text))!)),
                        Expected(culture, "MarkupExtensionDynamicOrBindingOnClrProp", nameof(DynamicResourceExtension), nameof(Text), nameof(DiagnosticContracts)));
                    Verify<XamlParseException>(() => extension.ProvideValue(new Target(this, GetType().GetMethod(nameof(SetText))!)),
                        Expected(culture, "MarkupExtensionDynamicOrBindingOnClrProp", nameof(DynamicResourceExtension), nameof(SetText), nameof(DiagnosticContracts)));
                    Verify<XamlParseException>(() => extension.ProvideValue(new Target(this, new List<object>())),
                        Expected(culture, "MarkupExtensionDynamicOrBindingInCollection", nameof(DynamicResourceExtension), "List`1"));
                    Verify<XamlParseException>(() => extension.ProvideValue(new Target(new List<object>(), null)),
                        Expected(culture, "MarkupExtensionDynamicOrBindingInCollection", nameof(DynamicResourceExtension), "List`1"));
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    private static string Expected(string culture, string key, params object[] args)
    {
        var language = culture switch { "" or "en-US" => "", "fr-FR" => "fr", "de-AT" => "de", _ => culture };
        var name = language.Length == 0 ? "Strings.resx.txt" : $"Strings.{language}.xlf";
        using var stream = typeof(DiagnosticContracts).Assembly.GetManifestResourceStream($"OfficialDynamicResource.{name}") ?? throw new InvalidOperationException(name);
        var xml = XDocument.Load(stream);
        var text = language.Length == 0
            ? xml.Descendants("data").Single(element => (string?)element.Attribute("name") == key).Element("value")!.Value
            : xml.Descendants().Single(element => element.Name.LocalName == "trans-unit" && (string?)element.Attribute("id") == key).Elements().Single(element => element.Name.LocalName == "target").Value;
        return string.Format(CultureInfo.CurrentCulture, text, args);
    }

    private static void Verify<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (Exception error)
        {
            if (error.GetType() != typeof(T) || error.Message != message || error is ArgumentException { ParamName: not null })
            {
                throw new InvalidOperationException($"Expected {typeof(T)}: {message}; received {error.GetType()}: {error.Message}", error);
            }

            return;
        }

        throw new InvalidOperationException($"Expected {typeof(T)}: {message}");
    }

    private sealed class Target(object instance, object? property) : IServiceProvider, IProvideValueTarget
    {
        public object TargetObject => instance;
        public object TargetProperty => property!;
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ? this : null;
    }
}
