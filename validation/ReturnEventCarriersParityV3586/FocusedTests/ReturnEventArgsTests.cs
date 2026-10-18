// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Navigation;

namespace NextPassiveEventArgsParityV3573.FocusedTests;

/// <summary>Checks complete passive return-value behavior and public metadata.</summary>
public sealed class ReturnEventArgsTests
{
    /// <summary>The expected number of constructors, delegate parameters, or completed callbacks.</summary>
    private const int PairCount = 2;

    /// <summary>The marker for a callback that must be skipped after an exception.</summary>
    private const int ThirdCall = 3;

    /// <summary>The non-null value assigned to a nullable result.</summary>
    private const int NullableValue = 42;

    /// <summary>The negative nullable value supplied to a constructor.</summary>
    private const int NegativeNullableValue = -42;

    /// <summary>The result before multicast callbacks mutate the payload.</summary>
    private const int InitialResult = 17;

    /// <summary>The result written by the first multicast callback.</summary>
    private const int MutatedResult = 23;

    /// <summary>The flags selecting only public members declared on the inspected type.</summary>
    private const BindingFlags Members = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

    /// <summary>Both constructors and accessors preserve values and default values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValueAndReferenceBehavior()
    {
        var value = new ReturnEventArgs<int>();
        await Assert.That(value.Result == 0).IsTrue();
        value.Result = int.MinValue;
        await Assert.That(value.Result == int.MinValue).IsTrue();
        var maximum = new ReturnEventArgs<int>(int.MaxValue);
        await Assert.That(maximum.Result == int.MaxValue).IsTrue();
        var empty = new ReturnEventArgs<object>();
        await Assert.That(empty.Result is null).IsTrue();
        var state = new List<int> { 1 };
        var reference = new ReturnEventArgs<object>(state);
        state.Add(PairCount);
        await Assert.That(ReferenceEquals(reference.Result, state) && ((List<int>)reference.Result).Count == PairCount).IsTrue();
        reference.Result = null!;
        await Assert.That(reference.Result is null).IsTrue();
        var nullable = new ReturnEventArgs<int?>(null);
        await Assert.That(nullable.Result is null).IsTrue();
        var defaultNullable = new ReturnEventArgs<int?>();
        await Assert.That(defaultNullable.Result is null).IsTrue();
        nullable.Result = NullableValue;
        await Assert.That(nullable.Result).IsEqualTo(NullableValue);
        nullable.Result = null;
        await Assert.That(nullable.Result is null).IsTrue();
        var suppliedNullable = new ReturnEventArgs<int?>(NegativeNullableValue);
        await Assert.That(suppliedNullable.Result).IsEqualTo(NegativeNullableValue);
        var suppliedNull = new ReturnEventArgs<object>(null!);
        await Assert.That(suppliedNull.Result is null).IsTrue();
        var replacement = new object();
        reference.Result = replacement;
        await Assert.That(ReferenceEquals(reference.Result, replacement)).IsTrue();
        reference.Result = state;
        await Assert.That(ReferenceEquals(reference.Result, state)).IsTrue();
        value.Result = 0;
        await Assert.That(value.Result).IsEqualTo(0);
    }

    /// <summary>The generic class retains the exact canonical public declaration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicClassMetadata()
    {
        var type = typeof(ReturnEventArgs<>);
        await Assert.That(type.Assembly.GetName().Name == "PresentationFramework").IsTrue();
        await Assert.That(type.Namespace == "System.Windows.Navigation" && type.IsPublic && !type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType == typeof(EventArgs) && type.GetCustomAttributesData().Count == 0).IsTrue();
        var generic = await CheckGenericParameter(type);
        await CheckConstructors(type, generic);
        await CheckProperty(type, generic);
        await CheckDeclaredMembers(type);
    }

    /// <summary>The generic delegate retains its signature and transports exact references or null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DelegateContractAndTransport()
    {
        var type = typeof(ReturnEventHandler<>);
        await Assert.That(type.Assembly == typeof(ReturnEventArgs<>).Assembly && type.Namespace == "System.Windows.Navigation").IsTrue();
        await Assert.That(type.IsPublic && type.IsSealed && type.BaseType == typeof(MulticastDelegate)).IsTrue();
        var generic = await CheckGenericParameter(type);
        await CheckDelegateSignature(type, generic);
        await CheckDelegateTransport();
    }

