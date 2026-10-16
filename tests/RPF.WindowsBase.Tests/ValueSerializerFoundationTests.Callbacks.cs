// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests provider updates, callback reentry, error propagation, and physical thread use.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>Bounds a worker failure without keeping the test process alive.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>Context callbacks can reenter discovery and preserve their original failure.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ContextReentryAndFailureDoNotPoisonDiscovery()
    {
        var context = new CallbackContext();
        var nested = new List<int>();
        context.BeforeSelection = () =>
        {
            Require(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Nested ordinary discovery works.");
            nested.Add(Environment.CurrentManagedThreadId);
        };
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer && nested.Count == 1, "Context reentry completes once before fallback.");
        var error = new InvalidOperationException("context-selection");
        context.BeforeSelection = () => throw error;
        Require(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(typeof(Parcel), context)), error), "The original context error escapes unchanged.");
        context.BeforeSelection = null;
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer, "Later discovery recovers without clearing private state.");
        return Task.CompletedTask;
    }

    /// <summary>Current provider attributes are consulted without globally caching a serializer result.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ProviderUpdateReentryAndFailureRemainObservable()
    {
        var provider = new SerializerProvider(TypeDescriptor.GetProvider(typeof(ProviderValue)));
        TypeDescriptor.AddProvider(provider, typeof(ProviderValue));
        try
        {
            var nested = new List<int>();
            provider.BeforeAttributes = () =>
            {
                Require(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Provider callbacks can discover a different type.");
                nested.Add(Environment.CurrentManagedThreadId);
            };
            Require(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is ParcelSerializer && nested.Count == 1, "Provider metadata drives real discovery.");
            provider.SerializerType = typeof(PropertySerializer);
            Require(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is PropertySerializer, "Updated metadata is observed without a discovery cache.");
            var error = new InvalidOperationException("provider-attributes");
            provider.BeforeAttributes = () => throw error;
            Require(ReferenceEquals(Capture(static () => ValueSerializer.GetSerializerFor(typeof(ProviderValue))), error), "Provider failures retain their identity.");
            provider.BeforeAttributes = null;
            Require(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is PropertySerializer, "A provider failure does not poison recovery.");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProviderValue));
            TypeDescriptor.Refresh(typeof(ProviderValue));
        }

        Require(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is null, "Removing the provider removes its serializer declaration.");
        return Task.CompletedTask;
    }

    /// <summary>Two actual threads can independently discover and use caller-owned serializers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task PhysicalThreadsKeepContextAndSerializerOwnershipSeparate()
    {
        var ids = new int[2];
        var errors = new Exception?[2];
        using var start = new ManualResetEventSlim();
        var threads = new Thread[2];
        for (var index = 0; index < threads.Length; index++)
        {
            var slot = index;
            threads[index] = new(() =>
            {
                try
                {
                    start.Wait();
                    ids[slot] = Environment.CurrentManagedThreadId;
                    var own = new ParcelSerializer();
                    var context = new CallbackContext { Selected = own };
                    var serializer = ValueSerializer.GetSerializerFor(typeof(Parcel), context);
                    Require(ReferenceEquals(serializer, own), "Each thread receives its own context serializer.");
                    Require(serializer.ConvertFromString("37", context) is Parcel { Units: SampleUnits }, "Each thread performs a real conversion.");
                    Require(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Ordinary discovery also works on the physical thread.");
                }
                catch (Exception exception)
                {
                    errors[slot] = exception;
                }
            }) { IsBackground = true };
            threads[index].Start();
        }

        start.Set();
        foreach (var thread in threads)
        {
            Require(thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "The physical serialization worker must finish within the bounded timeout.");
        }

        Require(ids[0] != 0 && ids[1] != 0 && ids[0] != ids[1], "The callbacks ran on two distinct physical threads.");
        Require(Array.TrueForAll(errors, static error => error is null), "Neither thread failed or mixed context ownership.");
        return Task.CompletedTask;
    }

    /// <summary>Supplies mutable current attributes through the public descriptor protocol.</summary>
    /// <param name="parent">The original descriptor provider.</param>
    private sealed class SerializerProvider(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets or sets the actual serializer declaration.</summary>
        public Type SerializerType { get; set; } = typeof(ParcelSerializer);

        /// <summary>Gets or sets the user callback invoked during metadata discovery.</summary>
        public Action? BeforeAttributes { get; set; }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object? instance) => new SerializerDescriptor(this);
    }

    /// <summary>Returns the provider's current metadata without hidden target roots.</summary>
    /// <param name="owner">The provider owning this descriptor request.</param>
    private sealed class SerializerDescriptor(SerializerProvider owner) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        public override AttributeCollection GetAttributes()
        {
            owner.BeforeAttributes?.Invoke();
            return new(new ValueSerializerAttribute(owner.SerializerType));
        }
    }

    /// <summary>Has no serializer until a real descriptor provider supplies metadata.</summary>
    /// <param name="Units">The real value.</param>
    public sealed record ProviderValue(int Units);
}
