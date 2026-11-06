// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks assembly-scoped lookup of registered owner and property types.</summary>
public sealed class RegisteredTypeNameTests
{
    /// <summary>Both owner initialization and property lookup registrations make their types discoverable.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredOwnerAndPropertyTypesResolveByFullName()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(RegisteredOwner), static () => { });
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(RegisteredPropertyType));

        var ownerFound = RuntimeTypeRegistry.TryGetRegisteredType(typeof(RegisteredOwner).Assembly, typeof(RegisteredOwner).FullName!, out var owner);
        var propertyFound = RuntimeTypeRegistry.TryGetRegisteredType(typeof(RegisteredPropertyType).Assembly, typeof(RegisteredPropertyType).FullName!, out var propertyType);

        await Assert.That(ownerFound).IsTrue();
        await Assert.That(owner).IsEqualTo(typeof(RegisteredOwner));
        await Assert.That(propertyFound).IsTrue();
        await Assert.That(propertyType).IsEqualTo(typeof(RegisteredPropertyType));
    }

    /// <summary>Lookup is limited to the requested assembly and exact ordinal full name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LookupRejectsWrongAssemblyAndNonmatchingNames()
    {
        RuntimeTypeRegistry.RegisterInitializer(typeof(RegisteredOwner), static () => { });
        var ownerType = typeof(RegisteredOwner);
        var name = ownerType.FullName!;

        var wrongAssemblyFound = RuntimeTypeRegistry.TryGetRegisteredType(typeof(string).Assembly, name, out var wrongAssemblyType);
        var wrongCaseFound = RuntimeTypeRegistry.TryGetRegisteredType(ownerType.Assembly, name.ToLowerInvariant(), out var wrongCaseType);
        var shortNameFound = RuntimeTypeRegistry.TryGetRegisteredType(ownerType.Assembly, ownerType.Name, out var shortNameType);
        var missingFound = RuntimeTypeRegistry.TryGetRegisteredType(ownerType.Assembly, $"{name}Missing", out var missingType);
        var unregisteredFound = RuntimeTypeRegistry.TryGetRegisteredType(typeof(UnregisteredType).Assembly, typeof(UnregisteredType).FullName!, out var unregisteredType);

        await Assert.That(wrongAssemblyFound).IsFalse();
        await Assert.That(wrongAssemblyType).IsNull();
        await Assert.That(wrongCaseFound).IsFalse();
        await Assert.That(wrongCaseType).IsNull();
        await Assert.That(shortNameFound).IsFalse();
        await Assert.That(shortNameType).IsNull();
        await Assert.That(missingFound).IsFalse();
        await Assert.That(missingType).IsNull();
        await Assert.That(unregisteredFound).IsFalse();
        await Assert.That(unregisteredType).IsNull();
    }

    /// <summary>A later explicit registration becomes visible without caching a miss.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LateRegistrationResolvesExactConstructedTypeName()
    {
        var expected = typeof(ClosedGeneric<int>);
        var assembly = expected.Assembly;
        var name = expected.FullName!;
        var before = RuntimeTypeRegistry.TryGetRegisteredType(assembly, name, out var missing);
        RuntimeTypeRegistry.RegisterTypeName(expected);
        var after = RuntimeTypeRegistry.TryGetRegisteredType(assembly, name, out var found);

        await Assert.That(before).IsFalse();
        await Assert.That(missing).IsNull();
        await Assert.That(after).IsTrue();
        await Assert.That(found).IsEqualTo(expected);
    }

    /// <summary>Concurrent repeated registrations retain a stable type-name mapping.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConcurrentRegistrationsRemainResolvable()
    {
        const int registrationCount = 100;
        var failures = 0;
        _ = Parallel.For(0, registrationCount, index =>
        {
            _ = index;
            RuntimeTypeRegistry.RegisterInitializer(typeof(ConcurrentOwner), static () => { });
            RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ConcurrentPropertyType));

            if (RuntimeTypeRegistry.TryGetRegisteredType(typeof(ConcurrentOwner).Assembly, typeof(ConcurrentOwner).FullName!, out var owner) &&
                owner == typeof(ConcurrentOwner) &&
                RuntimeTypeRegistry.TryGetRegisteredType(typeof(ConcurrentPropertyType).Assembly, typeof(ConcurrentPropertyType).FullName!, out var propertyType) &&
                propertyType == typeof(ConcurrentPropertyType))
            {
                return;
            }

            _ = Interlocked.Increment(ref failures);
        });

        await Assert.That(failures).IsEqualTo(0);
    }

    /// <summary>Provides an owner registered for initialization.</summary>
    public sealed class RegisteredOwner
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides a type registered for CLR property lookup.</summary>
    public sealed class RegisteredPropertyType
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides an owner used for concurrent initialization registration.</summary>
    public sealed class ConcurrentOwner
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides a type used for concurrent property registration.</summary>
    public sealed class ConcurrentPropertyType
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides a type intentionally omitted from the registry.</summary>
    public sealed class UnregisteredType
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides an explicitly registered constructed type.</summary>
    /// <typeparam name="T">The property type.</typeparam>
    public sealed class ClosedGeneric<T>
    {
        /// <summary>Gets or sets a value.</summary>
        public T? Value { get; set; }
    }
}