    /// <summary>Multicast invocation preserves order and exposes payload mutation to later handlers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastPreservesOrderAndMutablePayload()
    {
        var calls = new List<int>();
        var payload = new ReturnEventArgs<int>(InitialResult);
        var observed = 0;
        ReturnEventHandler<int> first = First;
        ReturnEventHandler<int> second = Second;
        var handler = first + second;
        handler(null!, payload);
        await CheckTwoCalls(calls);
        await Assert.That(observed).IsEqualTo(MutatedResult);
        await Assert.That(payload.Result).IsEqualTo(MutatedResult);

        // <summary>Records the first invocation and mutates its shared payload.</summary>
        // <param name="sender">The sender required by the typed event delegate.</param>
        // <param name="e">The shared payload to mutate.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST1461", Justification = "Required typed callback parameters.")]
        void First(object sender, ReturnEventArgs<int> e)
        {
            calls.Add(1);
            e.Result = MutatedResult;
        }

        // <summary>Records the second invocation and observes the mutated result.</summary>
        // <param name="sender">The sender required by the typed event delegate.</param>
        // <param name="e">The shared payload whose result is observed.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST1461", Justification = "Required typed callback parameters.")]
        void Second(object sender, ReturnEventArgs<int> e)
        {
            calls.Add(PairCount);
            observed = e.Result;
        }
    }

