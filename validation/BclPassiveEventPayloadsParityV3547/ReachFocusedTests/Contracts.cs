// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Xps.Serialization;

namespace ReachPassiveEventPayloadsParityV3543.FocusedTests;

/// <summary>Tests passive payload snapshots and their BCL completion and progress contracts.</summary>
public sealed class Contracts
{
    /// <summary>Completion forwards all error, cancellation and state combinations to the BCL base.</summary>
    [Test]
    public void CompletionPreservesIndependentErrorCancellationAndState()
    {
        const int StateValue = 17;
        Exception?[] errors = [null, new InvalidOperationException("original error")];
        object?[] states = [null, new object(), new int[] { StateValue }];
        foreach (var error in errors)
        {
            foreach (var canceled in new[] { false, true })
            {
                foreach (var state in states)
                {
                    AsyncCompletedEventArgs baseView = new XpsSerializationCompletedEventArgs(canceled: canceled, state: state!, exception: error!);
                    Require(ReferenceEquals(baseView.Error, error), "The original error must be retained even when canceled.");
                    Require(baseView.Cancelled == canceled, "Cancellation must be independent of error and state.");
                    Require(ReferenceEquals(baseView.UserState, state), "The original state must be retained by identity.");
                }
            }
        }
    }

    /// <summary>Progress preserves raw values, including undefined levels and values outside customary ranges.</summary>
    [Test]
    public void ProgressPreservesEveryRawInput()
    {
        int[] levels = [int.MinValue, -1, 0, 1, 2, 3, int.MaxValue];
        int[] pages = [int.MinValue, -1, 0, 1, int.MaxValue];
        int[] percentages = [int.MinValue, -1, 0, 50, 100, 101, int.MaxValue];
        object?[] tokens = [null, new object()];
        foreach (var level in levels)
        {
            foreach (var page in pages)
            {
                foreach (var percentage in percentages)
                {
                    foreach (var token in tokens)
                    {
                        var payload = new XpsSerializationProgressChangedEventArgs(
                            writingLevel: (XpsWritingProgressChangeLevel)level,
                            pageNumber: page,
                            progressPercentage: percentage,
                            userToken: token!);
                        ProgressChangedEventArgs baseView = payload;
                        Require((int)payload.WritingLevel == level, "Writing level must retain every bit pattern.");
                        Require(payload.PageNumber == page, "Page number must retain its signed value.");
                        Require(baseView.ProgressPercentage == percentage, "The BCL percentage must remain unvalidated.");
                        Require(ReferenceEquals(baseView.UserState, token), "The BCL state must retain token identity.");
                    }
                }
            }
        }
    }

    /// <summary>Separate payloads retain their own data while state remains a shared reference.</summary>
    [Test]
    public void PayloadsRemainIndependentAndStateIsNotCloned()
    {
        const int FirstPage = 7;
        const int FirstPercentage = 25;
        const int SecondPage = -3;
        const int MutatedStateCount = 2;
        var state = new List<int> { 1 };
        var first = new XpsSerializationProgressChangedEventArgs(XpsWritingProgressChangeLevel.FixedPageWritingProgress, FirstPage, FirstPercentage, state);
        var second = new XpsSerializationProgressChangedEventArgs(XpsWritingProgressChangeLevel.None, SecondPage, -1, state);
        var completed = new XpsSerializationCompletedEventArgs(false, state, null!);
        state.Add(MutatedStateCount);
        Require(
            first.PageNumber == FirstPage && first.WritingLevel == XpsWritingProgressChangeLevel.FixedPageWritingProgress && first.ProgressPercentage == FirstPercentage,
            "First payload must retain its data.");
        Require(
            second.PageNumber == SecondPage && second.WritingLevel == XpsWritingProgressChangeLevel.None && second.ProgressPercentage == -1,
            "Second payload must retain its data.");
        Require(
            ReferenceEquals(first.UserState, state) && ReferenceEquals(second.UserState, state) && ReferenceEquals(completed.UserState, state),
            "State references must not be cloned.");
        Require(((List<int>)completed.UserState!).Count == MutatedStateCount, "Mutations to the shared state must remain visible.");
    }

    /// <summary>Companion delegates deliver identical sender and payload references without registration.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Typed delegates mutate captured observations; dataflow analysis does not track callback writes.")]
    public void DelegatesDeliverReferencesAndAllowNullArguments()
    {
        object? observedSender = new();
        XpsSerializationCompletedEventArgs? observedCompletion = null;
        XpsSerializationProgressChangedEventArgs? observedProgress = null;
        var sender = new object();
        var completed = new XpsSerializationCompletedEventArgs(true, sender, null!);
        var progress = new XpsSerializationProgressChangedEventArgs(XpsWritingProgressChangeLevel.None, 0, 0, sender);
        XpsSerializationCompletedEventHandler completionHandler = ObserveCompletion;
        XpsSerializationProgressChangedEventHandler progressHandler = ObserveProgress;
        completionHandler(sender, completed);
        Require(ReferenceEquals(observedSender, sender) && ReferenceEquals(observedCompletion, completed), "Completion references must be unchanged.");
        progressHandler(sender, progress);
        Require(ReferenceEquals(observedSender, sender) && ReferenceEquals(observedProgress, progress), "Progress references must be unchanged.");
        completionHandler(null!, null!);
        Require(observedSender is null && observedCompletion is null, "The delegate does not validate null completion arguments.");
        progressHandler(null!, null!);
        Require(observedSender is null && observedProgress is null, "The delegate does not validate null progress arguments.");

        void ObserveCompletion(object? source, XpsSerializationCompletedEventArgs? args)
        {
            observedSender = source;
            observedCompletion = args;
        }

        void ObserveProgress(object? source, XpsSerializationProgressChangedEventArgs? args)
        {
            observedSender = source;
            observedProgress = args;
        }
    }

