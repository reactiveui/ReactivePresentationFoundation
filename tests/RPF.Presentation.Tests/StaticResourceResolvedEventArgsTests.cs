// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies genuine diagnostic payload behavior and public shape.</summary>
public sealed class StaticResourceResolvedEventArgsTests
{
    /// <summary>The canonical number of payload properties and constructor parameters.</summary>
    private const int PayloadCount = 4;

    /// <summary>The number of public declared getter methods.</summary>
    private const int GetterCount = PayloadCount;

    /// <summary>A boxed payload distinct from the default value.</summary>
    private const int BoxedPayload = 37;

    /// <summary>Checks constructor assignments and permits null references.</summary>
    /// <param name="useNulls">Whether reference inputs are null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreservesReferencesAndNulls(bool useNulls)
    {
        object? target = useNulls ? null : new object();
        object? property = useNulls ? null : new object();
        ResourceDictionary? dictionary = useNulls ? null : new ResourceDictionary();
        object? key = useNulls ? null : new object();
        var value = (StaticResourceResolvedEventArgs)GetConstructor().Invoke([target, property, dictionary, key]);
        await Assert.That(value.TargetObject).IsSameReferenceAs(target);
        await Assert.That(value.TargetProperty).IsSameReferenceAs(property);
        await Assert.That(value.ResourceDictionary).IsSameReferenceAs(dictionary);
        await Assert.That(value.ResourceKey).IsSameReferenceAs(key);
    }

    /// <summary>Checks direct value storage and every private setter/getter pair.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateSettersPreserveAssignedValues()
    {
        object boxed = BoxedPayload;
        var value = (StaticResourceResolvedEventArgs)GetConstructor().Invoke([boxed, boxed, new ResourceDictionary(), boxed]);
        await Assert.That(value.TargetObject).IsSameReferenceAs(boxed);
        await Assert.That(value.TargetProperty).IsSameReferenceAs(boxed);
        await Assert.That(value.ResourceKey).IsSameReferenceAs(boxed);
        object?[] replacements = [new object(), new object(), new ResourceDictionary(), boxed];
        string[] propertyNames =
        [
            nameof(StaticResourceResolvedEventArgs.TargetObject),
            nameof(StaticResourceResolvedEventArgs.TargetProperty),
            nameof(StaticResourceResolvedEventArgs.ResourceDictionary),
            nameof(StaticResourceResolvedEventArgs.ResourceKey),
        ];
        for (var index = 0; index < propertyNames.Length; index++)
        {
            var property = typeof(StaticResourceResolvedEventArgs).GetProperty(propertyNames[index])!;
            _ = property.GetSetMethod(true)!.Invoke(value, [replacements[index]]);
            await Assert.That(property.GetValue(value)).IsEqualTo(replacements[index]);
            if (!property.PropertyType.IsValueType)
            {
                await Assert.That(property.GetValue(value)).IsSameReferenceAs(replacements[index]);
                _ = property.GetSetMethod(true)!.Invoke(value, [null]);
                await Assert.That(property.GetValue(value)).IsNull();
            }
        }
    }

    /// <summary>Checks owners, exact declared public members, parameters and oblivious references.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The reflection contract check covers all related metadata.")]
    public async Task MatchesGenuineShape()
    {
        var type = typeof(StaticResourceResolvedEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Diagnostics.StaticResourceResolvedEventArgs");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        EventArgs assignable = (StaticResourceResolvedEventArgs)GetConstructor().Invoke([null, null, null, null]);
        await Assert.That(assignable).IsNotNull();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsAssembly).IsTrue();
        var parameters = constructors[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(PayloadCount);
        string[] parameterNames = ["targetObject", "targetProperty", "rd", "key"];
        Type[] propertyTypes = [typeof(object), typeof(object), typeof(ResourceDictionary), typeof(object)];
        var nullability = new NullabilityInfoContext();
        for (var index = 0; index < parameters.Length; index++)
        {
            await Assert.That(parameters[index].Name).IsEqualTo(parameterNames[index]);
            await Assert.That(parameters[index].ParameterType).IsEqualTo(propertyTypes[index]);
            await Assert.That(parameters[index].IsOptional).IsFalse();
            await Assert.That(parameters[index].HasDefaultValue).IsFalse();
            await Assert.That(parameters[index].IsOut).IsFalse();
            await Assert.That(parameters[index].IsDefined(typeof(ParamArrayAttribute), false)).IsFalse();
            if (!parameters[index].ParameterType.IsValueType)
            {
                await Assert.That(nullability.Create(parameters[index]).ReadState).IsEqualTo(NullabilityState.Unknown);
            }
        }

        const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.GetFields(declaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(declaredPublic).Length).IsEqualTo(0);
        await Assert.That(type.GetMethods(declaredPublic).Length).IsEqualTo(GetterCount);
        var properties = type.GetProperties(declaredPublic);
        await Assert.That(properties.Length).IsEqualTo(PayloadCount);
        string[] propertyNames =
        [
            nameof(StaticResourceResolvedEventArgs.TargetObject),
            nameof(StaticResourceResolvedEventArgs.TargetProperty),
            nameof(StaticResourceResolvedEventArgs.ResourceDictionary),
            nameof(StaticResourceResolvedEventArgs.ResourceKey),
        ];
        for (var index = 0; index < propertyNames.Length; index++)
        {
            var property = type.GetProperty(propertyNames[index], declaredPublic)!;
            await Assert.That(property.PropertyType).IsEqualTo(propertyTypes[index]);
            await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
            await Assert.That(property.GetMethod!.IsPublic).IsTrue();
            await Assert.That(property.GetMethod.IsStatic).IsFalse();
            await Assert.That(property.GetMethod.IsVirtual).IsFalse();
            await Assert.That(property.GetSetMethod()).IsNull();
            await Assert.That(property.GetSetMethod(true)!.IsPrivate).IsTrue();
            if (!property.PropertyType.IsValueType)
            {
                await Assert.That(nullability.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
                await Assert.That(nullability.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
            }
        }
    }

    /// <summary>Finds the genuine source constructor rather than the REF placeholder.</summary>
    /// <returns>The constructor with its source parameter types.</returns>
    private static ConstructorInfo GetConstructor() =>
        typeof(StaticResourceResolvedEventArgs).GetConstructor(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [typeof(object), typeof(object), typeof(ResourceDictionary), typeof(object)],
            null)!;
}
