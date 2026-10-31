// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

using WpfPropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the default metadata that dependency-property registration creates without runtime code generation.</summary>
public sealed class AotDependencyPropertyRegistrationTests
{
    /// <summary>The default value supplied explicitly in the metadata-kept case.</summary>
    private const int SuppliedDefaultValue = 7;

    /// <summary>A value type registered without a default receives a zeroed boxed value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueTypeWithoutSuppliedDefaultReceivesZeroedValue()
    {
        var property = DependencyProperty.Register(UniqueName("Number"), typeof(int), typeof(AotRegistrationOwner));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsTypeOf<int>();
        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(0);
    }

    /// <summary>A nullable value type registered without a default receives null, as Activator.CreateInstance does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullableValueTypeWithoutSuppliedDefaultReceivesNull()
    {
        var property = DependencyProperty.Register(UniqueName("NullableNumber"), typeof(int?), typeof(AotRegistrationOwner));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsNull();
    }

    /// <summary>A reference type registered without a default receives null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceTypeWithoutSuppliedDefaultReceivesNull()
    {
        var property = DependencyProperty.Register(UniqueName("Text"), typeof(string), typeof(AotRegistrationOwner));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsNull();
    }

    /// <summary>A user-defined struct registered without a default receives a value with zeroed fields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StructWithoutSuppliedDefaultReceivesZeroedFields()
    {
        var property = DependencyProperty.Register(UniqueName("Sample"), typeof(AotSampleStruct), typeof(AotRegistrationOwner));

        await Assert.That((AotSampleStruct)property.DefaultMetadata.DefaultValue!).IsEqualTo(new(0, 0D));
    }

    /// <summary>An enumeration registered without a default receives its zero value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumerationWithoutSuppliedDefaultReceivesZeroValue()
    {
        var property = DependencyProperty.Register(UniqueName("Choice"), typeof(AotSampleEnum), typeof(AotRegistrationOwner));

        await Assert.That((AotSampleEnum)property.DefaultMetadata.DefaultValue!).IsEqualTo((AotSampleEnum)0);
    }

    /// <summary>A framework struct registered without a default receives the zero point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkStructWithoutSuppliedDefaultReceivesZeroPoint()
    {
        var property = DependencyProperty.Register(UniqueName("Origin"), typeof(Point), typeof(AotRegistrationOwner));
        var value = (Point)property.DefaultMetadata.DefaultValue!;

        await Assert.That(value.X).IsEqualTo(0D);
        await Assert.That(value.Y).IsEqualTo(0D);
    }

    /// <summary>An attached value type registered without a default receives a zeroed value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedValueTypeWithoutSuppliedDefaultReceivesZeroedValue()
    {
        var property = DependencyProperty.RegisterAttached(UniqueName("Ratio"), typeof(double), typeof(AotRegistrationOwner));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsTypeOf<double>();
        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(0D);
    }

    /// <summary>A read-only struct registered without a default receives a zeroed value through its owner metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyStructWithoutSuppliedDefaultReceivesZeroedFields()
    {
        var key = DependencyProperty.RegisterReadOnly(UniqueName("Measured"), typeof(AotSampleStruct), typeof(AotRegistrationOwner), new());

        await Assert.That((AotSampleStruct)key.DependencyProperty.DefaultMetadata.DefaultValue!).IsEqualTo(new(0, 0D));
    }

    /// <summary>An instance of the owner reads the zeroed default of a struct registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerInstanceReadsZeroedDefaultOfStructRegistration()
    {
        var property = DependencyProperty.Register(UniqueName("Instance"), typeof(AotSampleStruct), typeof(AotRegistrationOwner));
        var owner = new AotRegistrationOwner();

        await Assert.That((AotSampleStruct)owner.GetValue(property)!).IsEqualTo(new(0, 0D));
    }

    /// <summary>A struct with an explicit parameterless constructor receives the value that constructor produces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StructWithExplicitParameterlessConstructorReceivesConstructedDefault()
    {
        var property = DependencyProperty.Register(UniqueName("Constructed"), typeof(AotSampleConstructedStruct), typeof(AotRegistrationOwner));

        await Assert.That(((AotSampleConstructedStruct)property.DefaultMetadata.DefaultValue!).Value).IsEqualTo(AotSampleConstructedStruct.ConstructedValue);
    }

    /// <summary>A supplied default value is kept instead of the generated zero value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedDefaultValueIsKept()
    {
        var property = DependencyProperty.Register(UniqueName("Supplied"), typeof(int), typeof(AotRegistrationOwner), new(SuppliedDefaultValue));

        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(SuppliedDefaultValue);
    }

    /// <summary>A generated zero value that the validator accepts is published unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatorAcceptingGeneratedDefaultKeepsZeroValue()
    {
        var property = DependencyProperty.Register(UniqueName("Accepted"), typeof(int), typeof(AotRegistrationOwner), null, static value => value is int);

        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(0);
    }

    /// <summary>A generated default that the validator rejects raises WPF's automatic-generation message.</summary>
    /// <param name="propertyType">The property type whose generated default is rejected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(int))]
    [Arguments(typeof(int?))]
    [Arguments(typeof(string))]
    [Arguments(typeof(AotSampleStruct))]
    public async Task ValidatorRejectingGeneratedDefaultRaisesWpfMessage(Type propertyType)
    {
        var name = UniqueName("Rejected");
        var exception = await Assert.That(() => DependencyProperty.Register(
                name,
                propertyType,
                typeof(AotRegistrationOwner),
                (WpfPropertyMetadata?)null,
                static _ => false))
            .ThrowsExactly<ArgumentException>();

        await Assert.That(exception?.Message).IsEqualTo(
            $"Cannot automatically generate a valid default value for property '{name}'. " +
            "Specify a default value explicitly when owner type 'AotRegistrationOwner' is registering this DependencyProperty.");
    }

    /// <summary>A by-ref-like value type cannot be boxed for a default and is refused with NotSupportedException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ByRefLikeTypeWithoutSuppliedDefaultIsRefused()
    {
        await Assert.That(static () => DependencyProperty.Register(UniqueName("Span"), typeof(Span<int>), typeof(AotRegistrationOwner)))
            .ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Creates a property name that no other test registers.</summary>
    /// <param name="prefix">The readable part of the name.</param>
    /// <returns>A unique property name.</returns>
    private static string UniqueName(string prefix) => prefix + Guid.NewGuid().ToString("N");
}
