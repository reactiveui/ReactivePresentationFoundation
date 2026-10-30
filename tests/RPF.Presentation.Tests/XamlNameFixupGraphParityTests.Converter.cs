// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Tests PropertyValue replay in WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XamlObjectWriter.cs 2548-2562.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The initial conversion and its replay.</summary>
    private const int ConverterReplayCalls = 2;

    /// <summary>Typed converter fixups replay the original scalar and defer initialization.</summary>
    /// <param name="late">Whether a child satisfies the dependency before final completion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterNonDirectFixupReplaysOriginalScalar(bool late)
    {
        var root = new ConverterRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        var type = writer.SchemaContext.GetXamlType(typeof(ConverterRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue("converterRoot");
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(ConverterRoot.Value)));
        writer.WriteValue("original scalar");
        writer.WriteEndMember();
        await Assert.That(root.Value).IsNull();
        await Assert.That(root.Calls).IsEqualTo(1);
        await Assert.That(root.EndCalls).IsEqualTo(0);
        object? expected = null;
        if (late)
        {
            writer.WriteStartMember(type.GetMember(nameof(ConverterRoot.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            expected = writer.RootNameScope.FindName(RequestedName);
            writer.WriteEndObject();
            writer.WriteEndMember();
        }

        writer.WriteEndObject();
        await Assert.That(root.Calls).IsEqualTo(ConverterReplayCalls);
        await Assert.That(root.ReceiverCalls).IsEqualTo(1);
        await Assert.That(root.EndCalls).IsEqualTo(1);
        await Assert.That(root.Value!.Resolved).IsSameReferenceAs(expected);
        await Assert.That(root.Value.Input).IsEqualTo("original scalar");
        await Assert.That(root.Available).IsEqualTo(late);

        // WPF ResolveName hides an initializing owner until final name resolution.
        await Assert.That(root.RootSeen).IsSameReferenceAs(late ? null : root);
    }

    /// <summary>Composes typed assignment and callback observations.</summary>
    [XamlSetTypeConverter(nameof(ReceiveConverter))]
    public sealed class ConverterRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the typed conversion result.</summary>
        [TypeConverter(typeof(FixupPropertyConverter))]
        public ConvertedReference? Value { get; set; }

        /// <summary>Gets or sets the dependency.</summary>
        public object? Trigger { get; set; }

        /// <summary>Gets or sets conversion calls.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets receiver calls.</summary>
        public int ReceiverCalls { get; set; }

        /// <summary>Gets or sets initialization calls.</summary>
        public int EndCalls { get; set; }

        /// <summary>Gets or sets replay token availability.</summary>
        public bool Available { get; set; }

        /// <summary>Gets or sets the saved scope's root identity.</summary>
        public object? RootSeen { get; set; }

        /// <summary>Observes initial conversion.</summary>
        /// <param name="target">The owner.</param>
        /// <param name="args">The request.</param>
        public static void ReceiveConverter(object target, XamlSetTypeConverterEventArgs args) => ((ConverterRoot)target).ReceiverCalls++;

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit() => EndCalls++;
    }

    /// <summary>Stores the converted scalar and identity.</summary>
    public sealed class ConvertedReference
    {
        /// <summary>Gets or sets the resolved identity.</summary>
        public object? Resolved { get; set; }

        /// <summary>Gets or sets the original scalar.</summary>
        public string? Input { get; set; }
    }

    /// <summary>Requests replay once and then resolves with the saved service context.</summary>
    public sealed class FixupPropertyConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            var resolver = (IXamlNameResolver)context!.GetService(typeof(IXamlNameResolver))!;
            var target = (IProvideValueTarget)context.GetService(typeof(IProvideValueTarget))!;
            var root = (ConverterRoot)target.TargetObject;
            root.Calls++;
            root.Available = resolver.IsFixupTokenAvailable;
            root.RootSeen = resolver.Resolve("converterRoot");
            return root.Calls == 1
                ? resolver.GetFixupToken([RequestedName], false)
                : new ConvertedReference { Input = (string)value, Resolved = resolver.Resolve(RequestedName) };
        }
    }
}
