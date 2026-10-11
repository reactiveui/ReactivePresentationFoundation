// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive input-method state-change carrier and delegate.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "Small reflection inventories make the exact WPF metadata contract explicit.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Documentation", "SST1600", Justification = "Private focused-test helpers are described by their callers and assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1463", Justification = "Internal WPF symbol names cannot be referenced directly from the external test assembly.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "Pinned enum values, member counts, and delegate arities are contract values.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1486", Justification = "Repeated state and delegate labels make the complete behavior matrix explicit.")]
public sealed class InputMethodStateChangedEventArgsTests
{
    private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>Every recognized internal state selects exactly its matching public property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatePropertiesAreOneHot()
    {
        var expectations = new (string State, string Property)[]
        {
            ("ImeState", nameof(InputMethodStateChangedEventArgs.IsImeStateChanged)),
            ("MicrophoneState", nameof(InputMethodStateChangedEventArgs.IsMicrophoneStateChanged)),
            ("HandwritingState", nameof(InputMethodStateChangedEventArgs.IsHandwritingStateChanged)),
            ("SpeechMode", nameof(InputMethodStateChangedEventArgs.IsSpeechModeChanged)),
            ("ImeConversionModeValues", nameof(InputMethodStateChangedEventArgs.IsImeConversionModeChanged)),
            ("ImeSentenceModeValues", nameof(InputMethodStateChangedEventArgs.IsImeSentenceModeChanged)),
        };

        foreach (var expectation in expectations)
        {
            var value = Create(expectation.State);
            foreach (var property in typeof(InputMethodStateChangedEventArgs).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                await Assert.That((bool)property.GetValue(value)!).IsEqualTo(property.Name == expectation.Property);
            }
        }
    }

    /// <summary>Invalid and undefined internal values report no public state as changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidStatesLeaveEveryPropertyFalse()
    {
        foreach (var value in new[] { Create("Invalid"), Create(-1), Create(int.MaxValue) })
        {
            await Assert.That(value.IsImeStateChanged).IsFalse();
            await Assert.That(value.IsMicrophoneStateChanged).IsFalse();
            await Assert.That(value.IsHandwritingStateChanged).IsFalse();
            await Assert.That(value.IsSpeechModeChanged).IsFalse();
            await Assert.That(value.IsImeConversionModeChanged).IsFalse();
            await Assert.That(value.IsImeSentenceModeChanged).IsFalse();
        }
    }

