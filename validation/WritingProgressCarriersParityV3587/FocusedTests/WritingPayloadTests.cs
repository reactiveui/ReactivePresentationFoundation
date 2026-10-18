// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Documents.Serialization;

namespace WritingPayloadParityV3579.FocusedTests;

/// <summary>Checks passive writing payload values and canonical declarations.</summary>
public sealed class WritingPayloadTests
{
    /// <summary>Errors preserve null and exact exception identity without throwing.</summary>
    [Test]
    public void CancellationIdentity()
    {
        Exception?[] errors =
        [
            null,
            new InvalidOperationException("cancel"),
            new OperationCanceledException(),
            new AggregateException(new InvalidOperationException())
        ];
        foreach (var error in errors)
        {
            var args = new WritingCancelledEventArgs(error!);
            Require(ReferenceEquals(args.Error, error), "The exact exception or null is returned.");
        }
    }

    /// <summary>All levels and boundary numbers and percentages pass through unchanged.</summary>
    [Test]
    public void ProgressMatrix()
    {
        const int MatrixRows = 840;
        WritingProgressChangeLevel[] levels =
        [
            WritingProgressChangeLevel.None,
            WritingProgressChangeLevel.FixedDocumentSequenceWritingProgress,
            WritingProgressChangeLevel.FixedDocumentWritingProgress,
            WritingProgressChangeLevel.FixedPageWritingProgress,
            (WritingProgressChangeLevel)int.MinValue,
            (WritingProgressChangeLevel)int.MaxValue
        ];
        int[] numbers = [int.MinValue, -1, 0, 1, int.MaxValue];
        var rows = 0;
        foreach (var level in levels)
        {
            foreach (var number in numbers)
            {
                rows += CheckPercentagesAndStates(level, number);
            }
        }

        Require(rows == MatrixRows, "The full raw matrix contains 840 cases.");
        var state = new List<int>();
        var identity = new WritingProgressChangedEventArgs(WritingProgressChangeLevel.None, 0, 0, state);
        state.Add(1);
        Require(
            ReferenceEquals(identity.UserState, state) && ((List<int>)identity.UserState!).Count == 1,
            "User state is retained without cloning.");
    }

    /// <summary>Class ownership, parameters, attributes and property shapes match the reference.</summary>
    [Test]
    public void ClassMetadata()
    {
        CheckClass(
            typeof(WritingCancelledEventArgs),
            typeof(EventArgs),
            [typeof(Exception)],
            ["exception"],
            [nameof(WritingCancelledEventArgs.Error)],
            [typeof(Exception)]);
        CheckClass(
            typeof(WritingProgressChangedEventArgs),
            typeof(ProgressChangedEventArgs),
            [typeof(WritingProgressChangeLevel), typeof(int), typeof(int), typeof(object)],
            ["writingLevel", "number", "progressPercentage", "state"],
            [nameof(WritingProgressChangedEventArgs.Number), nameof(WritingProgressChangedEventArgs.WritingLevel)],
            [typeof(int), typeof(WritingProgressChangeLevel)]);
    }

