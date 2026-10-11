// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Ink;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF gesture recognition result carrier.</summary>
public sealed class GestureRecognitionResultTests
{
    /// <summary>The number of stored values, properties, fields, and declared getters.</summary>
    private const int MemberCount = 2;

    /// <summary>Checks storage for defined values and undefined signed values.</summary>
    /// <param name="confidence">The raw confidence value.</param>
    /// <param name="gesture">The raw gesture value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(1, 61_441)]
    [Arguments(2, 61_599)]
    [Arguments(-1, -1)]
    [Arguments(int.MinValue, int.MaxValue)]
    [Arguments(int.MaxValue, int.MinValue)]
    public async Task PreservesConstructorValues(int confidence, int gesture)
    {
        GestureRecognitionResult result = Create(
            (RecognitionConfidence)confidence,
            (ApplicationGesture)gesture);

        await Assert.That((int)result.RecognitionConfidence).IsEqualTo(confidence);
        await Assert.That((int)result.ApplicationGesture).IsEqualTo(gesture);
    }

    /// <summary>Checks the exact type, constructor, property, field, and layout shape.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1523", Justification = "The single reflection test checks one cohesive metadata contract.")]
    public async Task MatchesGenuineRuntimeShape()
    {
        Type type = typeof(GestureRecognitionResult);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Ink.GestureRecognitionResult");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.IsAbstract).IsFalse();
        await Assert.That(type.IsAutoLayout).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(object));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);

        ConstructorInfo[] constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsAssembly).IsTrue();
        ParameterInfo[] parameters = constructors[0].GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(MemberCount);
        await Assert.That(parameters[0].Name).IsEqualTo("confidence");
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(RecognitionConfidence));
        await Assert.That(parameters[1].Name).IsEqualTo("gesture");
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(ApplicationGesture));

        const BindingFlags declaredInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        PropertyInfo[] properties = type.GetProperties(declaredInstance);
        await Assert.That(properties.Length).IsEqualTo(MemberCount);
        await AssertProperty(properties, nameof(GestureRecognitionResult.RecognitionConfidence), typeof(RecognitionConfidence));
        await AssertProperty(properties, nameof(GestureRecognitionResult.ApplicationGesture), typeof(ApplicationGesture));

        FieldInfo[] fields = type.GetFields(declaredInstance);
        await Assert.That(fields.Length).IsEqualTo(MemberCount);
        await AssertField(fields, "_confidence", typeof(RecognitionConfidence));
        await AssertField(fields, "_gesture", typeof(ApplicationGesture));

        MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        await Assert.That(methods.Length).IsEqualTo(MemberCount);
    }

    /// <summary>Invokes the canonical internal constructor.</summary>
    /// <param name="confidence">The confidence value.</param>
    /// <param name="gesture">The gesture value.</param>
    /// <returns>The constructed carrier.</returns>
    private static GestureRecognitionResult Create(RecognitionConfidence confidence, ApplicationGesture gesture) =>
        (GestureRecognitionResult)GetConstructor().Invoke([confidence, gesture]);

    /// <summary>Finds the canonical internal constructor.</summary>
    /// <returns>The constructor.</returns>
    private static ConstructorInfo GetConstructor() =>
        typeof(GestureRecognitionResult).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(RecognitionConfidence), typeof(ApplicationGesture)],
            null)!;

    /// <summary>Checks one canonical property.</summary>
    /// <param name="properties">The declared properties.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="propertyType">The expected type.</param>
    /// <returns>The assertion task.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "The bounded two-member reflection array favors clarity.")]
    private static async Task AssertProperty(PropertyInfo[] properties, string name, Type propertyType)
    {
        PropertyInfo property = properties.Single(candidate => candidate.Name == name);
        await Assert.That(property.PropertyType).IsEqualTo(propertyType);
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetMethod.IsStatic).IsFalse();
        await Assert.That(property.GetMethod.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
    }

    /// <summary>Checks one canonical field.</summary>
    /// <param name="fields">The declared fields.</param>
    /// <param name="name">The expected name.</param>
    /// <param name="fieldType">The expected type.</param>
    /// <returns>The assertion task.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "The bounded two-member reflection array favors clarity.")]
    private static async Task AssertField(FieldInfo[] fields, string name, Type fieldType)
    {
        FieldInfo field = fields.Single(candidate => candidate.Name == name);
        await Assert.That(field.FieldType).IsEqualTo(fieldType);
        await Assert.That(field.IsPrivate).IsTrue();
        await Assert.That(field.IsInitOnly).IsFalse();
        await Assert.That(field.IsStatic).IsFalse();
    }
}
