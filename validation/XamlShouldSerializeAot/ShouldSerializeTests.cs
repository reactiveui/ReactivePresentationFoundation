// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using RPF;

namespace RPF.XamlShouldSerializeAot.Tests;

/// <summary>Exercises the registered serialization method lookup in a native executable.</summary>
public sealed class ShouldSerializeTests
{
    /// <summary>Public and private overloads retain their original reflection behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredMethodsMatchBindingRules()
    {
        XamlShouldSerializeRegistry.Register(typeof(Owner));
        const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        const BindingFlags attached = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var target = new Owner();
        var normal = XamlShouldSerializeRegistry.GetMethod(typeof(Owner), "ShouldSerializeValue", instance, Type.EmptyTypes);
        var staticMethod = XamlShouldSerializeRegistry.GetMethod(typeof(Owner), "ShouldSerializeAttached", attached, [typeof(Owner)]);
        await Assert.That((bool)normal!.Invoke(target, null)!).IsTrue();
        await Assert.That((bool)staticMethod!.Invoke(null, [target])!).IsFalse();
        await Assert.That(XamlShouldSerializeRegistry.GetMethod(typeof(Owner), "ShouldSerializeMissing", instance, Type.EmptyTypes)).IsNull();
    }

    /// <summary>Registered-only discovery reports an absent exact type instead of silently omitting its method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationFailsClearly()
    {
        await Assert.That(static () =>
            XamlShouldSerializeRegistry.GetMethod(typeof(Unregistered), "ShouldSerializeValue", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes))
            .Throws<InvalidOperationException>();
        await Assert.That(static () => XamlShouldSerializeRegistry.GetMethod(null!, "Value", BindingFlags.Public, Type.EmptyTypes))
            .Throws<NullReferenceException>();
    }

    /// <summary>Provides both instance and attached serialization methods.</summary>
    public sealed class Owner
    {
        /// <summary>Gets the instance serialization decision.</summary>
        public bool Value => true;

        /// <summary>Returns the instance serialization decision.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value;

        /// <summary>Returns the attached serialization decision.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The decision.</returns>
        internal static bool ShouldSerializeAttached(Owner target) => target is null;
    }

    /// <summary>A type deliberately omitted from registration.</summary>
    public sealed class Unregistered
    {
        /// <summary>Gets a value on the unregistered type.</summary>
        public bool Value => true;
    }
}
