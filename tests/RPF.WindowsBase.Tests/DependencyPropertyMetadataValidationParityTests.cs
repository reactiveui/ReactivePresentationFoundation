// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF metadata lookup and override validation boundaries.</summary>
public sealed class DependencyPropertyMetadataValidationParityTests
{
    /// <summary>The initial registered default.</summary>
    private const int InitialDefault = 11;

    /// <summary>The later explicitly initialized owner default.</summary>
    private const int OwnerDefault = 17;

    /// <summary>All lookup overloads preserve their distinct argument rules.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataLookupValidatesTypesAndAcceptsNullDescriptor()
    {
        var property = DependencyProperty.RegisterAttached(nameof(MetadataLookupValidatesTypesAndAcceptsNullDescriptor), typeof(int), typeof(Owner), new(InitialDefault));
        var owner = new Owner();
        var byType = property.GetMetadata(typeof(Owner));
        var byObject = property.GetMetadata(owner);
        var byDescriptor = property.GetMetadata(DependencyObjectType.FromSystemType(typeof(Owner)));
        var nullDescriptor = property.GetMetadata((DependencyObjectType)null!);
        var nullType = Capture(() => property.GetMetadata((Type)null!));
        var nullObject = Capture(() => property.GetMetadata((DependencyObject)null!));
        var unrelated = Capture(() => property.GetMetadata(typeof(object)));
        var unrelatedInterface = Capture(() => property.GetMetadata(typeof(IDisposable)));

        await Assert.That(ReferenceEquals(byType, byObject) && ReferenceEquals(byObject, byDescriptor)).IsTrue();
        await Assert.That(nullDescriptor).IsSameReferenceAs(property.DefaultMetadata);
        await Assert.That(nullType).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullType!).ParamName).IsEqualTo("forType");
        await Assert.That(nullObject).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullObject!).ParamName).IsEqualTo("dependencyObject");
        await Assert.That(unrelated).IsTypeOf<ArgumentException>();
        await Assert.That(unrelated!.Message).IsEqualTo("'Object' type does not have a matching DependencyObjectType.");
        await Assert.That(unrelatedInterface).IsTypeOf<ArgumentException>();
        await Assert.That(unrelatedInterface!.Message).IsEqualTo("'IDisposable' type does not have a matching DependencyObjectType.");
    }

    /// <summary>A dependency-object root override merges with global metadata, not a CLR object override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootOverrideUsesDefaultMetadataAndRejectsClrObject()
    {
        var property = DependencyProperty.RegisterAttached(nameof(RootOverrideUsesDefaultMetadataAndRejectsClrObject), typeof(int), typeof(Owner), new(InitialDefault));
        var invalid = Capture(() => property.OverrideMetadata(typeof(object), new(OwnerDefault)));
        var root = new PropertyMetadata(OwnerDefault);
        property.OverrideMetadata(typeof(DependencyObject), root);
        var rootMetadata = property.GetMetadata(typeof(DependencyObject));
        var unrelatedMetadata = property.GetMetadata(typeof(UnrelatedOwner));
        _ = new UnrelatedOwner();

        await Assert.That(invalid).IsTypeOf<ArgumentException>();
        await Assert.That(rootMetadata).IsSameReferenceAs(root);
        await Assert.That(unrelatedMetadata).IsSameReferenceAs(root);
        await Assert.That((int)rootMetadata.DefaultValue!).IsEqualTo(OwnerDefault);
    }

    /// <summary>Lookup does not run an owner's static constructor merely to obtain metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeMetadataLookupDoesNotInitializeOwner()
    {
        var property = DependencyProperty.RegisterAttached(nameof(TypeMetadataLookupDoesNotInitializeOwner), typeof(int), typeof(Owner), new(InitialDefault));
        InitializationState.Property = property;
        var before = InitializationState.Initialized;
        var initialMetadata = property.GetMetadata(typeof(DeferredOwner));
        var afterLookup = InitializationState.Initialized;
        RuntimeHelpers.RunClassConstructor(typeof(DeferredOwner).TypeHandle);
        _ = new DeferredOwner();
        var afterInitialization = InitializationState.Initialized;
        var initializedMetadata = property.GetMetadata(typeof(DeferredOwner));

        await Assert.That(before || afterLookup).IsFalse();
        await Assert.That(initialMetadata).IsSameReferenceAs(property.DefaultMetadata);
        await Assert.That(afterInitialization).IsTrue();
        await Assert.That((int)initializedMetadata.DefaultValue!).IsEqualTo(OwnerDefault);
    }

    /// <summary>Null arguments and invalid owners are rejected before read-only authorization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverrideValidatesArgumentsBeforeReadOnlyAuthority()
    {
        var key = DependencyProperty.RegisterReadOnly(nameof(OverrideValidatesArgumentsBeforeReadOnlyAuthority), typeof(int), typeof(Owner), new(InitialDefault));
        var property = key.DependencyProperty;
        _ = new Child();
        var nullType = Capture(() => property.OverrideMetadata(null!, null!));
        var nullMetadata = Capture(() => property.OverrideMetadata(typeof(Child), null!));
        var validMetadata = Capture(() => property.OverrideMetadata(typeof(Child), new(OwnerDefault)));
        var invalidType = Capture(() => property.OverrideMetadata(typeof(object), new(OwnerDefault)));

        await Assert.That(nullType).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullType!).ParamName).IsEqualTo("forType");
        await Assert.That(nullMetadata).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullMetadata!).ParamName).IsEqualTo("typeMetadata");
        await Assert.That(invalidType).IsTypeOf<ArgumentException>();
        await Assert.That(invalidType!.Message).IsEqualTo("'Object' type must derive from DependencyObject.");
        await Assert.That(validMetadata).IsTypeOf<InvalidOperationException>();
        const string propertyName = nameof(OverrideValidatesArgumentsBeforeReadOnlyAuthority);
        await Assert.That(validMetadata!.Message).IsEqualTo($"'{propertyName}' property was registered as read-only and its metadata cannot be overridden without an authorization key.");
    }

    /// <summary>Invalid default types precede key checks; key authority retains WPF failures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyedOverrideValidatesAuthorization()
    {
        var readOnly = DependencyProperty.RegisterReadOnly(nameof(KeyedOverrideValidatesAuthorization), typeof(int), typeof(Owner), new(InitialDefault));
        var other = DependencyProperty.RegisterReadOnly("OtherMetadataKey", typeof(int), typeof(Owner), new(InitialDefault));
        var writable = DependencyProperty.RegisterAttached("WritableMetadataKey", typeof(int), typeof(Owner), new(InitialDefault));
        var badDefault = Capture(() => readOnly.DependencyProperty.OverrideMetadata(typeof(Child), new("wrong"), null!));
        var nullKey = Capture(() => readOnly.DependencyProperty.OverrideMetadata(typeof(Child), new(OwnerDefault), null!));
        var wrongKey = Capture(() => readOnly.DependencyProperty.OverrideMetadata(typeof(Child), new(OwnerDefault), other));
        var writableKey = Capture(() => writable.OverrideMetadata(typeof(Child), new(OwnerDefault), readOnly));

        await Assert.That(badDefault).IsTypeOf<ArgumentException>();
        await Assert.That(badDefault!.Message).IsEqualTo($"Default value type does not match type of property '{nameof(KeyedOverrideValidatesAuthorization)}'.");
        await Assert.That(nullKey).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)nullKey!).ParamName).IsEqualTo("key");
        await Assert.That(wrongKey).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)wrongKey!).ParamName).IsNull();
        await Assert.That(wrongKey!.Message).IsEqualTo($"Property key is not authorized to override metadata of property '{nameof(KeyedOverrideValidatesAuthorization)}'.");
        await Assert.That(writableKey).IsTypeOf<InvalidOperationException>();
        await Assert.That(writableKey!.Message).IsEqualTo("This method overrides metadata only on read-only properties. This property is not read-only.");
    }

    /// <summary>Captures a synchronous metadata operation failure.</summary>
    /// <param name="action">The operation to attempt.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Stores observations outside the target's type initializer.</summary>
    private static class InitializationState
    {
        /// <summary>Gets or sets the property to override when the target initializes.</summary>
        internal static DependencyProperty? Property { get; set; }

        /// <summary>Gets or sets whether the target initializer ran.</summary>
        internal static bool Initialized { get; set; }
    }

    /// <summary>Serves as the original property owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Serves as a valid metadata override target.</summary>
    private sealed class Child : Owner;

    /// <summary>Serves as a dependency-object type unrelated to the registration owner.</summary>
    private sealed class UnrelatedOwner : DependencyObject;

    /// <summary>Registers metadata only when explicitly initialized.</summary>
    private sealed class DeferredOwner : DependencyObject
    {
        /// <summary>Publishes the override and records initialization.</summary>
        static DeferredOwner()
        {
            InitializationState.Initialized = true;
            InitializationState.Property!.OverrideMetadata(typeof(DeferredOwner), new(OwnerDefault));
        }
    }
}
