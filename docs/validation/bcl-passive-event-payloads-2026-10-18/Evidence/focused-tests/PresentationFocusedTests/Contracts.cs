// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Documents.Serialization;

namespace BclPassiveEventPayloadsParityV3547.PresentationFocusedTests;

/// <summary>Verifies physical ownership and the exact writing completion public contract.</summary>
public sealed class Contracts
{
    /// <summary>Writing completion is an oblivious PresentationFramework-owned BCL payload.</summary>
    [Test]
    public void ExactPublicShape()
    {
        var payload = typeof(WritingCompletedEventArgs);
        VerifyPayloadType(payload);
        VerifyConstructor(payload);
        VerifyDelegate(payload);
    }

    /// <summary>Shared state remains a reference, and a delegate can transport null arguments.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Typed delegates mutate captured observations; dataflow analysis does not track callback writes.")]
    public void MutableStateAndNullDelegateArguments()
    {
        const int MutatedStateCount = 2;
        var state = new List<int> { 1 };
        var error = new InvalidOperationException("original");
        var first = new WritingCompletedEventArgs(true, state, error);
        var second = new WritingCompletedEventArgs(false, null!, null!);
        state.Add(MutatedStateCount);
        Require(
            first.Cancelled && ReferenceEquals(first.Error, error) && ReferenceEquals(first.UserState, state),
            "Cancellation, error and state are independent preserved inputs.");
        Require(
            ((List<int>)first.UserState!).Count == MutatedStateCount && !second.Cancelled && second.Error is null && second.UserState is null,
            "Separate payloads retain independent status while mutations remain visible.");
        object? observedSender = new();
        WritingCompletedEventArgs? observedArgs = first;
        var calls = 0;
        WritingCompletedEventHandler handler = ObserveCompletion;
        handler(null!, null!);
        Require(calls == 1 && observedSender is null && observedArgs is null, "The delegate transports null sender and payload without validation.");

        void ObserveCompletion(object? sender, WritingCompletedEventArgs? e)
        {
            observedSender = sender;
            observedArgs = e;
            calls++;
        }
    }

    /// <summary>Checks class ownership, inheritance, attributes and declared members.</summary>
    /// <param name="payload">The payload type to inspect.</param>
    private static void VerifyPayloadType(Type payload)
    {
        Require(payload.Assembly.GetName().Name == "PresentationFramework", "The physical owner is PresentationFramework.");
        Require(
            payload.Namespace == "System.Windows.Documents.Serialization" && payload.IsPublic && !payload.IsSealed && !payload.IsAbstract,
            "The canonical namespace and extensible class visibility must match.");
        Require(payload.BaseType == typeof(AsyncCompletedEventArgs), "The base must be the real BCL AsyncCompletedEventArgs.");
        Require(payload.GetCustomAttributesData().Count == 0, "The canonical class declares no custom attributes.");
        const BindingFlags Members = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        Require(
            payload.GetProperties(Members).Length == 0 && payload.GetMethods(Members).Length == 0 && payload.GetFields(Members).Length == 0 && payload.GetEvents(Members).Length == 0,
            "No additional public payload members are permitted.");
    }

    /// <summary>Checks constructor arity, parameter identity, attributes and oblivious nullability.</summary>
    /// <param name="payload">The payload type to inspect.</param>
    private static void VerifyConstructor(Type payload)
    {
        const int ParameterCount = 3;
        var constructors = payload.GetConstructors();
        Require(constructors.Length == 1, "Exactly one public constructor is required.");
        var constructor = constructors[0];
        Require(constructor.GetCustomAttributesData().Count == 0, "The canonical constructor declares no custom attributes.");
        var parameters = constructor.GetParameters();
        Require(parameters.Length == ParameterCount, "The constructor has three parameters.");
        Require(
            parameters[0].ParameterType == typeof(bool) && parameters[0].Name == "cancelled",
            "The first parameter is bool cancelled, with two l characters.");
        Require(parameters[1].ParameterType == typeof(object) && parameters[1].Name == "state", "The second parameter is object state.");
        Require(parameters[2].ParameterType == typeof(Exception) && parameters[2].Name == "exception", "The third parameter is Exception exception.");
        var nullability = new NullabilityInfoContext();
        Require(
            nullability.Create(parameters[1]).ReadState == NullabilityState.Unknown && nullability.Create(parameters[2]).ReadState == NullabilityState.Unknown,
            "Reference parameters retain oblivious nullability.");
    }

    /// <summary>Checks companion delegate ownership and Invoke metadata.</summary>
    /// <param name="payload">The canonical payload type.</param>
    private static void VerifyDelegate(Type payload)
    {
        var handler = typeof(WritingCompletedEventHandler);
        Require(
            handler.Assembly == payload.Assembly && handler.Namespace == payload.Namespace && handler.IsPublic && handler.IsSealed && handler.BaseType == typeof(MulticastDelegate),
            "The public sealed delegate must share canonical physical ownership.");
        var invoke = handler.GetMethod("Invoke")!;
        var arguments = invoke.GetParameters();
        Require(invoke.ReturnType == typeof(void) && arguments.Length == 2, "Invoke returns void and takes two parameters.");
        Require(arguments[0].Name == "sender" && arguments[0].ParameterType == typeof(object), "The first delegate parameter is object sender.");
        Require(arguments[1].Name == "e" && arguments[1].ParameterType == payload, "The second delegate parameter is WritingCompletedEventArgs e.");
        var nullability = new NullabilityInfoContext();
        Require(
            nullability.Create(arguments[0]).ReadState == NullabilityState.Unknown && nullability.Create(arguments[1]).ReadState == NullabilityState.Unknown,
            "Delegate references retain oblivious nullability.");
    }

    /// <summary>Throws when a contract assertion fails.</summary>
    /// <param name="condition">Whether the contract holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
