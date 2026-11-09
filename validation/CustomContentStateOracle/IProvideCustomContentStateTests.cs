// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Navigation;

namespace CustomContentStateOracle;

/// <summary>Checks the interface contract against genuine WPF 10.0.13.</summary>
public sealed class IProvideCustomContentStateTests
{
    /// <summary>Checks the origin and runtime version of the tested type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RuntimeUsesPinnedGenuineWpf()
    {
        var assembly = typeof(IProvideCustomContentState).Assembly;
        await Assert.That(assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(assembly.Location).Contains("Microsoft.WindowsDesktop.App");
        await Assert.That(assembly.Location).Contains("10.0.13");
        await Assert.That(Environment.Version.ToString()).IsEqualTo("10.0.13");
        await Assert.That(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location))))
            .IsEqualTo("C6950A0D6ADDFB7A365C11FE0AA82A4677043A263102F1779AA9BE8FD3624019");
    }

    /// <summary>Checks visibility, inheritance and declared attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterfaceHasExpectedShape()
    {
        var type = typeof(IProvideCustomContentState);
        await Assert.That(type.FullName).IsEqualTo("System.Windows.Navigation.IProvideCustomContentState");
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsInterface).IsTrue();
        await Assert.That(type.IsGenericType).IsFalse();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetProperties().Length).IsEqualTo(0);
        await Assert.That(type.GetEvents().Length).IsEqualTo(0);
        await Assert.That(type.GetFields().Length).IsEqualTo(0);
    }

    /// <summary>Checks the exact declared method and its return nullability metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetContentStateHasExpectedSignature()
    {
        var type = typeof(IProvideCustomContentState);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        await Assert.That(methods.Length).IsEqualTo(1);
        var method = methods[0];
        await Assert.That(method.Name).IsEqualTo("GetContentState");
        await Assert.That(method.IsPublic).IsTrue();
        await Assert.That(method.IsAbstract).IsTrue();
        await Assert.That(method.IsStatic).IsFalse();
        await Assert.That(method.IsGenericMethod).IsFalse();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(CustomContentState));
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(new NullabilityInfoContext().Create(method.ReturnParameter).WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks interface dispatch preserves a supplied state and a null return.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterfaceDispatchPreservesReturnedState()
    {
        var state = new SampleState();
        IProvideCustomContentState provider = new SampleProvider(state);
        IProvideCustomContentState nullProvider = new SampleProvider(null);
        await Assert.That(ReferenceEquals(provider.GetContentState(), state)).IsTrue();
        await Assert.That(nullProvider.GetContentState()).IsNull();
    }

    private sealed class SampleProvider(CustomContentState? state) : IProvideCustomContentState
    {
        public CustomContentState GetContentState() => state!;
    }

    private sealed class SampleState : CustomContentState
    {
        public override void Replay(NavigationService navigationService, NavigationMode mode)
        {
        }
    }
}
