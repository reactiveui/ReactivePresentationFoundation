// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the passive keyboard-event delegate contract.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1100", Justification = "The small exact metadata inventory is clearer as direct reflection assertions.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "The canonical delegate method and parameter counts are fixed metadata values.")]
public sealed class KeyboardEventHandlerTests
{
    /// <summary>Checks direct and multicast invocation without wrapper validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvocationPreservesReferencesAndMulticastOrder()
    {
        var sender = new object();
        var eventArgs = new KeyboardEventArgs(Keyboard.PrimaryDevice, int.MinValue);
        var calls = new List<int>();
        object? observedSender = null;
        KeyboardEventArgs? observedEventArgs = null;
        KeyboardEventHandler first = (actualSender, actualEventArgs) =>
        {
            calls.Add(1);
            observedSender = actualSender;
            observedEventArgs = actualEventArgs;
        };
        KeyboardEventHandler second = (_, _) => calls.Add(2);
        KeyboardEventHandler combined = first + second;

        combined(sender, eventArgs);

        await Assert.That(calls).IsEquivalentTo([1, 2], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedEventArgs).IsSameReferenceAs(eventArgs);

        calls.Clear();
        combined = (KeyboardEventHandler)Delegate.Remove(combined, first)!;
        combined(null!, null!);
        await Assert.That(calls).IsEquivalentTo([2], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Checks exact owner, type shape, runtime methods, parameters, and nullable-oblivious metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataMatchesWpfReferenceContract()
    {
        var type = typeof(KeyboardEventHandler);
        const BindingFlags declaredPublic = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public;

        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Input.KeyboardEventHandler");
        await Assert.That(type.Attributes).IsEqualTo(TypeAttributes.Public | TypeAttributes.Sealed);
        await Assert.That(type.BaseType).IsEqualTo(typeof(MulticastDelegate));
        await Assert.That(type.GetInterfaces()).IsEquivalentTo([typeof(ICloneable), typeof(System.Runtime.Serialization.ISerializable)]);
        await Assert.That(type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)).IsEmpty();
        await Assert.That(type.GetProperties(declaredPublic)).IsEmpty();
        await Assert.That(type.GetEvents(declaredPublic)).IsEmpty();

        var constructor = type.GetConstructors(declaredPublic).Single();
        await AssertParameters(constructor, [typeof(object), typeof(IntPtr)], ["object", "method"]);
        await Assert.That(constructor.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(constructor.GetMethodBody()).IsNull();

        var methods = type.GetMethods(declaredPublic).OrderBy(static method => method.Name, StringComparer.Ordinal).ToArray();
        await Assert.That(methods.Select(static method => method.Name)).IsEquivalentTo(["BeginInvoke", "EndInvoke", "Invoke"], TUnit.Assertions.Enums.CollectionOrdering.Matching);

        var invoke = methods.Single(static method => method.Name == "Invoke");
        await AssertRuntimeMethod(invoke, typeof(void));
        await AssertParameters(invoke, [typeof(object), typeof(KeyboardEventArgs)], ["sender", "e"]);

        var beginInvoke = methods.Single(static method => method.Name == "BeginInvoke");
        await AssertRuntimeMethod(beginInvoke, typeof(IAsyncResult));
        await AssertParameters(beginInvoke, [typeof(object), typeof(KeyboardEventArgs), typeof(AsyncCallback), typeof(object)], ["sender", "e", "callback", "object"]);

        var endInvoke = methods.Single(static method => method.Name == "EndInvoke");
        await AssertRuntimeMethod(endInvoke, typeof(void));
        await AssertParameters(endInvoke, [typeof(IAsyncResult)], ["result"]);

        var nullability = new NullabilityInfoContext();
        foreach (var parameter in invoke.GetParameters())
        {
            await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Verifies a delegate method's return type and runtime implementation.</summary>
    /// <param name="method">The method to verify.</param>
    /// <param name="returnType">The expected return type.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRuntimeMethod(MethodInfo method, Type returnType)
    {
        await Assert.That(method.ReturnType).IsEqualTo(returnType);
        await Assert.That(method.MethodImplementationFlags).IsEqualTo(MethodImplAttributes.Runtime);
        await Assert.That(method.GetMethodBody()).IsNull();
    }

    /// <summary>Verifies exact parameter types, names, and attributes.</summary>
    /// <param name="method">The method or constructor to inspect.</param>
    /// <param name="types">The expected parameter types in declaration order.</param>
    /// <param name="names">The expected parameter names in declaration order.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertParameters(MethodBase method, Type[] types, string[] names)
    {
        var parameters = method.GetParameters();
        await Assert.That(parameters.Select(static parameter => parameter.ParameterType)).IsEquivalentTo(types, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(parameters.Select(static parameter => parameter.Name!)).IsEquivalentTo(names, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(Array.TrueForAll(parameters, static parameter => parameter.Attributes == ParameterAttributes.None)).IsTrue();
    }
}
