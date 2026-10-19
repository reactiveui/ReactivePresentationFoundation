// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the complete passive calendar display-date payload contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "PSH1100",
    Justification = "Small reflection inventories are clearer as direct assertions and are not hot paths.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1471",
    Justification = "Metadata arities and IL offsets are canonical contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1486",
    Justification = "Repeated assertion suffixes keep each metadata failure self-contained.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1521",
    Justification = "Single-row metadata assertions preserve the reviewed contract inventory.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Style",
    "SST1523",
    Justification = "Each reflection test keeps one cohesive contract inventory reviewable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Documentation",
    "SST1600",
    Justification = "Private focused-test members are described by their surrounding assertions.")]
public sealed class CalendarDateChangedEventArgsTests
{
    private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly ConstructorInfo Constructor = typeof(CalendarDateChangedEventArgs).GetConstructor(
        BindingFlags.Instance | BindingFlags.NonPublic,
        null,
        [typeof(DateTime?), typeof(DateTime?)],
        null)!;

    /// <summary>Every null and value combination round-trips without validation or transformation.</summary>
    /// <param name="removedDate">The prior date.</param>
    /// <param name="addedDate">The replacement date.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(null, null)]
    [Arguments("2001-02-03", null)]
    [Arguments(null, "2031-12-30")]
    [Arguments("2001-02-03", "2031-12-30")]
    public async Task ConstructorPreservesAllNullableDateCombinationsAsync(string? removedDate, string? addedDate)
    {
        DateTime? expectedRemoved = removedDate is null
            ? null
            : DateTime.Parse(
                removedDate,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal |
                System.Globalization.DateTimeStyles.AdjustToUniversal);
        DateTime? expectedAdded = addedDate is null
            ? null
            : DateTime.Parse(
                addedDate,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal |
                System.Globalization.DateTimeStyles.AdjustToUniversal);
        var value = Create(expectedRemoved, expectedAdded);

        await Assert.That(value.RemovedDate).IsEqualTo(expectedRemoved);
        await Assert.That(value.AddedDate).IsEqualTo(expectedAdded);
        await Assert.That(value.RoutedEvent).IsNull();
        await Assert.That(value.Source).IsNull();
    }

    /// <summary>The genuine private setters mutate only their respective payload slot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateSettersPreserveIndependentMutationAsync()
    {
        var first = new DateTime(2000, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var second = new DateTime(2030, 11, 12, 0, 0, 0, DateTimeKind.Utc);
        var replacement = new DateTime(2040, 6, 7, 0, 0, 0, DateTimeKind.Utc);
        var value = Create(first, second);
        var added = typeof(CalendarDateChangedEventArgs).GetProperty(
            nameof(CalendarDateChangedEventArgs.AddedDate),
            Declared)!;
        var removed = typeof(CalendarDateChangedEventArgs).GetProperty(
            nameof(CalendarDateChangedEventArgs.RemovedDate),
            Declared)!;

        removed.SetValue(value, replacement);
        await Assert.That(value.RemovedDate).IsEqualTo(replacement);
        await Assert.That(value.AddedDate).IsEqualTo(second);

        added.SetValue(value, null);
        await Assert.That(value.AddedDate).IsNull();
        await Assert.That(value.RemovedDate).IsEqualTo(replacement);
    }

    /// <summary>The runtime owner, visibility, constructor and auto-property metadata match WPF 10.0.13.</summary>
    [Test]
    public void MetadataMatchesPinnedRuntimeShape()
    {
        var type = typeof(CalendarDateChangedEventArgs);
        Require(
            type.Assembly.GetName().Name == "PresentationFramework",
            "The physical owner must be PresentationFramework.");
        Require(type.FullName == "System.Windows.Controls.CalendarDateChangedEventArgs", "The full name must match.");
        Require(
            type.Attributes == (TypeAttributes.Public | TypeAttributes.BeforeFieldInit),
            "The type flags must match.");
        Require(type.BaseType == typeof(RoutedEventArgs), "The direct base type must match.");
        Require(
            !type.IsAbstract && !type.IsSealed && !type.IsGenericType,
            "The class must remain concrete, unsealed and non-generic.");
        Require(
            type.GetInterfaces().Select(static value => value.FullName)
                .SequenceEqual(typeof(RoutedEventArgs).GetInterfaces().Select(static value => value.FullName)),
            "The payload must not add interfaces.");
        Require(type.GetCustomAttributesData().Count == 0, "The type must not gain custom attributes.");

        var constructors = type.GetConstructors(Declared);
        Require(
            constructors.Length == 1 && constructors[0] == Constructor,
            "Exactly one declared internal constructor is required.");
        Require(
            Constructor.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig |
                MethodAttributes.SpecialName | MethodAttributes.RTSpecialName),
            "Constructor flags must match.");
        Require(
            Constructor.MethodImplementationFlags == MethodImplAttributes.IL,
            "The constructor must remain IL implemented.");
        VerifyParameters(Constructor, [typeof(DateTime?), typeof(DateTime?)], ["removedDate", "addedDate"]);

        VerifyAutoProperty(type, nameof(CalendarDateChangedEventArgs.AddedDate), "<AddedDate>k__BackingField");
        VerifyAutoProperty(type, nameof(CalendarDateChangedEventArgs.RemovedDate), "<RemovedDate>k__BackingField");

        Require(type.GetProperties(Declared).Length == 2, "Only the two canonical properties may be declared.");
        Require(type.GetFields(Declared).Length == 2, "Only the two canonical backing fields may be declared.");
        Require(type.GetMethods(Declared).Length == 4, "Only the four canonical accessors may be declared.");
        Require(type.GetEvents(Declared).Length == 0, "No events may be introduced.");
        Require(
            type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Length == 0,
            "No nested types may be introduced.");
        Require(type.TypeInitializer is null, "No static constructor may be introduced.");
    }

