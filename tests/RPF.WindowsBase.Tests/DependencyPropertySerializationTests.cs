// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks actual local origins through the canonical serialization hook.</summary>
public sealed class DependencyPropertySerializationTests
{
    /// <summary>A local assignment includes null and metadata-equal values; lower layers are excluded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalOriginsIncludeNullAndDefaultsButExcludeOtherLayers()
    {
        var property = DependencyProperty.Register("Serialize", typeof(object), typeof(Owner));
        var owner = new Owner();
        var absent = owner.Query(property);
        owner.ApplyStyle(property, "style");
        owner.ApplyInherited(property, "inherited");
        var lowerLayers = owner.Query(property);
        owner.SetValue(property, null);
        var localNull = owner.Query(property);
        owner.ClearValue(property);
        var cleared = owner.Query(property);
        owner.SetValue(property, DependencyProperty.UnsetValue);
        var sentinel = owner.Query(property);
        await Assert.That(absent || lowerLayers || cleared || sentinel).IsFalse();
        await Assert.That(localNull).IsTrue();
    }

    /// <summary>Read-only local assignments require their ordinary key and still participate in serialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyLocalOriginFollowsAuthorizedAssignmentAndClearing()
    {
        var key = DependencyProperty.RegisterReadOnly("Authorized", typeof(int), typeof(Owner), new(0));
        var owner = new Owner();
        owner.SetValue(key, 0);
        var assigned = owner.Query(key.DependencyProperty);
        owner.ClearValue(key);
        await Assert.That(assigned).IsTrue();
        await Assert.That(owner.Query(key.DependencyProperty)).IsFalse();
    }

    /// <summary>Queries do not evaluate values or invoke coercion and property-change callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryDoesNotEnterTheEffectiveValuePipeline()
    {
        var coerceCalls = 0;
        var changeCalls = 0;
        var property = DependencyProperty.Register(
            "Pipeline",
            typeof(int),
            typeof(Owner),
            new(0, (_, _) => Interlocked.Increment(ref changeCalls), (sender, value) =>
            {
                _ = Interlocked.Increment(ref coerceCalls);
                return value;
            }));
        var owner = new Owner();
        owner.SetValue(property, 1);
        var previousGets = owner.GetCalls;
        var previousCoercions = Volatile.Read(ref coerceCalls);
        var previousChanges = Volatile.Read(ref changeCalls);
        var serialize = owner.Query(property);
        await Assert.That(serialize).IsTrue();
        await Assert.That(owner.GetCalls).IsEqualTo(previousGets);
        await Assert.That(Volatile.Read(ref coerceCalls)).IsEqualTo(previousCoercions);
        await Assert.That(Volatile.Read(ref changeCalls)).IsEqualTo(previousChanges);
    }

    /// <summary>Null validation uses the canonical dp parameter and mutable queries preserve owner-thread access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueriesRejectNullAndForeignMutableAccess()
    {
        const int TimeoutSeconds = 5;
        var owner = new Owner();
        var property = DependencyProperty.Register("Threaded", typeof(int), typeof(Owner));
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = owner.Query(property);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The serialization query did not finish.");
        }

        await Assert.That(() => owner.Query(null)).Throws<ArgumentNullException>();
        await Assert.That(failure is InvalidOperationException).IsTrue();
    }

    /// <summary>Exposes the canonical protected hook without substituting effective values.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Gets the number of effective-value reads.</summary>
        internal int GetCalls { get; private set; }

        /// <summary>Invokes the actual canonical base hook.</summary>
        /// <param name="property">The property identity.</param>
        /// <returns>Whether a local origin is serializable.</returns>
        internal bool Query(DependencyProperty? property) => ShouldSerializeProperty(dp: property);

        /// <summary>Supplies a style value below the local layer.</summary>
        /// <param name="property">The property identity.</param>
        /// <param name="value">The style value.</param>
        internal void ApplyStyle(DependencyProperty property, object? value) => SetStyleValue(property, value);

        /// <summary>Supplies an inherited value below the local layer.</summary>
        /// <param name="property">The property identity.</param>
        /// <param name="value">The inherited value.</param>
        internal void ApplyInherited(DependencyProperty property, object? value) => SetInheritedValue(property, value);

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            GetCalls++;
            return base.GetValueCore(dp);
        }
    }
}
