// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises XML attached attributes through real dependency properties and logical owners.</summary>
public sealed class XmlAttributePropertiesTests
{
    /// <summary>The genuine XAML definition namespace.</summary>
    private const string DefinitionNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The original whitespace default.</summary>
    private const string DefaultWhitespace = "default";

    /// <summary>The whitespace preservation token.</summary>
    private const string PreserveWhitespace = "preserve";

    /// <summary>The original accessor target parameter name.</summary>
    private const string TargetParameterName = "dependencyObject";

    /// <summary>The namespace used before a local value is updated.</summary>
    private const string FirstNamespace = "urn:first";

    /// <summary>The namespace used after an owner or local value is updated.</summary>
    private const string UpdatedNamespace = "urn:updated";

    /// <summary>The namespace assigned to the logical owner.</summary>
    private const string OwnerNamespace = "urn:owner";

    /// <summary>An unrestricted whitespace validation probe.</summary>
    private const string ArbitraryWhitespace = "arbitrary whitespace token";

    /// <summary>An unrestricted definition validation probe.</summary>
    private const string ArbitraryDefinition = "arbitrary definition token";

    /// <summary>Registration preserves the four original names, types, defaults and inheritance flags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1463",
        Justification = "The literal registered name is an independent compatibility expectation and must not follow symbol renames.")]
    public async Task RegistrationPreservesDefaultsAndMetadata()
    {
        await AssertProperty(XmlAttributeProperties.XmlSpaceProperty, "XmlSpace", typeof(string), DefaultWhitespace, false);
        await AssertProperty(XmlAttributeProperties.XmlnsDictionaryProperty, "XmlnsDictionary", typeof(XmlnsDictionary), null, true);
        await AssertProperty(XmlAttributeProperties.XmlnsDefinitionProperty, "XmlnsDefinition", typeof(string), DefinitionNamespace, true);
        await AssertProperty(XmlAttributeProperties.XmlNamespaceMapsProperty, "XmlNamespaceMaps", typeof(Hashtable), null, true);
        var target = new DependencyObject();
        await Assert.That(XmlAttributeProperties.GetXmlSpace(target)).IsEqualTo(DefaultWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(target)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(target)).IsEqualTo(DefinitionNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(target)).IsNull();
        await Assert.That(target.GetLocalValueEnumerator().Count).IsEqualTo(0);
    }

    /// <summary>The helper exposes exactly the original fields and accessors without public construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicShapeAndConstructionMatchRuntimeSource()
    {
        const int fieldCount = 4;
        const int methodCount = 8;
        var type = typeof(XmlAttributeProperties);
        var constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null)!;
        var instance = constructor.Invoke(null);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(fieldCount);
        await Assert.That(type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Length).IsEqualTo(methodCount);
        await Assert.That(constructor.IsPrivate).IsTrue();
        await Assert.That(instance.GetType()).IsEqualTo(type);
        await Assert.That((type.Attributes & TypeAttributes.BeforeFieldInit) == 0).IsTrue();
    }

    /// <summary>Designer and localization attributes are attached to their original fields and getters.</summary>
    /// <param name="name">The registered property name.</param>
    /// <param name="hidden">Whether the getter is hidden from designer serialization.</param>
    /// <param name="serializeAsAttribute">Whether attribute serialization is requested.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("XmlSpace", false, true)]
    [Arguments("XmlnsDictionary", true, false)]
    [Arguments("XmlnsDefinition", true, true)]
    [Arguments("XmlNamespaceMaps", true, false)]
    public async Task MemberMetadataPreservesDesignerAttributes(string name, bool hidden, bool serializeAsAttribute)
    {
        var type = typeof(XmlAttributeProperties);
        var field = type.GetField($"{name}Property")!;
        var getter = type.GetMethod($"Get{name}")!;
        var setter = type.GetMethod($"Set{name}")!;
        var nullability = new NullabilityInfoContext();
        await Assert.That(field.IsInitOnly && field.IsStatic).IsTrue();
        await Assert.That(field.GetCustomAttribute<BrowsableAttribute>()!.Browsable).IsFalse();
        await Assert.That(field.GetCustomAttribute<LocalizabilityAttribute>()?.Category == LocalizationCategory.NeverLocalize).IsEqualTo(name == "XmlSpace");
        await Assert.That(getter.GetCustomAttribute<AttachedPropertyBrowsableForTypeAttribute>()!.TargetType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(getter.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()?.Visibility == DesignerSerializationVisibility.Hidden).IsEqualTo(hidden);
        await Assert.That(
            getter.GetCustomAttribute<DesignerSerializationOptionsAttribute>()?.DesignerSerializationOptions == DesignerSerializationOptions.SerializeAsAttribute)
            .IsEqualTo(serializeAsAttribute);
        await Assert.That(getter.GetParameters()[0].Name).IsEqualTo(TargetParameterName);
        await Assert.That(getter.GetParameters()[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(setter.GetParameters()[0].Name).IsEqualTo(TargetParameterName);
        await Assert.That(setter.GetParameters()[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(setter.GetParameters()[1].Name).IsEqualTo("value");
        await Assert.That(getter.ReturnType).IsEqualTo(setter.GetParameters()[1].ParameterType);
        await Assert.That(setter.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(nullability.Create(getter.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(setter.GetParameters()[1]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Each accessor rejects a null target with the original parameter name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AllAccessorsRejectNullTargets()
    {
        Action[] accessors =
        [
            static () => XmlAttributeProperties.GetXmlSpace(null!),
            static () => XmlAttributeProperties.SetXmlSpace(null!, null!),
            static () => XmlAttributeProperties.GetXmlnsDictionary(null!),
            static () => XmlAttributeProperties.SetXmlnsDictionary(null!, null!),
            static () => XmlAttributeProperties.GetXmlnsDefinition(null!),
            static () => XmlAttributeProperties.SetXmlnsDefinition(null!, null!),
            static () => XmlAttributeProperties.GetXmlNamespaceMaps(null!),
            static () => XmlAttributeProperties.SetXmlNamespaceMaps(null!, null!),
        ];
        foreach (var accessor in accessors)
        {
            await Assert.That(Capture(accessor) is ArgumentNullException { ParamName: TargetParameterName }).IsTrue();
        }
    }

    /// <summary>Getters and setters share DP storage and retain object identity without validation or copying.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalValuesUseDependencyPropertyStorageAndPreserveReferences()
    {
        var target = new DependencyObject();
        var dictionary = new XmlnsDictionary { ["p"] = FirstNamespace };
        var maps = new Hashtable { [FirstNamespace] = "Example.First" };
        XmlAttributeProperties.SetXmlSpace(target, ArbitraryWhitespace);
        XmlAttributeProperties.SetXmlnsDefinition(target, ArbitraryDefinition);
        XmlAttributeProperties.SetXmlnsDictionary(target, dictionary);
        XmlAttributeProperties.SetXmlNamespaceMaps(target, maps);
        await Assert.That(target.ReadLocalValue(XmlAttributeProperties.XmlSpaceProperty)).IsEqualTo((object)ArbitraryWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlSpace(target)).IsEqualTo(ArbitraryWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(target)).IsEqualTo(ArbitraryDefinition);
        await Assert.That(target.GetValue(XmlAttributeProperties.XmlnsDefinitionProperty)).IsEqualTo((object)ArbitraryDefinition);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(target)).IsSameReferenceAs(dictionary);
        await Assert.That(target.ReadLocalValue(XmlAttributeProperties.XmlnsDictionaryProperty)).IsSameReferenceAs(dictionary);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(target)).IsSameReferenceAs(maps);
        await Assert.That(target.ReadLocalValue(XmlAttributeProperties.XmlNamespaceMapsProperty)).IsSameReferenceAs(maps);
        dictionary["p"] = UpdatedNamespace;
        maps[FirstNamespace] = "Example.Updated";
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(target)["p"]).IsEqualTo(UpdatedNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(target)[FirstNamespace]).IsEqualTo((object)"Example.Updated");
        target.SetValue(XmlAttributeProperties.XmlSpaceProperty, PreserveWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlSpace(target)).IsEqualTo(PreserveWhitespace);
    }

    /// <summary>Null is a real local value for all four properties, and clearing restores original defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullValuesRemainLocalUntilCleared()
    {
        var target = new DependencyObject();
        XmlAttributeProperties.SetXmlSpace(target, null!);
        XmlAttributeProperties.SetXmlnsDefinition(target, null!);
        XmlAttributeProperties.SetXmlnsDictionary(target, null!);
        XmlAttributeProperties.SetXmlNamespaceMaps(target, null!);
        await Assert.That(XmlAttributeProperties.GetXmlSpace(target)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(target)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(target)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(target)).IsNull();
        foreach (var property in (DependencyProperty[])
            [XmlAttributeProperties.XmlSpaceProperty, XmlAttributeProperties.XmlnsDefinitionProperty, XmlAttributeProperties.XmlnsDictionaryProperty, XmlAttributeProperties.XmlNamespaceMapsProperty])
        {
            await Assert.That(target.ReadLocalValue(property)).IsNull();
            target.ClearValue(property);
            await Assert.That(target.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(target.GetValue(property)).IsEqualTo(property.DefaultMetadata.DefaultValue);
        }
    }

    /// <summary>Real logical descendants inherit three XML attributes while XML whitespace remains local.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LogicalTreeInheritsOnlyTheThreeNamespaceProperties()
    {
        var child = new TextBlock();
        var middle = new StackPanel();
        _ = middle.Children.Add(child);
        var owner = new ContentControl { Content = middle };
        var dictionary = new XmlnsDictionary { ["p"] = OwnerNamespace };
        var maps = new Hashtable { [OwnerNamespace] = "Owner.Namespace" };
        XmlAttributeProperties.SetXmlSpace(owner, PreserveWhitespace);
        XmlAttributeProperties.SetXmlnsDefinition(owner, OwnerNamespace);
        XmlAttributeProperties.SetXmlnsDictionary(owner, dictionary);
        XmlAttributeProperties.SetXmlNamespaceMaps(owner, maps);
        await Assert.That(XmlAttributeProperties.GetXmlSpace(child)).IsEqualTo(DefaultWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(child)).IsEqualTo(OwnerNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(middle)).IsSameReferenceAs(dictionary);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(child)).IsSameReferenceAs(dictionary);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(child)).IsSameReferenceAs(maps);
        await Assert.That(child.ReadLocalValue(XmlAttributeProperties.XmlnsDictionaryProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        XmlAttributeProperties.SetXmlnsDefinition(child, "urn:child");
        XmlAttributeProperties.SetXmlnsDictionary(child, null!);
        XmlAttributeProperties.SetXmlNamespaceMaps(child, null!);
        XmlAttributeProperties.SetXmlnsDefinition(owner, UpdatedNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(child)).IsEqualTo("urn:child");
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(child)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(child)).IsNull();
        child.ClearValue(XmlAttributeProperties.XmlnsDefinitionProperty);
        child.ClearValue(XmlAttributeProperties.XmlnsDictionaryProperty);
        child.ClearValue(XmlAttributeProperties.XmlNamespaceMapsProperty);
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(child)).IsEqualTo(UpdatedNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(child)).IsSameReferenceAs(dictionary);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(child)).IsSameReferenceAs(maps);
        owner.Content = null;
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(child)).IsEqualTo(DefinitionNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(child)).IsNull();
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(child)).IsNull();
    }

    /// <summary>Only dictionary assignment silently skips a genuinely sealed dependency object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrozenTargetsIgnoreOnlyDictionaryAssignments()
    {
        var target = new SolidColorBrush(Colors.Red);
        var original = new XmlnsDictionary { ["p"] = "urn:original" };
        XmlAttributeProperties.SetXmlnsDictionary(target, original);
        target.Freeze();
        await Assert.That(target.IsSealed).IsTrue();
        XmlAttributeProperties.SetXmlnsDictionary(target, new());
        XmlAttributeProperties.SetXmlnsDictionary(target, null!);
        await Assert.That(XmlAttributeProperties.GetXmlnsDictionary(target)).IsSameReferenceAs(original);
        await Assert.That(target.ReadLocalValue(XmlAttributeProperties.XmlnsDictionaryProperty)).IsSameReferenceAs(original);
        await Assert.That(() => XmlAttributeProperties.SetXmlSpace(target, PreserveWhitespace)).Throws<InvalidOperationException>();
        await Assert.That(() => XmlAttributeProperties.SetXmlnsDefinition(target, "urn:replacement")).Throws<InvalidOperationException>();
        await Assert.That(() => XmlAttributeProperties.SetXmlNamespaceMaps(target, new())).Throws<InvalidOperationException>();
        await Assert.That(XmlAttributeProperties.GetXmlSpace(target)).IsEqualTo(DefaultWhitespace);
        await Assert.That(XmlAttributeProperties.GetXmlnsDefinition(target)).IsEqualTo(DefinitionNamespace);
        await Assert.That(XmlAttributeProperties.GetXmlNamespaceMaps(target)).IsNull();
    }

    /// <summary>Checks a property registration without changing global metadata.</summary>
    /// <param name="property">The registered identity.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="propertyType">The expected value type.</param>
    /// <param name="defaultValue">The expected default.</param>
    /// <param name="inherits">Whether the property inherits.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertProperty(DependencyProperty property, string name, Type propertyType, object? defaultValue, bool inherits)
    {
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(DependencyObject));
        await Assert.That(property.Name).IsEqualTo(name);
        await Assert.That(property.OwnerType).IsEqualTo(typeof(XmlAttributeProperties));
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(defaultValue);
        await Assert.That(metadata.Inherits).IsEqualTo(inherits);
        await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender).IsFalse();
        await Assert.That(property.ValidateValueCallback).IsNull();
    }

    /// <summary>Captures the public exception without wrapping it in a reflection exception.</summary>
    /// <param name="action">The accessor call.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}
