// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the observed null markup value, public dispatch and unused provider contract.</summary>
[NotInParallel]
public sealed partial class NullExtensionTests
{
    /// <summary>The observed derived result.</summary>
    private const int DerivedValue = 31;

    /// <summary>The finite number of repeated value calls.</summary>
    private const int RepeatedCalls = 3;

    /// <summary>The finite owner/caller coordination timeout.</summary>
    private const int ThreadTimeoutSeconds = 10;

    /// <summary>The finite idle-owner hold bound.</summary>
    private const int OwnerHoldSeconds = 30;

    /// <summary>Checks null output with null and actively throwing providers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NullAndUnusedProviders()
    {
        var extension = new NullExtension();
        var services = new Services(new object());
        for (var index = 0; index < RepeatedCalls; index++)
        {
            Require(extension.ProvideValue(null!) is null, "Null provider returns null.");
            Require(extension.ProvideValue(services) is null, "Throwing provider remains unused.");
        }

        Require(services.Calls == 0, "No service request occurred.");
        return Task.CompletedTask;
    }

    /// <summary>Preserves an open class, reused virtual slot and independently observed attributes.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PublicShapeAndVirtualDispatch()
    {
        var type = typeof(NullExtension);
        var method = type.GetMethod(nameof(NullExtension.ProvideValue))!;
        Require(!type.IsSealed && type.BaseType == typeof(MarkupExtension), "Class remains open on the canonical base.");
        Require(type.GetInterfaces().Length == 0, "No extra interface is advertised.");
        Require(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Length == 0, "No owned state.");
        Require(method.IsVirtual && !method.IsFinal && method.GetBaseDefinition().DeclaringType == typeof(MarkupExtension), "Base virtual slot is reused.");
        Require(type.GetCustomAttribute<MarkupExtensionReturnTypeAttribute>()?.ReturnType == typeof(object), "Canonical result declaration.");
        Require(
            type.GetCustomAttribute<TypeForwardedFromAttribute>()?.AssemblyFullName ==
            "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35",
            "Observed runtime history.");
        MarkupExtension derived = new DerivedNull();
        Require(derived.ProvideValue(null!) is DerivedValue, "Derived override participates in base dispatch.");
        Require(new NullExtension().ProvideValue(null!) is null, "Derived behavior does not change the base result.");
        return Task.CompletedTask;
    }

    /// <summary>Public contextual discovery uses the ordinary BCL converter without an extension-specific converter.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PublicConverterDiscovery()
    {
        using var scope = System.Runtime.Loader.AssemblyLoadContext.EnterContextualReflection(typeof(NullExtension).Assembly);
        var converter = TypeDescriptor.GetConverter(typeof(NullExtension));
        Require(converter.GetType() == typeof(TypeConverter), "No local converter is invented.");
        Require(!converter.CanConvertFrom(typeof(string)), "String input follows base converter capability.");
        Require(converter.CanConvertTo(typeof(string)), "String output follows base converter capability.");
        Require(!converter.CanConvertTo(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor)), "No descriptor writer is invented.");
        return Task.CompletedTask;
    }

    /// <summary>The stateless operation runs directly on a physical foreign thread.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PhysicalThread()
    {
        var extension = new NullExtension();
        var owner = Environment.CurrentManagedThreadId;
        Exception? failure = null;
        var actual = owner;
        var thread = new Thread(() =>
        {
            try
            {
                actual = Environment.CurrentManagedThreadId;
                Require(extension.ProvideValue(new Services(new object())) is null, "Foreign caller returns null.");
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds)), "Foreign call finishes within the bound.");
        Require(failure is null && actual != owner, "Actual foreign thread succeeds without ownership state.");
        return Task.CompletedTask;
    }

    /// <summary>Throws only when a concrete behavioral predicate fails.</summary>
    /// <param name="condition">The required predicate.</param>
    /// <param name="message">The failed behavior.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>An unused provider that would throw if consulted.</summary>
    /// <param name="payload">The strongly owned lifetime control.</param>
    private sealed class Services(object payload) : IServiceProvider
    {
        /// <summary>Gets the number of actual service requests.</summary>
        public int Calls { get; private set; }

        /// <summary>Fails every actual request while keeping the provider's payload observable.</summary>
        /// <param name="serviceType">The requested service.</param>
        /// <returns>No value because requests throw.</returns>
        public object? GetService(Type serviceType)
        {
            Calls++;
            GC.KeepAlive(payload);
            throw new InvalidOperationException(serviceType.FullName);
        }
    }

    /// <summary>A derived implementation witnesses the inherited virtual slot.</summary>
    private sealed class DerivedNull : NullExtension
    {
        /// <summary>Returns a distinct derived value.</summary>
        /// <param name="serviceProvider">The unused provider.</param>
        /// <returns>The derived marker.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => DerivedValue;
    }
}
