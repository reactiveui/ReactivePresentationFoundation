// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the supported constructor and collection getter metadata against .NET 10 WPF.</summary>
public sealed class TextBlockDocumentConstructorMetadataTests
{
    /// <summary>Retains WPF's exact child parameter names, types and oblivious nullable metadata.</summary>
    /// <param name="ownerType">The declaring document type.</param>
    /// <param name="childType">The constructor parameter type.</param>
    /// <param name="parameterName">The public constructor parameter name.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), typeof(Inline), "childInline")]
    [Arguments(typeof(Bold), typeof(Inline), "childInline")]
    [Arguments(typeof(Italic), typeof(Inline), "childInline")]
    [Arguments(typeof(Underline), typeof(Inline), "childInline")]
    [Arguments(typeof(Section), typeof(Block), "block")]
    public async Task ChildConstructorRetainsWpfParameterAndNullabilityMetadata(Type ownerType, Type childType, string parameterName)
    {
        var constructor = ownerType.GetConstructor([childType]);
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsPublic).IsTrue();
        await Assert.That(constructor.IsStatic).IsFalse();
        await Assert.That(constructor.DeclaringType).IsEqualTo(ownerType);
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        var parameter = parameters[0];
        await Assert.That(parameter.Name).IsEqualTo(parameterName);
        await Assert.That(parameter.ParameterType).IsEqualTo(childType);
        await Assert.That(parameter.Position).IsEqualTo(0);
        await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameter.HasDefaultValue).IsFalse();
        var nullability = new NullabilityInfoContext().Create(parameter);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Read-only child collection getters retain WPF's oblivious public return contract.</summary>
    /// <param name="ownerType">The declaring document type.</param>
    /// <param name="memberName">The collection property name.</param>
    /// <param name="collectionType">The exact public collection type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span), nameof(Span.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(Section), nameof(Section.Blocks), typeof(BlockCollection))]
    public async Task CollectionGetterRetainsWpfReturnNullabilityMetadata(Type ownerType, string memberName, Type collectionType)
    {
        var property = ownerType.GetProperty(memberName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(collectionType);
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        var getter = property.GetMethod;
        await Assert.That(getter).IsNotNull();
        await Assert.That(getter!.IsPublic).IsTrue();
        await Assert.That(getter.ReturnType).IsEqualTo(collectionType);
        await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        var context = new NullabilityInfoContext();
        var returnNullability = context.Create(getter.ReturnParameter);
        await Assert.That(returnNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(returnNullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        var propertyNullability = context.Create(property);
        await Assert.That(propertyNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