    /// <summary>Ownership, inheritance, constructor names, properties and oblivious annotations match the pinned reference.</summary>
    [Test]
    public void PublicShapeMatchesCanonicalContracts()
    {
        VerifyPayload(
            typeof(XpsSerializationCompletedEventArgs),
            typeof(AsyncCompletedEventArgs),
            [typeof(bool), typeof(object), typeof(Exception)],
            ["canceled", "state", "exception"],
            []);
        VerifyPayload(
            typeof(XpsSerializationProgressChangedEventArgs),
            typeof(ProgressChangedEventArgs),
            [typeof(XpsWritingProgressChangeLevel), typeof(int), typeof(int), typeof(object)],
            ["writingLevel", "pageNumber", "progressPercentage", "userToken"],
            [("PageNumber", typeof(int)), ("WritingLevel", typeof(XpsWritingProgressChangeLevel))]);
        VerifyDelegate(typeof(XpsSerializationCompletedEventHandler), typeof(XpsSerializationCompletedEventArgs));
        VerifyDelegate(typeof(XpsSerializationProgressChangedEventHandler), typeof(XpsSerializationProgressChangedEventArgs));
    }

    /// <summary>Checks the declared public payload metadata.</summary>
    /// <param name="type">The payload type to inspect.</param>
    /// <param name="baseType">The canonical BCL base type.</param>
    /// <param name="parameterTypes">The canonical constructor parameter types.</param>
    /// <param name="parameterNames">The canonical constructor parameter names.</param>
    /// <param name="properties">The canonical declared properties.</param>
    private static void VerifyPayload(Type type, Type baseType, Type[] parameterTypes, string[] parameterNames, (string Name, Type Type)[] properties)
    {
        Require(type.Assembly.GetName().Name == "ReachFramework", "Physical ownership must be ReachFramework.");
        Require(
            type.Namespace == "System.Windows.Xps.Serialization" && type.IsPublic && !type.IsSealed && type.BaseType == baseType,
            "Inheritance and type visibility must match.");
        Require(type.GetCustomAttributesData().Count == 0, "Canonical payload types declare no custom attributes.");
        var constructors = type.GetConstructors();
        Require(constructors.Length == 1, "Exactly one public constructor is expected.");
        Require(constructors[0].GetCustomAttributesData().Count == 0, "Canonical constructors declare no custom attributes.");
        VerifyConstructorParameters(constructors[0].GetParameters(), parameterTypes, parameterNames);
        const BindingFlags Members = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        Require(type.GetProperties(Members).Length == properties.Length, "Only canonical payload properties are declared.");
        Require(type.GetMethods(Members).Length == properties.Length, "Only the canonical getters may be declared public methods.");
        Require(type.GetFields(Members).Length == 0, "No public fields may be introduced.");
        Require(type.GetEvents(Members).Length == 0, "Passive payloads declare no events.");
        foreach (var property in properties)
        {
            var member = type.GetProperty(property.Name)!;
            Require(
                member.PropertyType == property.Type && member.GetMethod is { IsPublic: true } && member.SetMethod is null,
                "Payload properties must have public getters and no setters.");
            Require(
                !member.GetMethod!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)),
                "Getters must not acquire compiler-generated metadata.");
            Require(
                member.GetCustomAttributesData().Count == 0 && member.GetMethod!.GetCustomAttributesData().Count == 0,
                "Canonical properties and getters declare no custom attributes.");
        }
    }

    /// <summary>Checks constructor parameter identity and oblivious nullability.</summary>
    /// <param name="parameters">The reflected constructor parameters.</param>
    /// <param name="parameterTypes">The canonical parameter types.</param>
    /// <param name="parameterNames">The canonical parameter names.</param>
    private static void VerifyConstructorParameters(ParameterInfo[] parameters, Type[] parameterTypes, string[] parameterNames)
    {
        Require(parameters.Length == parameterTypes.Length, "Constructor arity must match.");
        var nullability = new NullabilityInfoContext();
        for (var index = 0; index < parameters.Length; index++)
        {
            Require(
                parameters[index].Name == parameterNames[index] && parameters[index].ParameterType == parameterTypes[index],
                "Constructor parameter names and types must match.");
            if (!parameterTypes[index].IsValueType)
            {
                Require(nullability.Create(parameters[index]).ReadState == NullabilityState.Unknown, "WPF reference parameters have oblivious nullability.");
            }
        }
    }

    /// <summary>Checks delegate ownership and Invoke metadata.</summary>
    /// <param name="type">The delegate type to inspect.</param>
    /// <param name="payloadType">The canonical event payload type.</param>
    private static void VerifyDelegate(Type type, Type payloadType)
    {
        Require(
            type.Assembly.GetName().Name == "ReachFramework" && type.Namespace == "System.Windows.Xps.Serialization",
            "Delegate ownership must match the payload.");
        Require(type.IsPublic && type.IsSealed && type.BaseType == typeof(MulticastDelegate), "The handler must be a public sealed delegate.");
        var invoke = type.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        Require(invoke.ReturnType == typeof(void) && parameters.Length == 2, "Invoke must return void and take two parameters.");
        Require(parameters[0].Name == "sender" && parameters[0].ParameterType == typeof(object), "The first parameter must be object sender.");
        Require(parameters[1].Name == "e" && parameters[1].ParameterType == payloadType, "The second parameter must be the canonical payload named e.");
        var nullability = new NullabilityInfoContext();
        Require(
            nullability.Create(parameters[0]).ReadState == NullabilityState.Unknown && nullability.Create(parameters[1]).ReadState == NullabilityState.Unknown,
            "Delegate parameters have oblivious nullability.");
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
