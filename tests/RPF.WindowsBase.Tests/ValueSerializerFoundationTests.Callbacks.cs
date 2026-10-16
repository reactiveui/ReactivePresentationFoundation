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
    public async Task ContextReentryAndFailureDoNotPoisonDiscovery()
    {
        var context = new CallbackContext();
        var nested = new List<int>();
        var observations = new CallbackObservations();
        context.BeforeSelection = () =>
        {
            observations.Record(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Nested ordinary discovery works.");
            nested.Add(Environment.CurrentManagedThreadId);
        };
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer && nested.Count == 1).IsTrue().Because("Context reentry completes once before fallback.");
        await observations.VerifyAsync();
        var error = new InvalidOperationException("context-selection");
        context.BeforeSelection = () => throw error;
        await Assert.That(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(typeof(Parcel), context)), error)).IsTrue().Because("The original context error escapes unchanged.");
        context.BeforeSelection = null;
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer).IsTrue().Because("Later discovery recovers without clearing private state.");
    }

    /// <summary>Current provider attributes are consulted without globally caching a serializer result.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ProviderUpdateReentryAndFailureRemainObservable()
    {
        var provider = new SerializerProvider(TypeDescriptor.GetProvider(typeof(ProviderValue)));
        TypeDescriptor.AddProvider(provider, typeof(ProviderValue));
        try
        {
            var nested = new List<int>();
            var observations = new CallbackObservations();
            provider.BeforeAttributes = () =>
            {
                observations.Record(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Provider callbacks can discover a different type.");
                nested.Add(Environment.CurrentManagedThreadId);
            };
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is ParcelSerializer && nested.Count == 1).IsTrue().Because("Provider metadata drives real discovery.");
            await observations.VerifyAsync();
            provider.SerializerType = typeof(PropertySerializer);
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is PropertySerializer).IsTrue().Because("Updated metadata is observed without a discovery cache.");
            await observations.VerifyAsync();
            var error = new InvalidOperationException("provider-attributes");
            provider.BeforeAttributes = () => throw error;
            await Assert.That(ReferenceEquals(Capture(static () => ValueSerializer.GetSerializerFor(typeof(ProviderValue))), error)).IsTrue().Because("Provider failures retain their identity.");
            provider.BeforeAttributes = null;
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is PropertySerializer).IsTrue().Because("A provider failure does not poison recovery.");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ProviderValue));
            TypeDescriptor.Refresh(typeof(ProviderValue));
        }

        await Assert.That(ValueSerializer.GetSerializerFor(typeof(ProviderValue)) is null).IsTrue().Because("Removing the provider removes its serializer declaration.");
    }

    /// <summary>Two actual threads can independently discover and use caller-owned serializers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task PhysicalThreadsKeepContextAndSerializerOwnershipSeparate()
    {
        var ids = new int[2];
        var errors = new Exception?[2];
        var observations = new CallbackObservations();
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
                    observations.Record(ReferenceEquals(serializer, own), "Each thread receives its own context serializer.");
                    observations.Record(serializer.ConvertFromString("37", context) is Parcel { Units: SampleUnits }, "Each thread performs a real conversion.");
                    observations.Record(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "Ordinary discovery also works on the physical thread.");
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
            observations.Record(thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "The physical serialization worker must finish within the bounded timeout.");
        }

        await observations.VerifyAsync();
        await Assert.That(ids[0] != 0 && ids[1] != 0 && ids[0] != ids[1]).IsTrue().Because("The callbacks ran on two distinct physical threads.");
        await Assert.That(Array.TrueForAll(errors, static error => error is null)).IsTrue().Because("Neither thread failed or mixed context ownership.");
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
