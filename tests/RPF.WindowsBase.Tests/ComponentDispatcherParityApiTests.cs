// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the public ComponentDispatcher surface against the WPF WindowsBase contract.</summary>
public sealed class ComponentDispatcherParityApiTests
{
    /// <summary>The number of parameters that a thread-message delegate receives.</summary>
    private const int ThreadMessageParameterCount = 2;

    /// <summary>The complete public member set of WPF's static ComponentDispatcher class, sorted by name.</summary>
    private static readonly string[] ExpectedMembers =
    [
        "CurrentKeyboardMessage",
        "EnterThreadModal",
        "IsThreadModal",
        "LeaveThreadModal",
        "PopModal",
        "PushModal",
        "RaiseIdle",
        "RaiseThreadMessage",
        "ThreadFilterMessage",
        "ThreadIdle",
        "ThreadPreprocessMessage",
    ];

    /// <summary>The type is a public static class with no public or non-public instance constructors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentDispatcherIsAStaticClassWithoutInstanceConstructors()
    {
        var type = typeof(ComponentDispatcher);
        await Assert.That(type.IsAbstract && type.IsSealed).IsTrue();
        await Assert.That(type.IsPublic).IsTrue();
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(0);
    }

    /// <summary>The public static member names match WPF exactly, with no additional public surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicStaticMemberNamesMatchWpf()
    {
        var names = new List<string>();
        foreach (var member in typeof(ComponentDispatcher).GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (member is not MethodInfo { IsSpecialName: true })
            {
                names.Add(member.Name);
            }
        }

        await Assert.That(names).IsEquivalentTo(ExpectedMembers);
    }

    /// <summary>Properties, methods and return types keep WPF's read-only and void shapes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertiesAndMethodsKeepWpfShapes()
    {
        var type = typeof(ComponentDispatcher);
        var isThreadModal = type.GetProperty(nameof(ComponentDispatcher.IsThreadModal))!;
        var currentMessage = type.GetProperty(nameof(ComponentDispatcher.CurrentKeyboardMessage))!;
        await Assert.That(isThreadModal.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(isThreadModal.CanWrite).IsFalse();
        await Assert.That(currentMessage.PropertyType).IsEqualTo(typeof(MSG));
        await Assert.That(currentMessage.CanWrite).IsFalse();
        await Assert.That(type.GetMethod(nameof(ComponentDispatcher.PushModal))!.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(type.GetMethod(nameof(ComponentDispatcher.PopModal))!.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(type.GetMethod(nameof(ComponentDispatcher.RaiseIdle))!.ReturnType).IsEqualTo(typeof(void));
    }

    /// <summary>RaiseThreadMessage takes the message by reference and returns whether it was handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RaiseThreadMessageTakesMessageByReference()
    {
        var method = typeof(ComponentDispatcher).GetMethod(nameof(ComponentDispatcher.RaiseThreadMessage))!;
        var parameters = method.GetParameters();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(parameters.Length).IsEqualTo(1);
        await Assert.That(parameters[0].ParameterType.IsByRef).IsTrue();
        await Assert.That(parameters[0].ParameterType.GetElementType()).IsEqualTo(typeof(MSG));
    }

    /// <summary>Events use WPF's EventHandler and ThreadMessageEventHandler delegate types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsUseWpfDelegateTypes()
    {
        var type = typeof(ComponentDispatcher);
        await Assert.That(type.GetEvent(nameof(ComponentDispatcher.ThreadIdle))!.EventHandlerType).IsEqualTo(typeof(EventHandler));
        await Assert.That(type.GetEvent(nameof(ComponentDispatcher.EnterThreadModal))!.EventHandlerType).IsEqualTo(typeof(EventHandler));
        await Assert.That(type.GetEvent(nameof(ComponentDispatcher.LeaveThreadModal))!.EventHandlerType).IsEqualTo(typeof(EventHandler));
        await Assert.That(type.GetEvent(nameof(ComponentDispatcher.ThreadFilterMessage))!.EventHandlerType).IsEqualTo(typeof(ThreadMessageEventHandler));
        await Assert.That(type.GetEvent(nameof(ComponentDispatcher.ThreadPreprocessMessage))!.EventHandlerType).IsEqualTo(typeof(ThreadMessageEventHandler));
    }

    /// <summary>The ThreadMessageEventHandler delegate passes both the message and the handled flag by reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThreadMessageEventHandlerPassesBothArgumentsByReference()
    {
        var invoke = typeof(ThreadMessageEventHandler).GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(ThreadMessageParameterCount);
        await Assert.That(parameters[0].ParameterType.IsByRef && parameters[0].ParameterType.GetElementType() == typeof(MSG)).IsTrue();
        await Assert.That(parameters[1].ParameterType.IsByRef && parameters[1].ParameterType.GetElementType() == typeof(bool)).IsTrue();
    }
}