    /// <summary>An exception stops multicast invocation and preserves the original exception instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastPreservesExceptionIdentity()
    {
        var expected = new InvalidOperationException("return-handler failure");
        Exception? observed = null;
        var calls = new List<int>();
        ReturnEventHandler<object> first = First;
        ReturnEventHandler<object> failing = Failing;
        ReturnEventHandler<object> last = Last;
        var handler = first + failing + last;
        try
        {
            handler(null!, null!);
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        await CheckTwoCalls(calls);

        // <summary>Records the callback before the throwing callback.</summary>
        // <param name="sender">The sender required by the typed event delegate.</param>
        // <param name="e">The payload required by the typed event delegate.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST1461", Justification = "Required typed callback parameters.")]
        void First(object sender, ReturnEventArgs<object> e) => calls.Add(1);

        // <summary>Records its invocation and throws the expected exception instance.</summary>
        // <param name="sender">The sender required by the typed event delegate.</param>
        // <param name="e">The payload required by the typed event delegate.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST1461", Justification = "Required typed callback parameters.")]
        void Failing(object sender, ReturnEventArgs<object> e)
        {
            calls.Add(PairCount);
            throw expected;
        }

        // <summary>Records an unexpected invocation after the throwing callback.</summary>
        // <param name="sender">The sender required by the typed event delegate.</param>
        // <param name="e">The payload required by the typed event delegate.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST1461", Justification = "Required typed callback parameters.")]
        void Last(object sender, ReturnEventArgs<object> e) => calls.Add(ThirdCall);
    }

    /// <summary>Checks the name, invariance, and lack of constraints on the generic parameter.</summary>
    /// <param name="type">The generic type definition to inspect.</param>
    /// <returns>The generic parameter after its metadata has been checked.</returns>
    private static async Task<Type> CheckGenericParameter(Type type)
    {
        var arguments = type.GetGenericArguments();
        await Assert.That(arguments.Length).IsEqualTo(1);
        var generic = arguments[0];
        await Assert.That(generic.Name == "T" && generic.GenericParameterAttributes == GenericParameterAttributes.None).IsTrue();
        await Assert.That(generic.GetGenericParameterConstraints().Length == 0 && generic.GetCustomAttributesData().Count == 0).IsTrue();
        return generic;
    }

    /// <summary>Checks that the class declares one empty and one result-taking constructor.</summary>
    /// <param name="type">The return-event class definition to inspect.</param>
    /// <param name="generic">The expected result parameter type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckConstructors(Type type, Type generic)
    {
        var constructors = type.GetConstructors();
        await Assert.That(constructors.Length).IsEqualTo(PairCount);
        var emptyCount = 0;
        var suppliedCount = 0;
        foreach (var constructor in constructors)
        {
            await Assert.That(constructor.GetCustomAttributesData().Count).IsEqualTo(0);
            var parameters = constructor.GetParameters();
            if (parameters.Length == 0)
            {
                emptyCount++;
            }
            else
            {
                await Assert.That(parameters.Length).IsEqualTo(1);
                suppliedCount++;
                await CheckConstructorParameter(parameters[0], generic);
            }
        }

        await Assert.That(emptyCount).IsEqualTo(1);
        await Assert.That(suppliedCount).IsEqualTo(1);
    }

    /// <summary>Checks the supplied-result constructor parameter and its nullability metadata.</summary>
    /// <param name="parameter">The supplied-result constructor parameter.</param>
    /// <param name="generic">The expected result parameter type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckConstructorParameter(ParameterInfo parameter, Type generic)
    {
        await Assert.That(parameter.ParameterType == generic && parameter.Name == "result" && !parameter.IsOptional).IsTrue();
        await Assert.That(parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributesData().Count == 0).IsTrue();
        var context = new NullabilityInfoContext();
        await Assert.That(context.Create(parameter).ReadState == NullabilityState.Unknown).IsTrue();
    }

    /// <summary>Checks the sole declared property and its public accessors.</summary>
    /// <param name="type">The return-event class definition to inspect.</param>
    /// <param name="generic">The expected result property type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckProperty(Type type, Type generic)
    {
        var properties = type.GetProperties(Members);
        await Assert.That(properties.Length).IsEqualTo(1);
        var property = properties[0];
        await Assert.That(property.Name == "Result" && property.PropertyType == generic && property.GetIndexParameters().Length == 0).IsTrue();
        await Assert.That(property.GetCustomAttributesData().Count == 0 && property.GetMethod!.GetCustomAttributesData().Count == 0).IsTrue();
        await Assert.That(property.SetMethod!.GetCustomAttributesData().Count == 0 && property.GetMethod!.IsPublic && property.SetMethod.IsPublic).IsTrue();
        await CheckAccessorNullability(property, generic);
    }

    /// <summary>Checks the setter parameter and the oblivious nullability of both accessors.</summary>
    /// <param name="property">The result property to inspect.</param>
    /// <param name="generic">The expected setter parameter type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckAccessorNullability(PropertyInfo property, Type generic)
    {
        var setterParameters = property.SetMethod!.GetParameters();
        await Assert.That(setterParameters.Length).IsEqualTo(1);
        var setterParameter = setterParameters[0];
        await Assert.That(setterParameter.Name == "value" && setterParameter.ParameterType == generic).IsTrue();
        var context = new NullabilityInfoContext();
        await Assert.That(context.Create(setterParameter).ReadState == NullabilityState.Unknown).IsTrue();
        await Assert.That(property.GetMethod!.ReturnParameter.GetCustomAttributesData().Count == 0).IsTrue();
        await Assert.That(context.Create(property.GetMethod.ReturnParameter).ReadState == NullabilityState.Unknown).IsTrue();
        await Assert.That(context.Create(property).ReadState == NullabilityState.Unknown && context.Create(property).WriteState == NullabilityState.Unknown).IsTrue();
    }

    /// <summary>Checks that the public declared surface contains only the result accessors.</summary>
    /// <param name="type">The return-event class definition to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckDeclaredMembers(Type type)
    {
        var methods = type.GetMethods(Members);
        await Assert.That(methods.Length).IsEqualTo(PairCount);
        var getters = 0;
        var setters = 0;
        foreach (var method in methods)
        {
            if (method.Name == "get_Result")
            {
                getters++;
            }
            else if (method.Name == "set_Result")
            {
                setters++;
            }
        }

        await Assert.That(getters).IsEqualTo(1);
        await Assert.That(setters).IsEqualTo(1);
        await Assert.That(type.GetFields(Members).Length == 0 && type.GetEvents(Members).Length == 0 && type.GetNestedTypes(Members).Length == 0).IsTrue();
    }

    /// <summary>Checks the delegate return type, parameter names, types, and nullability.</summary>
    /// <param name="type">The return-event delegate definition to inspect.</param>
    /// <param name="generic">The expected event-argument generic parameter.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckDelegateSignature(Type type, Type generic)
    {
        var invoke = type.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        await Assert.That(invoke.ReturnType == typeof(void) && parameters.Length == PairCount).IsTrue();
        await Assert.That(parameters[0].ParameterType == typeof(object) && parameters[0].Name == "sender").IsTrue();
        await Assert.That(parameters[1].ParameterType.GetGenericTypeDefinition() == typeof(ReturnEventArgs<>)).IsTrue();
        var arguments = parameters[1].ParameterType.GenericTypeArguments;
        await Assert.That(arguments.Length).IsEqualTo(1);
        await Assert.That(arguments[0] == generic && parameters[1].Name == "e").IsTrue();
        await Assert.That(Array.TrueForAll(parameters, static parameter => new NullabilityInfoContext().Create(parameter).ReadState == NullabilityState.Unknown)).IsTrue();
    }

    /// <summary>Checks that a typed callback receives the exact supplied references and nulls.</summary>
    /// <returns>The assertion task.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "Typed callbacks mutate captured observations; dataflow analysis does not track callback writes.")]
    private static async Task CheckDelegateTransport()
    {
        object? observedSender = null;
        ReturnEventArgs<object>? observedArgs = null;
        var calls = 0;
        ReturnEventHandler<object> handler = Observe;
        var sender = new object();
        var args = new ReturnEventArgs<object>(sender);
        handler(sender, args);
        await Assert.That(calls == 1 && ReferenceEquals(observedSender, sender) && ReferenceEquals(observedArgs, args)).IsTrue();
        handler(null!, null!);
        await Assert.That(calls == PairCount && observedSender is null && observedArgs is null).IsTrue();

        // <summary>Captures the sender and payload delivered by the typed delegate.</summary>
        // <param name="callbackSender">The sender reference delivered to the callback.</param>
        // <param name="e">The event-argument reference delivered to the callback.</param>
        void Observe(object callbackSender, ReturnEventArgs<object> e)
        {
            observedSender = callbackSender;
            observedArgs = e;
            calls++;
        }
    }

    /// <summary>Checks that precisely the first two callbacks ran in registration order.</summary>
    /// <param name="calls">The ordered callback markers to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckTwoCalls(List<int> calls)
    {
        await Assert.That(calls.Count).IsEqualTo(PairCount);
        await Assert.That(calls[0]).IsEqualTo(1);
        await Assert.That(calls[1]).IsEqualTo(PairCount);
    }
}
