// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises initialization metadata through real reflection and component-model consumers.</summary>
public sealed class UsableDuringInitializationAttributeTests
{
    /// <summary>The bounded foreign-thread join deadline.</summary>
    private const int JoinSeconds = 10;

    /// <summary>The number of foreign immutable reads.</summary>
    private const int GetterReads = 1_000;

    /// <summary>The bounded collection attempts.</summary>
    private const int CollectionAttempts = 8;

    /// <summary>Both declared capability values survive direct construction and named arguments.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorRetainsBothCapabilities()
    {
        Require(new UsableDuringInitializationAttribute(usable: true).Usable, "The enabled capability is preserved.");
        Require(!new UsableDuringInitializationAttribute(usable: false).Usable, "The disabled capability is preserved.");
        return Task.CompletedTask;
    }

    /// <summary>Actual class reflection inherits base metadata and honors a local replacement.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReflectionInheritsAndReplacesMetadata()
    {
        Require(typeof(BaseHost).GetCustomAttribute<UsableDuringInitializationAttribute>(inherit: false) is { Usable: true }, "The declaring class exposes its metadata.");
        Require(typeof(InheritedHost).GetCustomAttribute<UsableDuringInitializationAttribute>(inherit: true) is { Usable: true }, "An undecorated derived class inherits initialization metadata.");
        Require(typeof(InheritedHost).GetCustomAttribute<UsableDuringInitializationAttribute>(inherit: false) is null, "Inherited metadata is not a local declaration.");
        Require(typeof(ReplacedHost).GetCustomAttribute<UsableDuringInitializationAttribute>(inherit: true) is { Usable: false }, "A local declaration replaces inherited metadata.");
        return Task.CompletedTask;
    }

    /// <summary>A component-model consumer sees the effective class capability.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task TypeDescriptorUsesEffectiveClassMetadata()
    {
        Require(new BaseHost().ReadCapability(), "The ordinary descriptor exposes the declared capability.");
        Require(new InheritedHost().ReadCapability(), "The derived descriptor inherits the base capability.");
        Require(!new ReplacedHost().ReadCapability(), "The redecorated descriptor replaces the base capability.");
        return Task.CompletedTask;
    }

    /// <summary>Reflection exposes canonical class-only, single-use, inherited attribute usage.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task UsageMatchesCanonicalClassContract()
    {
        var type = typeof(UsableDuringInitializationAttribute);
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>() ?? throw new InvalidOperationException("Missing attribute usage.");
        Require(type.IsSealed && type.BaseType == typeof(Attribute), "The canonical attribute is legitimately sealed.");
        Require(type.Assembly.GetName().Name == "System.Xaml", "The attribute belongs to System.Xaml.");
        Require(usage.ValidOn == AttributeTargets.Class && !usage.AllowMultiple && usage.Inherited, "Only one inherited class declaration is allowed.");
        return Task.CompletedTask;
    }

    /// <summary>One immutable instance can be read on a bounded physical worker thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task SharedMetadataHasNoDispatcherAffinity()
    {
        var metadata = new UsableDuringInitializationAttribute(true);
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                for (var index = 0; index < GetterReads; index++)
                {
                    Require(metadata.Usable, "The immutable capability is readable on a foreign thread.");
                }
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(TimeSpan.FromSeconds(JoinSeconds)), "The background reader must finish within its deadline.");
        Require(failure is null, "The metadata has no dispatcher ownership.");
        return Task.CompletedTask;
    }

    /// <summary>No product-global cache retains otherwise unreachable directly constructed metadata.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReleasedInstanceCanBeCollected()
    {
        var released = ReleasedInstance();
        var held = new UsableDuringInitializationAttribute(true);
        var heldReference = new WeakReference(held);
        for (var attempt = 0; attempt < CollectionAttempts && released.IsAlive; attempt++)
        {
            CollectReleasedInstance();
        }

        Require(!released.IsAlive, "Released directly constructed metadata has no product root.");
        Require(heldReference.IsAlive, "The deliberately retained positive control remains alive.");
        GC.KeepAlive(held);
        return Task.CompletedTask;
    }

    /// <summary>Creates an unreachable instance without extending its lifetime in the caller.</summary>
    /// <returns>The weak observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ReleasedInstance() => new(new UsableDuringInitializationAttribute(true));

    /// <summary>Distinguishes released metadata from the retained positive control.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "Forced collection is required to verify release of directly constructed metadata against a retained positive control.")]
    private static void CollectReleasedInstance()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Asserts a behavior required by the contract.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Declares a usable class.</summary>
    [UsableDuringInitialization(true)]
    private class BaseHost
    {
        /// <summary>Reads this instance through a real component-model consumer.</summary>
        /// <returns>The effective class capability.</returns>
        public bool ReadCapability() => TypeDescriptor.GetAttributes(this)[typeof(UsableDuringInitializationAttribute)] is UsableDuringInitializationAttribute metadata
            ? metadata.Usable
            : throw new InvalidOperationException("Missing initialization metadata.");
    }

    /// <summary>Inherits the base class capability.</summary>
    private sealed class InheritedHost : BaseHost;

    /// <summary>Supplies a local replacement capability.</summary>
    [UsableDuringInitialization(false)]
    private sealed class ReplacedHost : BaseHost;
}
