// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks property-level converter discovery in both runtime modes.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The descriptor's registered converter is selected only when reflection is disabled.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task PropertyConverterUsesRegisteredDescriptorWhenReflectionIsDisabled()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        var descriptor = new ConverterSelectionDescriptor();
        RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(int));
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            await Assert.That(ValueSerializer.GetSerializerFor(descriptor)).IsNotNull();
            await Assert.That(descriptor.RegisteredCalls).IsEqualTo(1);
            await Assert.That(descriptor.ReflectionCalls).IsEqualTo(0);

            var failure = new InvalidOperationException("registered property converter");
            descriptor.Error = failure;
            await Assert.That(ReferenceEquals(Capture(() => ValueSerializer.GetSerializerFor(descriptor)), failure)).IsTrue();
            descriptor.Error = null;
            await Assert.That(ValueSerializer.GetSerializerFor(descriptor)).IsNotNull();

            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
            await Assert.That(ValueSerializer.GetSerializerFor(descriptor)).IsNull();
            await Assert.That(descriptor.ReflectionCalls).IsEqualTo(1);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Provides distinct ordinary and registered converter implementations.</summary>
    private sealed class ConverterSelectionDescriptor : PropertyDescriptor
    {
        /// <summary>Initializes a new instance of the <see cref="ConverterSelectionDescriptor"/> class.</summary>
        public ConverterSelectionDescriptor()
            : base("Value", [new TypeConverterAttribute(typeof(BothConverter))])
        {
        }

        /// <summary>Gets the number of ordinary converter requests.</summary>
        public int ReflectionCalls { get; private set; }

        /// <summary>Gets the number of registered converter requests.</summary>
        public int RegisteredCalls { get; private set; }

        /// <summary>Gets or sets a failure raised by the registered descriptor.</summary>
        public Exception? Error { get; set; }

        /// <inheritdoc/>
        public override Type ComponentType => typeof(ConverterHost);

        /// <inheritdoc/>
        public override bool IsReadOnly => false;

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override TypeConverter Converter
        {
            [RequiresUnreferencedCode("Matches the property descriptor converter contract.")]
            get
            {
                ReflectionCalls++;
                return new FromOnlyConverter();
            }
        }

        /// <inheritdoc/>
        public override TypeConverter ConverterFromRegisteredType
        {
            get
            {
                RegisteredCalls++;
                if (Error is { } error)
                {
                    throw error;
                }

                return new BothConverter();
            }
        }

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override object? GetValue(object? component) => null;

        /// <inheritdoc/>
        public override void ResetValue(object component)
        {
        }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value)
        {
        }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }
}
