// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks interned runtime type identity, metadata dispatch and collectible type lifetimes.</summary>
[NotInParallel]
public sealed class DependencyObjectTypeTests
{
    /// <summary>The original owner default.</summary>
    private const int OriginalDefault = 11;

    /// <summary>The derived owner default.</summary>
    private const int DerivedDefault = 19;

    /// <summary>The additional owner default.</summary>
    private const int AdditionalDefault = 23;

    /// <summary>The read-only property default.</summary>
    private const int ReadOnlyDefault = 29;

    /// <summary>The derived read-only default.</summary>
    private const int DerivedReadOnlyDefault = 31;

    /// <summary>Retains an ordinary property while collectible lookup types are released.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("DescriptorValue", typeof(int), typeof(DependencyObject), new(7));

    /// <summary>Parallel first requests publish one identity per CLR type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentRequestsPreserveIdentityAndHierarchy()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new($"ConcurrentDescriptor{Guid.NewGuid():N}"), AssemblyBuilderAccess.RunAndCollect);
        var freshType = assembly.DefineDynamicModule("Types").DefineType("ConcurrentOwner", TypeAttributes.Public, typeof(DependencyObject)).CreateType()!;
        var descriptors = new DependencyObjectType[256];
        _ = Parallel.For(0, descriptors.Length, index => descriptors[index] = DependencyObjectType.FromSystemType(freshType));
        var firstDescriptor = descriptors[0];
        var descriptor = DependencyObjectType.FromSystemType(typeof(DerivedOwner));
        var parent = DependencyObjectType.FromSystemType(typeof(Owner));
        var root = DependencyObjectType.FromSystemType(typeof(DependencyObject));
        var sameIdentity = true;
        foreach (var current in descriptors)
        {
            sameIdentity &= ReferenceEquals(current, firstDescriptor);
        }