    /// <summary>The typed delegate preserves sender and payload identity, ordering, and removal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegateTransportsStateChange()
    {
        var sender = new object();
        var payload = Create("SpeechMode");
        var calls = new List<string>();
        object? observedSender = null;
        InputMethodStateChangedEventArgs? observedPayload = null;
        InputMethodStateChangedEventHandler first = (actualSender, actualPayload) =>
        {
            observedSender = actualSender;
            observedPayload = actualPayload;
            calls.Add("first");
        };
        InputMethodStateChangedEventHandler second = (_, _) => calls.Add("second");
        var combined = first + second;

        combined(sender, payload);
        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedPayload).IsSameReferenceAs(payload);
        await Assert.That(calls).IsEquivalentTo(["first", "second"], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        calls.Clear();
        combined -= first;
        combined!(null!, null!);
        await Assert.That(calls).IsEquivalentTo(["second"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The carrier and its private storage match the WPF 10.0.13 metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesExactCarrierMetadata()
    {
        var type = typeof(InputMethodStateChangedEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.BeforeFieldInit);
        await Assert.That(type.BaseType).IsEqualTo(typeof(EventArgs));
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetNestedTypes(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredMembers).Length).IsEqualTo(0);

        var fields = type.GetFields(DeclaredMembers);
        await Assert.That(fields.Length).IsEqualTo(1);
        var field = fields.Single();
        await Assert.That(field.Name).IsEqualTo("_statetype");
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Private);
        await Assert.That(field.FieldType.FullName).IsEqualTo("System.Windows.Input.InputMethodStateType");
        await Assert.That(field.GetCustomAttributesData().Count).IsEqualTo(0);

        var constructors = type.GetConstructors(DeclaredMembers);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors.Single();
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(constructor.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
        await AssertParameters(constructor.GetParameters(), ("statetype", field.FieldType));

        string[] expectedProperties =
        [
            nameof(InputMethodStateChangedEventArgs.IsImeStateChanged),
            nameof(InputMethodStateChangedEventArgs.IsMicrophoneStateChanged),
            nameof(InputMethodStateChangedEventArgs.IsHandwritingStateChanged),
            nameof(InputMethodStateChangedEventArgs.IsSpeechModeChanged),
            nameof(InputMethodStateChangedEventArgs.IsImeConversionModeChanged),
            nameof(InputMethodStateChangedEventArgs.IsImeSentenceModeChanged),
        ];
        var properties = type.GetProperties(DeclaredMembers);
        await Assert.That(properties.Length).IsEqualTo(expectedProperties.Length);
        await Assert.That(properties.Select(static value => value.Name)).IsEquivalentTo(expectedProperties, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        foreach (var property in properties)
        {
            await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
            await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
            await Assert.That(property.SetMethod).IsNull();
            await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
            var getter = property.GetMethod!;
            await Assert.That(getter.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName);
            await Assert.That(getter.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
            await Assert.That(getter.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
            await Assert.That(getter.GetParameters().Length).IsEqualTo(0);
            await Assert.That(getter.GetCustomAttributesData().Count).IsEqualTo(0);
            await Assert.That(getter.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    /// <summary>The internal discriminator has the canonical names and values used by the runtime carrier.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesExactInternalStateMetadata()
    {
        var stateType = GetStateType();
        await Assert.That(stateType.Attributes).IsEqualTo(TypeAttributes.Sealed);
        await Assert.That(stateType.BaseType).IsEqualTo(typeof(Enum));
        await Assert.That(Enum.GetUnderlyingType(stateType)).IsEqualTo(typeof(int));
        await Assert.That(stateType.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(stateType.GetProperties(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(stateType.GetMethods(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(stateType.GetEvents(DeclaredMembers).Length).IsEqualTo(0);

        string[] names =
        [
            "Invalid",
            "ImeState",
            "MicrophoneState",
            "HandwritingState",
            "SpeechMode",
            "ImeConversionModeValues",
            "ImeSentenceModeValues",
        ];
        await Assert.That(Enum.GetNames(stateType)).IsEquivalentTo(names, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Enum.GetValuesAsUnderlyingType(stateType).Cast<int>()).IsEquivalentTo(Enumerable.Range(0, names.Length), TUnit.Assertions.Enums.CollectionOrdering.Matching);

        var fields = stateType.GetFields(DeclaredMembers);
        await Assert.That(fields.Length).IsEqualTo(names.Length + 1);
        var valueField = fields.Single(static value => value.Name == "value__");
        await Assert.That(valueField.FieldType).IsEqualTo(typeof(int));
        await Assert.That(valueField.Attributes).IsEqualTo(FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName);
        foreach (var name in names)
        {
            var literal = fields.Single(value => value.Name == name);
            await Assert.That(literal.Attributes).IsEqualTo(FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault);
            await Assert.That(literal.GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    /// <summary>The handler has the canonical generated delegate surface and oblivious parameters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesExactDelegateMetadata()
    {
        var type = typeof(InputMethodStateChangedEventHandler);
        await Assert.That(type.Assembly).IsSameReferenceAs(typeof(InputMethodStateChangedEventArgs).Assembly);
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Sealed);
        await Assert.That(type.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetFields(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(type.GetProperties(DeclaredMembers).Length).IsEqualTo(0);
        await Assert.That(type.GetEvents(DeclaredMembers).Length).IsEqualTo(0);

        var constructor = type.GetConstructors(DeclaredMembers).Single();
        await Assert.That(constructor.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName);
        await Assert.That(constructor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(constructor.GetMethodBody()).IsNull();
        await AssertParameters(constructor.GetParameters(), ("object", typeof(object)), ("method", typeof(nint)));

        var methods = type.GetMethods(DeclaredMembers);
        await Assert.That(methods.Length).IsEqualTo(3);
        await AssertDelegateMethod(methods, "Invoke", typeof(void), ("sender", typeof(object)), ("e", typeof(InputMethodStateChangedEventArgs)));
        await AssertDelegateMethod(
            methods,
            "BeginInvoke",
            typeof(IAsyncResult),
            ("sender", typeof(object)),
            ("e", typeof(InputMethodStateChangedEventArgs)),
            ("callback", typeof(AsyncCallback)),
            ("object", typeof(object)));
        await AssertDelegateMethod(methods, "EndInvoke", typeof(void), ("result", typeof(IAsyncResult)));
    }

    private static Type GetStateType() => typeof(InputMethodStateChangedEventArgs).Assembly.GetType("System.Windows.Input.InputMethodStateType", throwOnError: true)!;

    private static InputMethodStateChangedEventArgs Create(string stateName) => Create(Enum.Parse(GetStateType(), stateName));

    private static InputMethodStateChangedEventArgs Create(int stateValue) => Create(Enum.ToObject(GetStateType(), stateValue));

    private static InputMethodStateChangedEventArgs Create(object state) =>
        (InputMethodStateChangedEventArgs)typeof(InputMethodStateChangedEventArgs)
            .GetConstructors(DeclaredMembers)
            .Single()
            .Invoke([state]);

    private static async Task AssertDelegateMethod(MethodInfo[] methods, string name, Type returnType, params (string Name, Type Type)[] expectedParameters)
    {
        var method = methods.Single(value => value.Name == name);
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(method.Attributes).IsEqualTo(MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot);
        await Assert.That(method.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(method.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.GetMethodBody()).IsNull();
        await AssertParameters(method.GetParameters(), expectedParameters);
    }

    private static async Task AssertParameters(ParameterInfo[] actual, params (string Name, Type Type)[] expected)
    {
        await Assert.That(actual.Length).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(actual[index].Name).IsEqualTo(expected[index].Name);
            await Assert.That(actual[index].ParameterType).IsEqualTo(expected[index].Type);
            await Assert.That(actual[index].Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(actual[index].GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }
}
