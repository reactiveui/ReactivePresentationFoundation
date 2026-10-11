// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Xaml;
using NullableRegistration.ExternalTypes;

namespace RPF.Validation;

/// <summary>Checks generated registrations and the production binding converter.</summary>
[NotInParallel]
public sealed class NullableRegistrationTests
{
    /// <summary>The sample dictionary key.</summary>
    private const string KeyToken = "42";

    /// <summary>The alternate converter's result.</summary>
    private const int AlternateKeyValue = 99;

    /// <summary>The external collection metadata property.</summary>
    private const string LabelProperty = "Label";

    /// <summary>Gets or sets the number of constructed owner initializations.</summary>
    public static int DynamicOwnerInitializations { get; set; }

    /// <summary>Registered selection paths retain CLR and dictionary lookup behavior under Native AOT.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredSelectionPathsUsePublicPropertyMetadata()
    {
        const string Selected = "selected";
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(PathRoot));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(PathLeaf));
        var leaf = new PathLeaf { Name = Selected };
        var root = new PathRoot { Child = leaf };
        root.Entries["entry"] = leaf;
        var dictionary = new Hashtable { ["root"] = root };
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(SelectionMemberPath.Read(root, "Child.Name")).IsEqualTo(Selected);
        await Assert.That(SelectionMemberPath.Read(root, "Entries.entry.Name")).IsEqualTo(Selected);
        await Assert.That(SelectionMemberPath.Read(dictionary, "root.Child.Name")).IsEqualTo(Selected);
        await Assert.That(SelectionMemberPath.Read(root, "Child.Missing")).IsNull();
        await Assert.That(SelectionMemberPath.Read(root, ".Child..Name.")).IsEqualTo(Selected);
        await Assert.That(SelectionMemberPath.Read(root, string.Empty)).IsSameReferenceAs(root);
        await Assert.That(SelectionMemberPath.Read(new PathRoot(), "Child.Name")).IsNull();
        await Assert.That(static () => SelectionMemberPath.Read(new UnregisteredPath(), "Value")).Throws<RuntimeTypeRegistrationException>();
    }

    /// <summary>Dynamic owner and converter arguments resolve through their object runtime identities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicOwnerAndConverterAreRegistered()
    {
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(DynamicOwnerInitializations).IsEqualTo(0);
        RPF.RuntimeTypeRegistry.EnsureInitialized(typeof(DynamicOwner<object>));
        await Assert.That(DynamicOwnerInitializations).IsEqualTo(1);
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(DynamicParsed<object>), out _)).IsTrue();
    }

    /// <summary>Dynamic source types retain runtime-equivalent property metadata under Native AOT.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicCollectionsHaveGeneratedPropertyRegistration()
    {
        const int ExpectedLength = 2;
        var binding = new Binding { Source = new List<dynamic> { 1 } };
        var element = new FrameworkElement { DataContext = new dynamic[ExpectedLength] };
        var count = RPF.RuntimeTypeRegistry.GetPublicProperty(binding.Source!.GetType(), "Count");
        var length = RPF.RuntimeTypeRegistry.GetPublicProperty(element.DataContext!.GetType(), nameof(Array.Length));
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(count!.GetValue(binding.Source)).IsEqualTo(1);
        await Assert.That(length!.GetValue(element.DataContext)).IsEqualTo(ExpectedLength);
    }

    /// <summary>Both framework context owners discover their direct external collection types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectDataContextsHaveGeneratedPropertyRegistration()
    {
        var element = new FrameworkElement { DataContext = new ContextCollection() };
        var content = new FrameworkContentElement { DataContext = new ContentContextCollection() };
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        var elementProperty = RPF.RuntimeTypeRegistry.GetPublicProperty(element.DataContext!.GetType(), LabelProperty);
        var contentProperty = RPF.RuntimeTypeRegistry.GetPublicProperty(content.DataContext!.GetType(), LabelProperty);
        await Assert.That(elementProperty!.GetValue(element.DataContext)).IsEqualTo("element context");
        await Assert.That(contentProperty!.GetValue(content.DataContext)).IsEqualTo("content context");
    }

    /// <summary>A directly constructed external binding collection retains its CLR metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectBindingCollectionHasGeneratedPropertyRegistration()
    {
        const int ExpectedLength = 2;
        var binding = new Binding { Source = new BindingCollection() };
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        var property = RPF.RuntimeTypeRegistry.GetPublicProperty(binding.Source!.GetType(), LabelProperty);
        await Assert.That(property!.GetValue(binding.Source)).IsEqualTo("external collection");
        var arrayBinding = new Binding { Source = new[] { 1, ExpectedLength } };
        var length = RPF.RuntimeTypeRegistry.GetPublicProperty(arrayBinding.Source!.GetType(), nameof(Array.Length));
        await Assert.That(length!.GetValue(arrayBinding.Source)).IsEqualTo(ExpectedLength);
    }

    /// <summary>A directly constructed named target retains its exact public property metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectNamedTargetHasGeneratedPropertyRegistration()
    {
        var target = new NamedBindingTarget().SetBinding("Label", new());
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        var property = RPF.RuntimeTypeRegistry.GetPublicProperty(target.GetType(), LabelProperty);
        await Assert.That(property!.GetValue(target)).IsEqualTo("named target");
    }

    /// <summary>A local target constructed before its binding call retains its public properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalNamedTargetHasGeneratedPropertyRegistration()
    {
        FrameworkElement target = new LocalNamedBindingTarget();
        _ = target.SetBinding("Label", new());
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        var property = RPF.RuntimeTypeRegistry.GetPublicProperty(target.GetType(), LabelProperty);
        await Assert.That(property!.GetValue(target)).IsEqualTo("local target");
    }

    /// <summary>Underlying external types are registered for nullable properties.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullablePropertyTypesAreRegistered()
    {
        await Assert.That(RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(ParsedValue), out _)).IsTrue();
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(ConvertedValue), out _)).IsTrue();
    }

    /// <summary>An external dictionary key is registered without an explicit converter registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExternalDictionaryKeyUsesGeneratedRegistration()
    {
        const int Expected = 42;
        await Assert.That(RPF.RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(DictionaryKey), out _)).IsTrue();
        var schema = new KeySchema();
        await Assert.That(XamlRegisteredConverter.GetConverter(typeof(DictionaryKey), schema).ConvertFrom(null, CultureInfo.InvariantCulture, KeyToken))
            .IsEqualTo(new DictionaryKey(Expected));

        var provider = TypeDescriptor.AddAttributes(typeof(DictionaryKey), new TypeConverterAttribute(typeof(AlternateKeyConverter)));
        try
        {
            await Assert.That(XamlRegisteredConverter.GetConverter(typeof(DictionaryKey), schema).ConvertFrom(null, CultureInfo.InvariantCulture, KeyToken))
                .IsEqualTo(new DictionaryKey(AlternateKeyValue));
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(DictionaryKey));
            TypeDescriptor.Refresh(typeof(DictionaryKey));
        }

        await Assert.That(XamlRegisteredConverter.GetConverter(typeof(DictionaryKey), schema).ConvertFrom(null, CultureInfo.InvariantCulture, KeyToken))
            .IsEqualTo(new DictionaryKey(Expected));
    }

    /// <summary>Parse and TypeConverter paths accept nullable targets in both directions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullableTargetsConvertThroughUnderlyingTypes()
    {
        const int ParsedForward = 42;
        const int ParsedBack = 43;
        const int ConvertedForward = 44;
        const int ConvertedBack = 45;
        var culture = CultureInfo.InvariantCulture;
        await Assert.That(DefaultValueConverter.Convert("42", typeof(ParsedValue?), culture)).IsEqualTo(new ParsedValue(ParsedForward));
        await Assert.That(DefaultValueConverter.ConvertBack("43", typeof(ParsedValue?), culture)).IsEqualTo(new ParsedValue(ParsedBack));
        await Assert.That(DefaultValueConverter.Convert("44", typeof(ConvertedValue?), culture)).IsEqualTo(new ConvertedValue(ConvertedForward));
        await Assert.That(DefaultValueConverter.ConvertBack("45", typeof(ConvertedValue?), culture)).IsEqualTo(new ConvertedValue(ConvertedBack));
    }

    /// <summary>Null is preserved and invalid input produces the unavailable sentinel.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullableTargetsPreserveNullAndRejectInvalidInput()
    {
        var culture = CultureInfo.InvariantCulture;
        await Assert.That(DefaultValueConverter.Convert(null, typeof(ParsedValue?), culture)).IsNull();
        await Assert.That(DefaultValueConverter.ConvertBack(null, typeof(ConvertedValue?), culture)).IsNull();
        await Assert.That(DefaultValueConverter.Convert("invalid", typeof(ParsedValue?), culture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(DefaultValueConverter.ConvertBack("invalid", typeof(ConvertedValue?), culture)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>A path root containing both a CLR value and dictionary.</summary>
    public sealed class PathRoot
    {
        /// <summary>Gets or sets the next CLR value.</summary>
        public PathLeaf? Child { get; set; }

        /// <summary>Gets the dictionary value.</summary>
        public IDictionary Entries { get; } = new Hashtable();
    }

    /// <summary>A leaf used by a registered selection path.</summary>
    public sealed class PathLeaf
    {
        /// <summary>Gets or sets the leaf name.</summary>
        public string? Name { get; set; }
    }

    /// <summary>A path owner deliberately omitted from the registry.</summary>
    public sealed class UnregisteredPath
    {
        /// <summary>Gets the fixture value.</summary>
        public string Value => "value";
    }

    /// <summary>A generic owner reached through its constructed base.</summary>
    /// <typeparam name="T">The owner argument.</typeparam>
    public class DynamicOwner<T> : DependencyObject
    {
        /// <summary>Initializes this constructed owner on demand.</summary>
        static DynamicOwner() => DynamicOwnerInitializations++;

        /// <summary>Gets the owner argument.</summary>
        public Type Argument => typeof(T);
    }

    /// <summary>Causes discovery of the dynamic owner.</summary>
    public sealed class DynamicOwnerUse : DynamicOwner<dynamic>;

    /// <summary>A parsing type whose argument is discovered through a property.</summary>
    /// <typeparam name="T">The parsing type argument.</typeparam>
    public sealed class DynamicParsed<T>
    {
        /// <summary>Gets or sets the parsed value.</summary>
        public T? Value { get; set; }

        /// <summary>Parses a fixture value.</summary>
        /// <param name="text">The input text.</param>
        /// <returns>A new parsed value.</returns>
        public static DynamicParsed<T> Parse(string text) => new();
    }

    /// <summary>Causes discovery of the constructed parsing type.</summary>
    public sealed class DynamicConversionUse
    {
        /// <summary>Gets or sets the converter target.</summary>
        public DynamicParsed<dynamic> Value { get; set; } = new();
    }

    /// <summary>Distinguishes a provider installed after generated registration.</summary>
    public sealed class AlternateKeyConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => new DictionaryKey(AlternateKeyValue);
    }

    /// <summary>Supplies the current registered key converter.</summary>
    private sealed class KeySchema : IXamlRegisteredConverter
    {
        /// <inheritdoc/>
        public TypeConverter GetRegisteredConverter() => RPF.RuntimeTypeRegistry.GetConverter(typeof(DictionaryKey));
    }
}
