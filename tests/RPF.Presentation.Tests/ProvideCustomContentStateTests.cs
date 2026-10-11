// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the custom navigation state provider contract.</summary>
public sealed class ProvideCustomContentStateTests
{
    /// <summary>The interface exposes the WPF method signature and nullable-oblivious return metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterfaceExposesGetContentState()
    {
        var type = typeof(IProvideCustomContentState);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsInterface).IsTrue();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(methods.Length).IsEqualTo(1);
        var method = methods[0];
        await Assert.That(method.Name).IsEqualTo(nameof(IProvideCustomContentState.GetContentState));
        await Assert.That(method.IsAbstract).IsTrue();
        await Assert.That(method.IsVirtual).IsTrue();
        await Assert.That(method.IsStatic).IsFalse();
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.ReturnType).IsEqualTo(typeof(CustomContentState));
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        var returnNullability = new NullabilityInfoContext().Create(method.ReturnParameter);
        await Assert.That(returnNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(returnNullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Calls through the interface and returns the state provided by the content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetContentStateDispatchesToProvider()
    {
        var state = new TestContentState();
        await Assert.That(InvokeProvider(new TestProvider(state))).IsSameReferenceAs(state);
    }

    /// <summary>A provider can return null through the nullable-oblivious interface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetContentStateCanReturnNull()
    {
        await Assert.That(InvokeProvider(new TestProvider(null))).IsNull();
    }

    /// <summary>Calls the provider through its interface contract.</summary>
    /// <param name="provider">The provider to call.</param>
    /// <returns>The state returned by the provider.</returns>
    private static CustomContentState InvokeProvider(IProvideCustomContentState provider) => provider.GetContentState();

    /// <summary>Provides a fixed state for an interface dispatch test.</summary>
    /// <param name="state">The state returned by the provider.</param>
    private sealed class TestProvider(CustomContentState? state) : IProvideCustomContentState
    {
        /// <inheritdoc />
        public CustomContentState GetContentState() => state!;
    }

    /// <summary>Represents a custom state for the provider test.</summary>
    private sealed class TestContentState : CustomContentState
    {
        /// <inheritdoc />
        public override void Replay(NavigationService navigationService, NavigationMode mode)
        {
        }
    }
}
