// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using RPF;

namespace RPF.XamlPrivateAccessManaged.Tests;

/// <summary>Checks collectible and ambiguous private-access registrations.</summary>
public sealed class CollectibleRegistrationTests
{
    /// <summary>A constructed type registration does not keep its collectible argument alive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "This lifetime regression test forces collection to verify that registration does not retain a collectible type.")]
    public async Task ConstructedTypeDoesNotRootCollectibleArgument()
    {
        const int CollectionAttempts = 10;
        var argument = RegisterCollectibleArgument();
        for (var attempt = 0; attempt < CollectionAttempts && argument.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        await Assert.That(argument.IsAlive).IsFalse();
        var replacement = typeof(List<>).MakeGenericType(CreateArgument(new("RpfPrivateAccessCollectible")));
        await Assert.That(() => XamlPrivateAccessTypeRegistry.Register(replacement)).Throws<InvalidOperationException>();
    }

    /// <summary>Conflicting live types with the same name cannot replace a prior registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConflictingConstructedTypesAreRejected()
    {
        var name = new AssemblyName("RpfPrivateAccessCollision");
        var first = typeof(List<>).MakeGenericType(CreateArgument(name));
        var second = typeof(List<>).MakeGenericType(CreateArgument(name));
        await Assert.That(first.FullName).IsEqualTo(second.FullName);
        await Assert.That(first).IsNotSameReferenceAs(second);
        XamlPrivateAccessTypeRegistry.Register(first);
        await Assert.That(() => XamlPrivateAccessTypeRegistry.Register(second)).Throws<InvalidOperationException>();
        GC.KeepAlive(first);
        GC.KeepAlive(second);
    }

    /// <summary>Registers a constructed type while leaving only a weak reference to its argument.</summary>
    /// <returns>A weak reference to the collectible type.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference RegisterCollectibleArgument()
    {
        var argument = CreateArgument(new("RpfPrivateAccessCollectible"));
        XamlPrivateAccessTypeRegistry.Register(typeof(List<>).MakeGenericType(argument));
        return new(argument);
    }

    /// <summary>Creates a collectible type with a fixed assembly-qualified name.</summary>
    /// <param name="name">The dynamic assembly name.</param>
    /// <returns>The emitted type.</returns>
    private static Type CreateArgument(AssemblyName name)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(name, AssemblyBuilderAccess.RunAndCollect);
        return assembly.DefineDynamicModule("Main").DefineType("Example.Argument", TypeAttributes.Public).CreateType()!;
    }
}
