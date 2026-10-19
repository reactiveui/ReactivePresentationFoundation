// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF collection-view registration data contract.</summary>
public sealed class CollectionViewRegisteringEventArgsTests
{
    /// <summary>The constructor and getter preserve arbitrary references, including null.</summary>
    /// <param name="nullView">Whether the view is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreservesExactReference(bool nullView)
    {
        CollectionView? view = nullView ? null : new CollectionView(new ArrayList());
        var constructor = typeof(CollectionViewRegisteringEventArgs).GetConstructor(
            BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(CollectionView)],
            null)!;
        var value = (CollectionViewRegisteringEventArgs)constructor.Invoke([view]);

        await Assert.That(value.CollectionView).IsSameReferenceAs(view);
    }

    /// <summary>The complete declared runtime shape matches the canonical passive carrier.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesExactDeclaredMetadata()
    {
        var type = typeof(CollectionViewRegisteringEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);

        var constructors = type.GetConstructors(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(1);
        await Assert.That(parameters[0].Name).IsEqualTo("view");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(CollectionView));
        await Assert.That(parameters[0].Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameters[0].GetCustomAttributesData().Count).IsEqualTo(0);

        var fields = type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(fields.Length).IsEqualTo(1);
        var field = fields[0];
        await Assert.That(field.Name).IsEqualTo("_view");
        await Assert.That(field.FieldType).IsEqualTo(typeof(CollectionView));
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Private);
        await Assert.That(field.GetCustomAttributesData().Count).IsEqualTo(0);

        var properties = type.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(properties.Length).IsEqualTo(1);
        var property = properties[0];
        await Assert.That(property.Name).IsEqualTo("CollectionView");
        await Assert.That(property.PropertyType).IsEqualTo(typeof(CollectionView));
        await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(property.GetOptionalCustomModifiers().Length).IsEqualTo(0);

        var getter = property.GetMethod!;
        await Assert.That(getter.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
        await Assert.That(getter.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
        await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(getter.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);

        var methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(methods.Length).IsEqualTo(1);
        await Assert.That(methods[0]).IsSameReferenceAs(getter);
    }
}
