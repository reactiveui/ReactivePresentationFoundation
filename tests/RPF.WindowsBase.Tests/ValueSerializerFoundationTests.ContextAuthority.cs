// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises user context authority before ordinary serializer fallback validation.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The text length used by the bounded nested lookup.</summary>
    private const int NestedContextTextLength = 4;

    /// <summary>A null selection validates only after the one corresponding context callback.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullContextSelectionThenValidatesNullIdentity()
    {
        var context = new AuthorityContext();
        var typeError = Capture(() => ValueSerializer.GetSerializerFor(type: (Type?)null, context: context));
        var propertyError = Capture(() => ValueSerializer.GetSerializerFor(descriptor: (PropertyDescriptor?)null, context: context));
        await Assert.That(typeError is ArgumentNullException { ParamName: "type" }).IsTrue();
        await Assert.That(propertyError is ArgumentNullException { ParamName: "descriptor" }).IsTrue();
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 1 && context.OtherCalls == 0).IsTrue();
        await Assert.That(context.LastType is null && context.LastDescriptor is null).IsTrue();
    }

    /// <summary>Original context errors win over fallback null validation for either overload.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullIdentityContextThrowPreservesOriginalException()
    {
        var original = new InvalidOperationException("context-null-identity");
        var context = new AuthorityContext { BeforeSelection = () => throw original };
        var typeError = Capture(() => ValueSerializer.GetSerializerFor(type: (Type?)null, context: context));
        var propertyError = Capture(() => ValueSerializer.GetSerializerFor(descriptor: (PropertyDescriptor?)null, context: context));
        await Assert.That(ReferenceEquals(typeError, original) && ReferenceEquals(propertyError, original)).IsTrue();
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 1 && context.OtherCalls == 0).IsTrue();
    }

    /// <summary>A context can perform a distinct actual lookup and still return its own instance.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullableContextOverrideSurvivesBoundedOrdinaryReentry()
    {
        var selected = new ParcelSerializer();
        var nested = false;
        var context = new AuthorityContext
        {
            Selected = selected,
            BeforeSelection = () =>
            {
                var text = new string('r', NestedContextTextLength);
                var serializer = ValueSerializer.GetSerializerFor(type: typeof(string)) ?? throw new InvalidOperationException("Missing existing string serializer.");
                nested = ReferenceEquals(serializer.ConvertFromString(value: text, context: null), text);
            },
        };
        var actual = ValueSerializer.GetSerializerFor(type: (Type?)null, context: context);
        await Assert.That(ReferenceEquals(actual, selected) && nested).IsTrue();
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 0 && context.OtherCalls == 0 && context.LastType is null).IsTrue();
    }

    /// <summary>Provides an actual user selection service and records every context callback.</summary>
    private sealed class AuthorityContext : IValueSerializerContext
    {
        /// <summary>Gets or sets the context-owned serializer.</summary>
        public ValueSerializer? Selected { get; set; }

        /// <summary>Gets or sets an actual callback before selection returns.</summary>
        public Action? BeforeSelection { get; set; }

        /// <summary>Gets the number of type selections.</summary>
        public int TypeCalls { get; private set; }

        /// <summary>Gets the number of property selections.</summary>
        public int PropertyCalls { get; private set; }

        /// <summary>Gets the number of unrelated context accesses.</summary>
        public int OtherCalls { get; private set; }

        /// <summary>Gets the actual last type argument.</summary>
        public Type? LastType { get; private set; }

        /// <summary>Gets the actual last property argument.</summary>
        public PropertyDescriptor? LastDescriptor { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container
        {
            get
            {
                OtherCalls++;
                return null;
            }
        }

        /// <inheritdoc/>
        public object? Instance
        {
            get
            {
                OtherCalls++;
                return null;
            }
        }

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor
        {
            get
            {
                OtherCalls++;
                return null;
            }
        }

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            OtherCalls++;
            return null;
        }

        /// <inheritdoc/>
        public bool OnComponentChanging()
        {
            OtherCalls++;
            return true;
        }

        /// <inheritdoc/>
        public void OnComponentChanged() => OtherCalls++;

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(Type? type)
        {
            TypeCalls++;
            LastType = type;
            BeforeSelection?.Invoke();
            return Selected;
        }

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor? descriptor)
        {
            PropertyCalls++;
            LastDescriptor = descriptor;
            BeforeSelection?.Invoke();
            return Selected;
        }
    }
}