    /// <summary>The constructor IL writes RemovedDate before AddedDate exactly as the pinned runtime does.</summary>
    [Test]
    public void ConstructorIlPreservesCanonicalAssignmentOrder()
    {
        var bytes = Constructor.GetMethodBody()!.GetILAsByteArray()!;
        var calls = new List<MethodBase>();
        for (var index = 0; index < bytes.Length; index++)
        {
            if (bytes[index] != 0x28)
            {
                continue;
            }

            var token = BitConverter.ToInt32(bytes, index + 1);
            calls.Add(Constructor.Module.ResolveMethod(token)!);
            index += sizeof(int);
        }

        Require(calls.Count == 3, "The constructor must contain exactly the base call and two property writes.");
        Require(
            calls[0].DeclaringType == typeof(RoutedEventArgs) && calls[0].Name == ".ctor",
            "The base constructor must run first.");
        Require(
            calls[1].DeclaringType == typeof(CalendarDateChangedEventArgs) && calls[1].Name == "set_RemovedDate",
            "RemovedDate must be written first.");
        Require(
            calls[2].DeclaringType == typeof(CalendarDateChangedEventArgs) && calls[2].Name == "set_AddedDate",
            "AddedDate must be written second.");
    }

    private static CalendarDateChangedEventArgs Create(DateTime? removedDate, DateTime? addedDate) =>
        (CalendarDateChangedEventArgs)Constructor.Invoke([removedDate, addedDate]);

    private static void VerifyAutoProperty(Type type, string propertyName, string fieldName)
    {
        var property = type.GetProperty(propertyName, Declared)!;
        Require(
            property.Attributes == PropertyAttributes.None && property.PropertyType == typeof(DateTime?),
            $"{propertyName} property metadata must match.");
        Require(property.GetIndexParameters().Length == 0, $"{propertyName} must not be indexed.");
        Require(property.GetCustomAttributesData().Count == 0, $"{propertyName} must not gain property attributes.");
        Require(
            property.GetRequiredCustomModifiers().Length == 0 &&
            property.GetOptionalCustomModifiers().Length == 0,
            $"{propertyName} must not gain custom modifiers.");

        var getter = property.GetMethod!;
        var setter = property.GetSetMethod(nonPublic: true)!;
        VerifyAccessor(getter, MethodAttributes.Public, typeof(DateTime?), []);
        VerifyAccessor(setter, MethodAttributes.Private, typeof(void), [typeof(DateTime?)]);
        Require(property.GetSetMethod() is null, $"{propertyName} setter must remain private.");
        Require(setter.GetParameters()[0].Name == "value", $"{propertyName} setter parameter name must match.");

        var field = type.GetField(fieldName, Declared)!;
        Require(
            field.FieldType == typeof(DateTime?) && field.Attributes == FieldAttributes.Private,
            $"{propertyName} backing field metadata must match.");
        var attributes = field.GetCustomAttributesData();
        Require(
            attributes.Count == 1 && attributes[0].AttributeType == typeof(CompilerGeneratedAttribute),
            $"{propertyName} backing field must carry only CompilerGeneratedAttribute.");
    }

    private static void VerifyAccessor(
        MethodInfo method,
        MethodAttributes access,
        Type returnType,
        Type[] parameterTypes)
    {
        Require(
            method.Attributes == (access | MethodAttributes.HideBySig | MethodAttributes.SpecialName),
            $"{method.Name} flags must match.");
        Require(
            method.MethodImplementationFlags == MethodImplAttributes.IL,
            $"{method.Name} must remain IL implemented.");
        Require(method.ReturnType == returnType, $"{method.Name} return type must match.");
        Require(
            method.GetParameters().Select(static value => value.ParameterType).SequenceEqual(parameterTypes),
            $"{method.Name} parameter types must match.");
        var attributes = method.GetCustomAttributesData();
        Require(
            attributes.Count == 1 && attributes[0].AttributeType == typeof(CompilerGeneratedAttribute),
            $"{method.Name} must carry only CompilerGeneratedAttribute.");
    }

    private static void VerifyParameters(MethodBase method, Type[] parameterTypes, string[] parameterNames)
    {
        var parameters = method.GetParameters();
        Require(
            parameters.Select(static value => value.ParameterType).SequenceEqual(parameterTypes),
            $"{method.Name} parameter types must match.");
        Require(
            parameters.Select(static value => value.Name).SequenceEqual(parameterNames),
            $"{method.Name} parameter names must match.");
        foreach (var parameter in parameters)
        {
            Require(parameter.Attributes == ParameterAttributes.None, $"{method.Name} parameter flags must match.");
            Require(
                parameter.GetCustomAttributesData().Count == 0,
                $"{method.Name} parameters must not gain attributes.");
            Require(
                parameter.GetRequiredCustomModifiers().Length == 0 &&
                parameter.GetOptionalCustomModifiers().Length == 0,
                $"{method.Name} parameters must not gain custom modifiers.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
