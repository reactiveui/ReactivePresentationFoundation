// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks dictionary-key conversion through the WPF XAML schema.</summary>
[NotInParallel]
public sealed class XamlDictionaryKeyConversionTests
{
    /// <summary>String keys use invariant culture and compatible keys retain their value.</summary>
    /// <param name="registeredOnly">Whether the writer uses registered-only converter lookup.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WpfSchemaConvertsKeysUsingInvariantCulture(bool registeredOnly)
    {
        const double First = 1.5;
        const double Second = 2.5;
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var oldCulture = CultureInfo.CurrentCulture;
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var oldSwitch);
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, !registeredOnly);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            RPF.RuntimeTypeRegistration<double>.RegisterConverter();
            RPF.XamlSchemaMemberRegistry.Register(typeof(object));
            RPF.XamlCollectionSchemaRegistry.Register(typeof(Dictionary<double, object>));
            RPF.XamlCollectionSchemaRegistry.Register(typeof(IDictionary<double, object>));
            var dictionary = new Dictionary<double, object>();
            var schema = GetSchema();
            using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = dictionary });
            writer.WriteStartObject(schema.GetXamlType(dictionary.GetType()));
            writer.WriteStartMember(XamlLanguage.Items);
            WriteItem(writer, "1.5");
            WriteItem(writer, Second);
            writer.WriteEndMember();
            writer.WriteEndObject();

            await Assert.That(dictionary.ContainsKey(First)).IsTrue();
            await Assert.That(dictionary.ContainsKey(Second)).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, hadSwitch ? oldSwitch : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
            CultureInfo.CurrentCulture = oldCulture;
        }
    }

    /// <summary>The writer observes converter providers added and removed after registration.</summary>
    /// <param name="registeredOnly">Whether to use the registered-only schema bridge.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WpfSchemaUsesCurrentKeyConverter(bool registeredOnly)
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var oldSwitch);
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, !registeredOnly);
        try
        {
            RPF.RuntimeTypeRegistration<Key>.RegisterConverter();
            RPF.XamlSchemaMemberRegistry.Register(typeof(object));
            RPF.XamlCollectionSchemaRegistry.Register(typeof(Dictionary<Key, object>));
            RPF.XamlCollectionSchemaRegistry.Register(typeof(IDictionary<Key, object>));
            await Assert.That(ReadKey()).IsEqualTo(new("base:token"));
            var provider = TypeDescriptor.AddAttributes(typeof(Key), new TypeConverterAttribute(typeof(OverrideKeyConverter)));
            try
            {
                await Assert.That(ReadKey()).IsEqualTo(new("override:token"));
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, typeof(Key));
                TypeDescriptor.Refresh(typeof(Key));
            }

            await Assert.That(ReadKey()).IsEqualTo(new("base:token"));
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, hadSwitch ? oldSwitch : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Creates one dictionary entry through the shared WPF schema.</summary>
    /// <returns>The converted key.</returns>
    private static Key ReadKey()
    {
        var dictionary = new Dictionary<Key, object>();
        var schema = GetSchema();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = dictionary });
        writer.WriteStartObject(schema.GetXamlType(dictionary.GetType()));
        writer.WriteStartMember(XamlLanguage.Items);
        WriteItem(writer, "token");
        writer.WriteEndMember();
        writer.WriteEndObject();
        using var keys = dictionary.Keys.GetEnumerator();
        if (keys.MoveNext())
        {
            return keys.Current;
        }

        throw new InvalidOperationException("The dictionary did not receive a key.");
    }

    /// <summary>Gets WPF's shared schema context.</summary>
    /// <returns>The schema.</returns>
    private static XamlSchemaContext GetSchema()
    {
        var contextType = typeof(Application).Assembly.GetType("System.Windows.Baml2006.WpfSharedXamlSchemaContext", throwOnError: true)!;
        return (XamlSchemaContext)contextType.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    }

    /// <summary>Writes an object with the supplied dictionary key.</summary>
    /// <param name="writer">The destination writer.</param>
    /// <param name="key">The raw key.</param>
    private static void WriteItem(XamlObjectWriter writer, object key)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(object)));
        writer.WriteStartMember(XamlLanguage.Key);
        writer.WriteValue(key);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>A key with an application-defined converter.</summary>
    /// <param name="Text">The converted value.</param>
    [TypeConverter(typeof(KeyConverter))]
    public readonly record struct Key(string Text);

    /// <summary>Converts an invariant dictionary key.</summary>
    public class KeyConverter : TypeConverter
    {
        /// <summary>Gets the converter prefix.</summary>
        protected virtual string Prefix => "base:";

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new Key(Prefix + (string)value);
    }

    /// <summary>An alternate converter installed after registration.</summary>
    public sealed class OverrideKeyConverter : KeyConverter
    {
        /// <inheritdoc/>
        protected override string Prefix => "override:";
    }
}
