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
    public async Task BaseContractAndErrorHelpers()
    {
        var probe = new BaseProbe();
        await Assert.That(!probe.CanConvertFromString(null, null)).IsTrue().Because("The base cannot parse text.");
        await Assert.That(!probe.CanConvertToString(null, null)).IsTrue().Because("The base cannot format values.");
        await Assert.That(!probe.TypeReferences(null, null).GetEnumerator().MoveNext()).IsTrue().Because("The base has no additional type references.");
        await Assert.That(Capture(() => probe.ConvertFromString("unsupported", null)) is NotSupportedException).IsTrue().Because("Base parsing is unsupported.");
        await Assert.That(Capture(() => probe.ConvertToString(new(), null)) is NotSupportedException).IsTrue().Because("Base formatting is unsupported.");
        await Assert.That(probe.FromError(null) is NotSupportedException).IsTrue().Because("The protected from helper returns the canonical unsupported error.");
        await Assert.That(probe.ToError(null, typeof(string)) is NotSupportedException).IsTrue().Because("The protected to helper accepts a nullable value with a valid destination.");
    }

    /// <summary>String handling preserves identity and does not call arbitrary object formatting.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task StringIdentityAndNullableCapabilities()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(string)) ?? throw new InvalidOperationException("Missing string serializer.");
        var text = new string('x', SampleUnits);
        var wrong = new UnsupportedValue();
        await Assert.That(serializer.CanConvertFromString(null, null) && serializer.CanConvertFromString(text, null)).IsTrue().Because("Every nullable string is supported.");
        await Assert.That(serializer.CanConvertToString(null, null) && serializer.CanConvertToString(text, null)).IsTrue().Because("Null and strings are supported output values.");
        await Assert.That(!serializer.CanConvertToString(wrong, null)).IsTrue().Because("Other objects are not strings.");
        await Assert.That(serializer.ConvertFromString(null, null) is null && serializer.ConvertToString(null, null) is null).IsTrue().Because("Null roundtrips unchanged.");
        await Assert.That(ReferenceEquals(serializer.ConvertFromString(text, null), text)).IsTrue().Because("Parsing retains the same string object.");
        await Assert.That(ReferenceEquals(serializer.ConvertToString(text, null), text)).IsTrue().Because("Formatting retains the same string object.");
        await Assert.That(Capture(() => serializer.ConvertToString(wrong, null)) is NotSupportedException).IsTrue().Because("Wrong types use the canonical unsupported helper.");
        await Assert.That(wrong.Calls == 0).IsTrue().Because("Neither serialization nor error reporting calls the value's ToString.");
    }

    /// <summary>Actual serializer metadata selects property overrides before type serializers.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task AttributesAndContextPrecedence()
    {
        var property = Property(nameof(PropertyHost.Value));
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer).IsTrue().Because("The type attribute is operational.");
        await Assert.That(ValueSerializer.GetSerializerFor(property) is PropertySerializer).IsTrue().Because("The property attribute wins over the type attribute.");
        var selected = new ParcelSerializer();
        var context = new CallbackContext { Selected = selected };
        await Assert.That(ReferenceEquals(ValueSerializer.GetSerializerFor(typeof(Parcel), context), selected)).IsTrue().Because("A context returns its own exact instance for a type.");
        await Assert.That(ReferenceEquals(ValueSerializer.GetSerializerFor(property, context), selected)).IsTrue().Because("A context returns its own exact instance for a property.");
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 1).IsTrue().Because("Only the requested context overload runs once.");
    }

    /// <summary>Null contexts and null override results perform ordinary discovery.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullContextFallsBackWithoutLosingAttributes()
    {
        var property = Property(nameof(PropertyHost.Value));
        var context = new CallbackContext();
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel), context) is ParcelSerializer).IsTrue().Because("A null context result falls back to type metadata.");
        await Assert.That(ValueSerializer.GetSerializerFor(property, context) is PropertySerializer).IsTrue().Because("A null context result falls back to property metadata.");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel), null) is ParcelSerializer).IsTrue().Because("A null context argument is supported.");
        await Assert.That(ValueSerializer.GetSerializerFor(property, null) is PropertySerializer).IsTrue().Because("A null property context argument is supported.");
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 1).IsTrue().Because("Fallback does not retry context callbacks.");
    }

    /// <summary>Context overrides precede ordinary fallback validation of nullable identities.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ContextOverridesPrecedeFallbackNullValidation()
    {
        var context = new CallbackContext { Selected = new ParcelSerializer() };
        Type? type = null;
        PropertyDescriptor? property = null;
        await Assert.That(Capture(() => ValueSerializer.GetSerializerFor(type)) is ArgumentNullException).IsTrue().Because("Null type is rejected.");
        await Assert.That(Capture(() => ValueSerializer.GetSerializerFor(property)) is ArgumentNullException).IsTrue().Because("Null descriptor is rejected.");
        await Assert.That(ReferenceEquals(ValueSerializer.GetSerializerFor(type, context), context.Selected)).IsTrue().Because("A context may authorize a nullable type with its exact instance.");
        await Assert.That(ReferenceEquals(ValueSerializer.GetSerializerFor(property, context), context.Selected)).IsTrue()
            .Because("A context may authorize a nullable property with its exact instance.");
        await Assert.That(context.TypeCalls == 1 && context.PropertyCalls == 1).IsTrue().Because("Each context override runs exactly once before fallback validation.");
    }

    /// <summary>A deliberate null attribute suppresses a lower type serializer.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ExplicitNullAttributeSuppressesFallback()
    {
        var constructor = typeof(ValueSerializerAttribute).GetConstructor([typeof(Type)]) ?? throw new InvalidOperationException("Missing BCL attribute constructor.");
        var attribute = (ValueSerializerAttribute)constructor.Invoke([null]);
        var descriptor = TypeDescriptor.CreateProperty(typeof(PropertyHost), nameof(PropertyHost.Value), typeof(Parcel), attribute);
        await Assert.That(ValueSerializer.GetSerializerFor(descriptor) is null).IsTrue().Because("Explicit null metadata must not fall through to the Parcel serializer.");
    }

    /// <summary>User constructor errors retain their original identity, and later discovery still works.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ConstructorFailuresRemainOriginalAndDoNotPoisonDiscovery()
    {
        await Assert.That(Capture(static () => ValueSerializer.GetSerializerFor(typeof(InvalidValue))) is ArgumentException).IsTrue().Because("A serializer must derive from ValueSerializer.");
        await Assert.That(Capture(static () => ValueSerializer.GetSerializerFor(typeof(AbstractValue))) is ArgumentException).IsTrue()
            .Because("An attributed abstract serializer cannot be activated.");
        await Assert.That(ReferenceEquals(Capture(static () => ValueSerializer.GetSerializerFor(typeof(ThrowingValue))), ThrowingSerializer.Failure)).IsTrue()
            .Because("The original constructor error must escape its reflection wrapper.");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(Parcel)) is ParcelSerializer).IsTrue().Because("A failed lookup must not poison subsequent discovery.");
        await Assert.That(!ReferenceEquals(ValueSerializer.GetSerializerFor(typeof(Parcel)), ValueSerializer.GetSerializerFor(typeof(Parcel)))).IsTrue()
            .Because("Attributed instances are not globally shared.");
    }

    /// <summary>String-form attributes resolve real serializer types and retain unresolved-name failures.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task StringFormAttributesResolveAndUnresolvedNamesFail()
    {
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(NamedValue)) is ParcelSerializer).IsTrue().Because("A named serializer resolves in its actual assembly.");
        await Assert.That(Capture(static () => ValueSerializer.GetSerializerFor(typeof(UnresolvedValue))) is TypeLoadException).IsTrue()
            .Because("An unresolved nonempty name is not explicit null suppression.");
    }
}