        await Assert.That(sameIdentity).IsTrue();
        await Assert.That(ReferenceEquals(descriptor.BaseType, parent) && ReferenceEquals(parent.BaseType, root) && root.BaseType is null).IsTrue();
        await Assert.That(root.Id < parent.Id && parent.Id < descriptor.Id).IsTrue();
        await Assert.That(descriptor.Name == nameof(DerivedOwner) && descriptor.SystemType == typeof(DerivedOwner)).IsTrue();
    }

    /// <summary>Type comparisons include derived instances and exclude equal or null subclass operands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComparisonsUseRuntimeInheritance()
    {
        var descriptor = DependencyObjectType.FromSystemType(typeof(DerivedOwner));
        var parent = DependencyObjectType.FromSystemType(typeof(Owner));
        await Assert.That(descriptor.IsSubclassOf(parent) && !parent.IsSubclassOf(parent) && !parent.IsSubclassOf(descriptor) && !descriptor.IsSubclassOf(null)).IsTrue();
        await Assert.That(parent.IsInstanceOfType(new DerivedOwner()) && !descriptor.IsInstanceOfType(new Owner()) && !parent.IsInstanceOfType(null)).IsTrue();
    }

    /// <summary>All canonical overloads dispatch to the actual closest registered metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataOverloadsRespectOwnersOverridesAndForeignThreads()
    {
        var property = DependencyProperty.Register("DescriptorOwnerValue", typeof(int), typeof(Owner), new(OriginalDefault));
        var derived = new DerivedOwner();
        var descriptor = derived.DependencyObjectType;
        _ = property.GetMetadata(descriptor);
        var metadata = new PropertyMetadata(DerivedDefault);
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        var additionalMetadata = new PropertyMetadata(AdditionalDefault);
        _ = property.AddOwner(typeof(OtherOwner), additionalMetadata);
        var derivedValue = derived.GetValue(property);
        var foreign = await Task.Run(() => ReferenceEquals(property.GetMetadata(derived), metadata) && ReferenceEquals(derived.DependencyObjectType, descriptor));
        await Assert.That(foreign).IsTrue();
        await Assert.That(ReferenceEquals(property.GetMetadata(descriptor), metadata) && ReferenceEquals(property.GetMetadata(derived), metadata)).IsTrue();
        await Assert.That(ReferenceEquals(property.GetMetadata(new OtherOwner()), additionalMetadata)).IsTrue();
        await Assert.That(derivedValue).IsEqualTo(DerivedDefault);
        var key = DependencyProperty.RegisterReadOnly("DescriptorReadOnly", typeof(int), typeof(Owner), new(ReadOnlyDefault));
        var readOnlyMetadata = new PropertyMetadata(DerivedReadOnlyDefault);
        key.DependencyProperty.OverrideMetadata(typeof(DerivedOwner), readOnlyMetadata, key);
        await Assert.That(ReferenceEquals(key.DependencyProperty.GetMetadata(descriptor), readOnlyMetadata)).IsTrue();
    }

    /// <summary>Null descriptors select default metadata while invalid type inputs fail at the argument boundary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullDescriptorUsesDefaultAndInvalidTypesAreRejected()
    {
        var nullDescriptorMetadata = ValueProperty.GetMetadata((DependencyObjectType)null!);
        await Assert.That(static () => DependencyObjectType.FromSystemType(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => DependencyObjectType.FromSystemType(typeof(object))).Throws<ArgumentException>();
        await Assert.That(static () => ValueProperty.GetMetadata((DependencyObject)null!)).Throws<ArgumentNullException>();
        await Assert.That(nullDescriptorMetadata).IsSameReferenceAs(ValueProperty.DefaultMetadata);
    }

    /// <summary>Descriptors preserve the public nonsealed shape without introducing an accessible constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicShapeMatchesCanonicalExtensionRules()
    {
        var type = typeof(DependencyObjectType);
        var hash = type.GetMethod(nameof(GetHashCode))!;
        await Assert.That(!type.IsSealed && !type.IsAbstract && type.BaseType == typeof(object)).IsTrue();
        var inaccessibleConstructors = true;
        foreach (var constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            inaccessibleConstructors &= constructor.IsPrivate || constructor.IsAssembly;
        }

        await Assert.That(inaccessibleConstructors).IsTrue();
        await Assert.That(hash.IsVirtual && !hash.IsFinal && hash.GetBaseDefinition().DeclaringType == typeof(object)).IsTrue();
        await Assert.That(!type.GetProperty(nameof(DependencyObjectType.Id))!.GetMethod!.IsVirtual).IsTrue();
    }

    /// <summary>Weak descriptor interning and metadata lookup do not root collectible runtime types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectibleTypesAndGenericArgumentsAreReleased()
    {
        var direct = CreateCollectibleDescriptor(generic: false);
        var generic = CreateCollectibleDescriptor(generic: true);
        FreezableRetentionTests.CollectOwners();
        var released = true;
        foreach (var reference in direct)
        {
            released &= !reference.IsAlive;
        }

        foreach (var reference in generic)
        {
            released &= !reference.IsAlive;
        }

        await Assert.That(released).IsTrue();
        GC.KeepAlive(ValueProperty);
    }

    /// <summary>Creates a collectible type, performs actual descriptor and metadata requests, then releases all strong roots.</summary>
    /// <param name="generic">Whether a noncollectible generic definition receives a collectible type argument.</param>
    /// <returns>Weak references to the collectible type and its descriptor.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateCollectibleDescriptor(bool generic)
    {
        _ = new GenericOwner<object>();
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new($"DescriptorCollectible{Guid.NewGuid():N}"), AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Types");
        var type = module.DefineType("CollectibleOwner", TypeAttributes.Public, generic ? typeof(object) : typeof(DependencyObject)).CreateType()!;
        var ownerType = generic ? typeof(GenericOwner<>).MakeGenericType(type) : type;
        var descriptor = DependencyObjectType.FromSystemType(ownerType);
        _ = ValueProperty.GetMetadata(descriptor);
        return [new(type), new(ownerType), new(descriptor)];
    }

    /// <summary>Supplies an ordinary inheritance root.</summary>
    private class Owner : DependencyObject;

    /// <summary>Supplies a derived metadata owner.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Supplies an unrelated added owner.</summary>
    private sealed class OtherOwner : DependencyObject;

    /// <summary>Supplies a noncollectible generic definition with a collectible argument.</summary>
    /// <typeparam name="T">The collectible argument.</typeparam>
    private sealed class GenericOwner<T> : DependencyObject
    {
        /// <summary>Gets the represented argument type.</summary>
        public Type ArgumentType => typeof(T);
    }
}