    /// <summary>Both handlers preserve exact sender and payload identities and null values.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Typed callbacks mutate observations; dataflow analysis does not track callback writes.")]
    public void DelegateTransport()
    {
        const int CancellationNullCalls = 2;
        const int ProgressIdentityCalls = 3;
        const int ProgressNullCalls = 4;
        object? senderSeen = new();
        EventArgs? argsSeen = EventArgs.Empty;
        var calls = 0;
        WritingCancelledEventHandler cancelled = ObserveCancellation;
        WritingProgressChangedEventHandler progress = ObserveProgress;
        var sender = new object();
        var cancellation = new WritingCancelledEventArgs(new InvalidOperationException());
        cancelled(sender, cancellation);
        Require(calls == 1 && ReferenceEquals(senderSeen, sender) && ReferenceEquals(argsSeen, cancellation), "Cancellation transports identities.");
        cancelled(null!, null!);
        Require(calls == CancellationNullCalls && senderSeen is null && argsSeen is null, "Cancellation transports null.");
        var payload = new WritingProgressChangedEventArgs(WritingProgressChangeLevel.None, 0, 0, sender);
        progress(sender, payload);
        Require(calls == ProgressIdentityCalls && ReferenceEquals(senderSeen, sender) && ReferenceEquals(argsSeen, payload), "Progress transports identities.");
        progress(null!, null!);
        Require(calls == ProgressNullCalls && senderSeen is null && argsSeen is null, "Progress transports null.");
        CheckDelegate(typeof(WritingCancelledEventHandler), typeof(WritingCancelledEventArgs));
        CheckDelegate(typeof(WritingProgressChangedEventHandler), typeof(WritingProgressChangedEventArgs));

        void ObserveCancellation(object? source, WritingCancelledEventArgs? e)
        {
            senderSeen = source;
            argsSeen = e;
            calls++;
        }

        void ObserveProgress(object? source, WritingProgressChangedEventArgs? e)
        {
            senderSeen = source;
            argsSeen = e;
            calls++;
        }
    }

    /// <summary>Checks every percentage and state for one level and number.</summary>
    /// <param name="level">The raw writing level.</param>
    /// <param name="number">The raw sequence number.</param>
    /// <returns>The number of checked rows.</returns>
    private static int CheckPercentagesAndStates(WritingProgressChangeLevel level, int number)
    {
        const int HalfPercentage = 50;
        const int FullPercentage = 100;
        const int ExcessPercentage = 101;
        const int BoxedState = 42;
        int[] percentages = [int.MinValue, -1, 0, HalfPercentage, FullPercentage, ExcessPercentage, int.MaxValue];
        var state = new List<int>();
        object?[] states = [null, state, "state", BoxedState];
        var rows = 0;
        foreach (var percentage in percentages)
        {
            foreach (var token in states)
            {
                var args = new WritingProgressChangedEventArgs(level, number, percentage, token!);
                Require(args.Number == number && args.WritingLevel == level, "Level and number are unvalidated exact values.");
                Require(
                    args.ProgressPercentage == percentage && ReferenceEquals(args.UserState, token),
                    "BCL progress and state preserve values and identity.");
                rows++;
            }
        }

        return rows;
    }

    /// <summary>Checks a canonical payload class.</summary>
    /// <param name="type">The class.</param>
    /// <param name="baseType">The base.</param>
    /// <param name="parameterTypes">Constructor parameter types.</param>
    /// <param name="names">Constructor parameter names.</param>
    /// <param name="properties">Property names.</param>
    /// <param name="propertyTypes">Property types.</param>
    private static void CheckClass(Type type, Type baseType, Type[] parameterTypes, string[] names, string[] properties, Type[] propertyTypes)
    {
        const BindingFlags Members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == baseType, "Class shape and real base match.");
        Require(
            type.Assembly.GetName().Name == "PresentationFramework" && type.Namespace == "System.Windows.Documents.Serialization",
            "Canonical owner and namespace match.");
        Require(type.GetCustomAttributesData().Count == 0 && !type.IsGenericType, "Class has no additional attributes or generic parameters.");
        CheckConstructor(type, parameterTypes, names);
        Require(type.GetProperties(Members).Length == properties.Length, "No additional public properties exist.");
        for (var i = 0; i < properties.Length; i++)
        {
            CheckProperty(type.GetProperty(properties[i], Members)!, propertyTypes[i]);
        }

        CheckGetters(type, properties);

