// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises user-owned serializers and descriptor selection through the canonical API.</summary>
[NotInParallel]
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>The example value used by roundtrip contracts.</summary>
    private const int SampleUnits = 37;

    /// <summary>Unsupported base behavior remains distinct from extensible virtual conversion.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task BaseContractAndErrorHelpers()
    {
        var probe = new BaseProbe();
        Require(!probe.CanConvertFromString(null, null), "The base cannot parse text.");
        Require(!probe.CanConvertToString(null, null), "The base cannot format values.");
        Require(!probe.TypeReferences(null, null).GetEnumerator().MoveNext(), "The base has no additional type references.");
        Require(Capture(() => probe.ConvertFromString("unsupported", null)) is NotSupportedException, "Base parsing is unsupported.");
        Require(Capture(() => probe.ConvertToString(new(), null)) is NotSupportedException, "Base formatting is unsupported.");
        Require(probe.FromError(null) is InvalidOperationException, "The protected from helper returns the approved error without throwing.");
        Require(probe.ToError(null, null) is InvalidOperationException, "The protected to helper handles nullable inputs without throwing.");
        return Task.CompletedTask;
    }

    /// <summary>String handling preserves identity and does not call arbitrary object formatting.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task StringIdentityAndNullableCapabilities()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(string)) ?? throw new InvalidOperationException("Missing string serializer.");
        var text = new string('x', SampleUnits);
        var wrong = new UnsupportedValue();
        Require(serializer.CanConvertFromString(null, null) && serializer.CanConvertFromString(text, null), "Every nullable string is supported.");
        Require(serializer.CanConvertToString(null, null) && serializer.CanConvertToString(text, null), "Null and strings are supported output values.");
        Require(!serializer.CanConvertToString(wrong, null), "Other objects are not strings.");
        Require(serializer.ConvertFromString(null, null) is null && serializer.ConvertToString(null, null) is null, "Null roundtrips unchanged.");
        Require(ReferenceEquals(serializer.ConvertFromString(text, null), text), "Parsing retains the same string object.");
        Require(ReferenceEquals(serializer.ConvertToString(text, null), text), "Formatting retains the same string object.");
        Require(Capture(() => serializer.ConvertToString(wrong, null)) is InvalidOperationException, "Wrong types use the unsupported helper.");
        Require(wrong.Calls == 0, "Neither serialization nor error reporting calls the value's ToString.");
        return Task.CompletedTask;
    }

    /// <summary>Actual serializer metadata selects property overrides before type serializers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task AttributesAndContextPrecedence()
    {
        var property = Property(nameof(PropertyHost.Value));
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "The type attribute is operational.");
        Require(ValueSerializer.GetSerializerFor(property) is PropertySerializer, "The property attribute wins over the type attribute.");
        var selected = new ParcelSerializer();
        var context = new CallbackContext { Selected = selected };
        Require(ReferenceEquals(ValueSerializer.GetSerializerFor(typeof(Parcel), context), selected), "A context returns its own exact instance for a type.");
        Require(ReferenceEquals(ValueSerializer.GetSerializerFor(property, context), selected), "A context returns its own exact instance for a property.");
        Require(context.TypeCalls == 1 && context.PropertyCalls == 1, "Only the requested context overload runs once.");
        return Task.CompletedTask;
    }

    /// <summary>Null contexts and null override results perform ordinary discovery.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NullContextFallsBackWithoutLosingAttributes()
    {
        var property = Property(nameof(PropertyHost.Value));
        var context = new CallbackContext();
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer, "A null context result falls back to type metadata.");
        Require(ValueSerializer.GetSerializerFor(property, context) is PropertySerializer, "A null context result falls back to property metadata.");
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel), null) is ParcelSerializer, "A null context argument is supported.");
        Require(ValueSerializer.GetSerializerFor(property, null) is PropertySerializer, "A null property context argument is supported.");
        Require(context.TypeCalls == 1 && context.PropertyCalls == 1, "Fallback does not retry context callbacks.");
        return Task.CompletedTask;
    }

    /// <summary>Invalid identity arguments are rejected before context callbacks run.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NullArgumentsDoNotInvokeContext()
    {
        var context = new CallbackContext { Selected = new ParcelSerializer() };
        Type? type = null;
        PropertyDescriptor? property = null;
        Require(Capture(() => ValueSerializer.GetSerializerFor(type)) is ArgumentNullException, "Null type is rejected.");
        Require(Capture(() => ValueSerializer.GetSerializerFor(property)) is ArgumentNullException, "Null descriptor is rejected.");
        Require(Capture(() => ValueSerializer.GetSerializerFor(type, context)) is ArgumentNullException, "Context does not authorize a null type.");
        Require(Capture(() => ValueSerializer.GetSerializerFor(property, context)) is ArgumentNullException, "Context does not authorize a null property.");
        Require(context.TypeCalls == 0 && context.PropertyCalls == 0, "Rejected identities do not execute context callbacks.");
        return Task.CompletedTask;
    }

    /// <summary>A deliberate null attribute suppresses a lower type serializer.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExplicitNullAttributeSuppressesFallback()
    {
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException("Missing BCL attribute constructor.");
        var attribute = (ValueSerializerAttribute)constructor.Invoke([null]);
        var descriptor = TypeDescriptor.CreateProperty(typeof(PropertyHost), nameof(PropertyHost.Value), typeof(Parcel), attribute);
        Require(ValueSerializer.GetSerializerFor(descriptor) is null, "Explicit null metadata must not fall through to the Parcel serializer.");
        return Task.CompletedTask;
    }

    /// <summary>User constructor errors retain their original identity, and later discovery still works.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorFailuresRemainOriginalAndDoNotPoisonDiscovery()
    {
        Require(Capture(static () => ValueSerializer.GetSerializerFor(typeof(InvalidValue))) is ArgumentException, "A serializer must derive from ValueSerializer.");
        Require(Capture(static () => ValueSerializer.GetSerializerFor(typeof(AbstractValue))) is ArgumentException, "An attributed abstract serializer cannot be activated.");
        Require(
            ReferenceEquals(Capture(static () => ValueSerializer.GetSerializerFor(typeof(ThrowingValue))), ThrowingSerializer.Failure),
            "The original constructor error must escape its reflection wrapper.");
        Require(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer, "A failed lookup must not poison subsequent discovery.");
        Require(!ReferenceEquals(ValueSerializer.GetSerializerFor(typeof(Parcel)), ValueSerializer.GetSerializerFor(typeof(Parcel))), "Attributed instances are not globally shared.");
        return Task.CompletedTask;
    }

    /// <summary>String-form attributes resolve real serializer types and retain unresolved-name failures.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task StringFormAttributesResolveAndUnresolvedNamesFail()
    {
        Require(ValueSerializer.GetSerializerFor(typeof(NamedValue)) is ParcelSerializer, "A named serializer resolves in its actual assembly.");
        Require(Capture(static () => ValueSerializer.GetSerializerFor(typeof(UnresolvedValue))) is TypeLoadException, "An unresolved nonempty name is not explicit null suppression.");
        return Task.CompletedTask;
    }
}
