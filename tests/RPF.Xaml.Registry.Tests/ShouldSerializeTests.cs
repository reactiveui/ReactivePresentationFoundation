// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using RPF;

namespace RPF.XamlShouldSerializeAot.Tests;

/// <summary>Exercises the registered serialization method lookup with reflection fallback disabled.</summary>
public sealed class ShouldSerializeTests
{
    /// <summary>The dictionary-entry serialization method name.</summary>
    private const string SerializeKey = "ShouldSerializeKey";

    /// <summary>Public and private overloads retain their original reflection behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredMethodsMatchBindingRules()
    {
        XamlShouldSerializeRegistry.Register(typeof(Owner));
        const BindingFlags instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        const BindingFlags attached = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var target = new Owner();
        var normal = XamlShouldSerializeRegistry.GetMethod(typeof(Owner), nameof(Owner.ShouldSerializeValue), instance, Type.EmptyTypes);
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
            XamlShouldSerializeRegistry.GetMethod(typeof(Unregistered), nameof(Owner.ShouldSerializeValue), BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes))
            .Throws<InvalidOperationException>();
        await Assert.That(static () => XamlShouldSerializeRegistry.GetMethod(null!, "Value", BindingFlags.Public, Type.EmptyTypes))
            .Throws<NullReferenceException>();
    }

    /// <summary>A directly constructed reader root receives generated registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectReaderRootIsRegistered()
    {
        var reader = new System.Xaml.XamlObjectReader(new GeneratedOwner());
        var method = XamlShouldSerializeRegistry.GetMethod(reader.Instance.GetType(), nameof(Owner.ShouldSerializeValue), BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
        await Assert.That((bool)method!.Invoke(reader.Instance, null)!).IsTrue();
    }

    /// <summary>A stable local alias also receives generated registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StableReaderRootIsRegistered()
    {
        var owner = new StableOwner();
        var alias = owner;
        await Assert.That(owner.Value).IsTrue();
        await Assert.That(alias.Value).IsTrue();
        var reader = new System.Xaml.XamlObjectReader(alias);
        var method = XamlShouldSerializeRegistry.GetMethod(reader.Instance.GetType(), nameof(Owner.ShouldSerializeValue), BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
        await Assert.That((bool)method!.Invoke(reader.Instance, null)!).IsTrue();
    }

    /// <summary>Nested owners and dictionary entries receive generated method metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedOwnersAndEntriesAreRegistered()
    {
        _ = new System.Xaml.XamlObjectReader(new OuterOwner
        {
            Child = new InnerOwner { Map = new Dictionary<short, string>() },
        });
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var method = XamlShouldSerializeRegistry.GetMethod(typeof(InnerOwner), nameof(InnerOwner.ShouldSerializeMap), flags, Type.EmptyTypes);
        await Assert.That((bool)method!.Invoke(new InnerOwner(), null)!).IsTrue();
        await Assert.That(XamlShouldSerializeRegistry.GetMethod(typeof(KeyValuePair<short, string>), SerializeKey, flags, Type.EmptyTypes)).IsNull();
    }

    /// <summary>Nested owners of a stable local root receive generated metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedStableOwnersAndEntriesAreRegistered()
    {
        var root = new StableOuter { Child = new StableInner { Map = new Dictionary<byte, string>() } };
        await Assert.That(root.Child).IsNotNull();
        _ = new System.Xaml.XamlObjectReader(root);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var method = XamlShouldSerializeRegistry.GetMethod(typeof(StableInner), nameof(StableInner.ShouldSerializeMap), flags, Type.EmptyTypes);
        await Assert.That((bool)method!.Invoke(new StableInner(), null)!).IsTrue();
        await Assert.That(XamlShouldSerializeRegistry.GetMethod(typeof(KeyValuePair<byte, string>), SerializeKey, flags, Type.EmptyTypes)).IsNull();
    }

    /// <summary>Collection initializer dictionaries receive generated entry metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionInitializerEntriesAreRegistered()
    {
        _ = new System.Xaml.XamlObjectReader(new List<object> { new Dictionary<long, string>() });
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        await Assert.That(XamlShouldSerializeRegistry.GetMethod(typeof(KeyValuePair<long, string>), SerializeKey, flags, Type.EmptyTypes)).IsNull();
    }

    /// <summary>Existing collection member initializers register nested entry metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExistingCollectionMemberEntriesAreRegistered()
    {
        _ = new System.Xaml.XamlObjectReader(new ExistingCollectionOwner { Items = { new() } });
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        await Assert.That(XamlShouldSerializeRegistry.GetMethod(typeof(KeyValuePair<uint, string>), SerializeKey, flags, Type.EmptyTypes)).IsNull();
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

    /// <summary>A directly constructed reader root.</summary>
    public sealed class GeneratedOwner
    {
        /// <summary>Gets the current value.</summary>
        public bool Value => true;

        /// <summary>Returns the serialization decision.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value;
    }

    /// <summary>A reader root referenced through stable locals.</summary>
    public sealed class StableOwner
    {
        /// <summary>Gets the current value.</summary>
        public bool Value => true;

        /// <summary>Returns the serialization decision.</summary>
        /// <returns>The decision.</returns>
        public bool ShouldSerializeValue() => Value;
    }

    /// <summary>A root with an initialized child.</summary>
    public sealed class OuterOwner
    {
        /// <summary>Gets or sets the child.</summary>
        public object Child { get; set; } = new();
    }

    /// <summary>A child with an initialized dictionary.</summary>
    public sealed class InnerOwner
    {
        /// <summary>Gets or sets the nested dictionary.</summary>
        public object Map { get; set; } = new();

        /// <summary>Checks whether the map is available.</summary>
        /// <returns>The serialization decision.</returns>
        public bool ShouldSerializeMap() => Map is not null;
    }

    /// <summary>A stable reader root containing a child.</summary>
    public sealed class StableOuter
    {
        /// <summary>Gets or sets the child.</summary>
        public object Child { get; set; } = new();
    }

    /// <summary>A stable reader root's child containing a dictionary.</summary>
    public sealed class StableInner
    {
        /// <summary>Gets or sets the map.</summary>
        public object Map { get; set; } = new();

        /// <summary>Checks whether the map is available.</summary>
        /// <returns>The serialization decision.</returns>
        public bool ShouldSerializeMap() => Map is not null;
    }

    /// <summary>A root with an existing collection property.</summary>
    public sealed class ExistingCollectionOwner
    {
        /// <summary>Gets the collection initialized by the caller.</summary>
        public List<Dictionary<uint, string>> Items { get; } = [];
    }
}