        Require(
            type.GetFields(Members).Length == 0 && type.GetEvents(Members).Length == 0 && type.GetNestedTypes(Members).Length == 0,
            "No extra public declarations exist.");
    }

    /// <summary>Checks the exact declared getter set.</summary>
    /// <param name="type">The payload class.</param>
    /// <param name="properties">The canonical property names.</param>
    private static void CheckGetters(Type type, string[] properties)
    {
        const BindingFlags Members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(Members);
        Require(methods.Length == properties.Length, "Only canonical getters are declared.");
        foreach (var property in properties)
        {
            var matches = 0;
            foreach (var method in methods)
            {
                if (method.Name == $"get_{property}")
                {
                    matches++;
                }
            }

            Require(matches == 1, "Only canonical getters are declared.");
        }
    }

    /// <summary>Checks constructor signature, flags, attributes and reference nullability.</summary>
    /// <param name="type">The payload class.</param>
    /// <param name="parameterTypes">The canonical parameter types.</param>
    /// <param name="names">The canonical parameter names.</param>
    private static void CheckConstructor(Type type, Type[] parameterTypes, string[] names)
    {
        var constructors = type.GetConstructors();
        Require(constructors.Length == 1, "Exactly one public constructor exists.");
        var constructor = constructors[0];
        Require(constructor.GetCustomAttributesData().Count == 0, "Constructor has no additional attributes.");
        var parameters = constructor.GetParameters();
        Require(parameters.Length == names.Length && parameters.Length == parameterTypes.Length, "Constructor signature matches.");
        for (var i = 0; i < parameters.Length; i++)
        {
            Require(parameters[i].Name == names[i] && parameters[i].ParameterType == parameterTypes[i], "Constructor signature matches.");
        }

        var context = new NullabilityInfoContext();
        Require(Array.TrueForAll(parameters, static p => !p.IsOptional && p.GetCustomAttributesData().Count == 0), "Constructor parameters have no added flags or attributes.");
        foreach (var parameter in parameters)
        {
            Require(
                parameter.ParameterType.IsValueType || context.Create(parameter).ReadState == NullabilityState.Unknown,
                "Reference parameters remain oblivious.");
        }
    }

    /// <summary>Checks one canonical getter-only declared property.</summary>
    /// <param name="property">The property to inspect.</param>
    /// <param name="propertyType">The canonical property type.</param>
    private static void CheckProperty(PropertyInfo property, Type propertyType)
    {
        Require(
            property.PropertyType == propertyType && property.SetMethod is null && property.GetIndexParameters().Length == 0,
            "Property shape matches.");
        Require(
            property.GetCustomAttributesData().Count == 0 && property.GetMethod!.GetCustomAttributesData().Count == 0,
            "Property and getter have no added attributes.");
        Require(property.GetMethod!.IsPublic && !property.GetMethod.IsStatic && !property.GetMethod.IsVirtual, "Getter flags match.");
        if (property.PropertyType.IsValueType)
        {
            return;
        }

        var context = new NullabilityInfoContext();
        Require(context.Create(property).ReadState == NullabilityState.Unknown, "Reference property remains oblivious.");
    }

    /// <summary>Checks a canonical handler signature.</summary>
    /// <param name="type">The handler.</param>
    /// <param name="payload">The payload class.</param>
    private static void CheckDelegate(Type type, Type payload)
    {
        Require(
            type.IsPublic && type.IsSealed && type.BaseType == typeof(MulticastDelegate) && type.Assembly == payload.Assembly,
            "Handler shape and ownership match.");
        Require(type.Namespace == payload.Namespace && !type.IsGenericType, "Handler namespace and arity match.");
        var invoke = type.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        string[] names = ["sender", "e"];
        Type[] parameterTypes = [typeof(object), payload];
        Require(invoke.ReturnType == typeof(void) && parameters.Length == names.Length, "Invoke parameter names and return type match.");
        Require(parameters.Length == parameterTypes.Length, "Invoke parameter types match.");
        var context = new NullabilityInfoContext();
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            Require(parameter.Name == names[i], "Invoke parameter names and return type match.");
            Require(parameter.ParameterType == parameterTypes[i], "Invoke parameter types match.");
            Require(
                context.Create(parameter).ReadState == NullabilityState.Unknown && parameter.GetCustomAttributesData().Count == 0 && !parameter.IsOptional,
                "Handler arguments remain oblivious and unadorned.");
        }
    }

    /// <summary>Rejects a failed contract assertion.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">Failure detail.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
