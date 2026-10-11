// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Windows;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Exercises real Microsoft WPF compiled bytes through the production deferred-content bridge.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationTests
{
    /// <summary>The repeated lookup count for a nonshared entry.</summary>
    private const int RepeatedLookupCount = 2;

    /// <summary>The shared-set flag location in the independently SDK-compiled fixture.</summary>
    private const int SharedSetOffset = 859;

    /// <summary>The genuine SDK payload fixture constant name.</summary>
    private const string PayloadFixtureName = "Fixture";

    /// <summary>The genuine SDK markup fixture constant name.</summary>
    private const string MarkupFixtureName = "MarkupFixture";

    /// <summary>The genuine SDK context fixture constant name.</summary>
    private const string ContextFixtureName = "ContextFixture";

    /// <summary>The payload key serialized by the SDK fixture.</summary>
    private const string PayloadKey = "payload";

    /// <summary>The first value record position relative to its shared-set flag.</summary>
    private const int FirstValueRecordDelta = 5;

    /// <summary>The owner identifier position in the attribute metadata marker.</summary>
    private const int OwnerFieldOffset = 4;

    /// <summary>The converter identifier position in the property metadata marker.</summary>
    private const int ConverterFieldOffset = 10;

    /// <summary>Retains the native explicit dictionary URI context without adding a public property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionaryRetainsExplicitBaseUriAsync()
    {
        var dictionary = new ResourceDictionary();
        var context = (IUriContext)dictionary;
        var initial = context.BaseUri;
        var uri = new Uri("https://example.test/resources/");
        context.BaseUri = uri;
        var assigned = context.BaseUri;
        context.BaseUri = null!;

        await Assert.That(initial).IsNull();
        await Assert.That(ReferenceEquals(assigned, uri)).IsTrue();
        await Assert.That(context.BaseUri).IsNull();
        await Assert.That(typeof(ResourceDictionary).GetProperty("BaseUri")).IsNull();
    }

    /// <summary>Verifies the production compiler path and active deferred-section rejection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProductionLoaderUsesDeferrableContentWithoutConstructingValuesAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using (var stream = FixtureStream(PayloadFixtureName))
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }

        var afterLoad = DeferredFixture.Payload.Constructions;
        var content = dictionary.DeferrableContent;

        // The real consumer rejects a second section while the original reader is active.
        await Assert.That(() =>
        {
            using var repeated = FixtureStream(PayloadFixtureName);
            new BamlComponentLoader().Load(dictionary, repeated);
        }).Throws<InvalidOperationException>();
        var first = dictionary[PayloadKey];
        var second = dictionary[PayloadKey];

        await Assert.That(afterLoad).IsEqualTo(0);
        await Assert.That(content).IsNull();
        await Assert.That(first).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(1);
    }

    /// <summary>Ensures the exact supplied factory constructs each nonshared lookup independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedFactoryRemainsLazyAndControlsNonsharedConstructionAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = FixtureStream(PayloadFixtureName, nonshared: true))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        var afterLoad = factory.Writers;
        var constructorsAfterLoad = DeferredFixture.Payload.Constructions;

        var first = dictionary[PayloadKey];
        var second = dictionary[PayloadKey];

        await Assert.That(afterLoad).IsEqualTo(0);
        await Assert.That(constructorsAfterLoad).IsEqualTo(0);
        await Assert.That(factory.ParentSettingsRequests).IsEqualTo(1);
        await Assert.That(factory.Writers).IsEqualTo(RepeatedLookupCount);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(RepeatedLookupCount);
    }

    /// <summary>Allows a genuine supplied factory to return no parent settings, like native deferred loading.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullParentSettingsProduceNativeDeferredDefaultsAsync()
    {
        DeferredFixture.Payload.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory { NullParentSettings = true };
        await using (var stream = FixtureStream(PayloadFixtureName))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        var beforeLookup = factory.Writers;
        var value = dictionary[PayloadKey];

        await Assert.That(beforeLookup).IsEqualTo(0);
        await Assert.That(value).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(factory.ParentSettingsRequests).IsEqualTo(1);
        await Assert.That(factory.Writers).IsEqualTo(1);
        var effective = factory.EffectiveSettings!;
        await Assert.That(effective.IgnoreCanConvert).IsTrue();
        await Assert.That(effective.PreferUnconvertedDictionaryKeys).IsTrue();
        await Assert.That(DeferredFixture.Payload.Constructions).IsEqualTo(1);
    }

    /// <summary>Verifies that supplied factory settings control root extension evaluation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuppliedFactoryRootExtensionSettingIsPreservedAsync()
    {
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory { SkipRootProvideValue = true };
        await using (var stream = FixtureStream(MarkupFixtureName))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        var beforeLookup = factory.Writers;
        var value = dictionary["extension"];

        await Assert.That(beforeLookup).IsEqualTo(0);
        await Assert.That(value).IsTypeOf<DeferredFixture.ProbeExtension>();
        await Assert.That(factory.Writers).IsEqualTo(1);
    }

    /// <summary>Rejects direct content for a sourced dictionary before inspecting any value records.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceRejectionPrecedesUnsupportedValueRecordsAsync()
    {
        var source = new Uri("https://example.test/deferrable-source-precedence.xaml");
        ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
        var dictionary = new DeferredFixture.DictionaryRoot { Source = source };
        await using var original = FixtureStream(PayloadFixtureName);
        var bytes = original.ToArray();

        // Preserve the first ElementStart so the key table remains valid, but corrupt the
        // next value record. Native Source rejection never interprets that value record.
        bytes[SharedSetOffset + FirstValueRecordDelta] = byte.MaxValue;
        await using var stream = new MemoryStream(bytes, false);
        string? message = null;
        try
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }
        catch (InvalidOperationException exception)
        {
            message = exception.Message;
        }

        await Assert.That(message).IsEqualTo(
            "Cannot add content directly to this ResourceDictionary because its Source property has already been set.");
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Leaves owner mismatches and other negative converters outside the bounded RPF replay cohort.</summary>
    /// <param name="ownerMismatch">Whether to change the serialized owner instead of the converter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task UnsupportedOwnerOrConverterDoesNotSubstituteMemberMetadataAsync(bool ownerMismatch)
    {
        await using var original = FixtureStream(MarkupFixtureName);
        var bytes = original.ToArray();
        var marker = Convert.FromHexString(ownerMismatch ? "1F0B00000100000454657874" : "240B000005726561647999FD");
        var markerOffset = bytes.AsSpan().IndexOf(marker);
        if (markerOffset < 0)
        {
            throw new InvalidOperationException("The genuine fixture no longer contains its expected member metadata.");
        }

        var fieldOffset = markerOffset + (ownerMismatch ? OwnerFieldOffset : ConverterFieldOffset);
        const short integerConverterId = -315;
        const short differentOwnerId = 0;
        var replacement = ownerMismatch ? differentOwnerId : integerConverterId;
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(fieldOffset), replacement);
        await using var stream = new MemoryStream(bytes, false);
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory();

        await Assert.That(() => LoadWithFactory(dictionary, stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Applies native selective parent settings rather than reusing a caller root or callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredSettingsRetainNativeFlagsAndDiscardUnrelatedCallerStateAsync()
    {
        var callbacks = 0;
        EventHandler<XamlObjectEventArgs> callback = (_, _) => callbacks++;
        var uri = new Uri("https://example.test/compiled-resource.baml");
        XamlObjectWriterSettings parent = new()
        {
            RootObjectInstance = new(),
            ExternalNameScope = new NameScope(),
            RegisterNamesOnExternalNamescope = true,
            SkipDuplicatePropertyCheck = true,
            SkipProvideValueOnRoot = true,
            SourceBamlUri = uri,
            AfterBeginInitHandler = callback,
            AfterEndInitHandler = callback,
            AfterPropertiesHandler = callback,
            BeforePropertiesHandler = callback,
        };
        var dictionary = new DeferredFixture.DictionaryRoot();
        var factory = new RecordingFactory { ParentSettings = parent };
        await using (var stream = FixtureStream(PayloadFixtureName))
        {
            LoadWithFactory(dictionary, stream, factory);
        }

        var value = dictionary[PayloadKey];
        var effective = factory.EffectiveSettings!;

        await Assert.That(value).IsTypeOf<DeferredFixture.Payload>();
        await Assert.That(callbacks).IsEqualTo(0);
        await Assert.That(effective.IgnoreCanConvert).IsTrue();
        await Assert.That(effective.PreferUnconvertedDictionaryKeys).IsTrue();
        await Assert.That(effective.SkipDuplicatePropertyCheck).IsTrue();
        await Assert.That(effective.SkipProvideValueOnRoot).IsTrue();
        await Assert.That(ReferenceEquals(effective.SourceBamlUri, uri)).IsTrue();
        await Assert.That(effective.RootObjectInstance).IsNull();
        await Assert.That(effective.ExternalNameScope).IsNull();
        await Assert.That(effective.RegisterNamesOnExternalNamescope).IsFalse();
        await Assert.That(effective.AfterEndInitHandler).IsNull();
        await Assert.That(effective.AfterPropertiesHandler).IsNull();
        await Assert.That(effective.BeforePropertiesHandler).IsNull();
        await Assert.That(ReferenceEquals(effective.AfterBeginInitHandler, callback)).IsFalse();
        await Assert.That(ReferenceEquals(parent.RootObjectInstance, effective.RootObjectInstance)).IsFalse();
        await Assert.That(ReferenceEquals(parent.AfterBeginInitHandler, callback)).IsTrue();
    }

    /// <summary>Releases a shared reader only after inheritance-context preparation succeeds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreparationFailureRetainsReaderUntilSuccessfulRetryAsync()
    {
        DeferredFixture.ContextProbe.Attempts = 0;
        DeferredFixture.ContextProbe.Events = 0;
        DeferredFixture.ContextProbe.Reenter = false;
        DeferredFixture.ContextProbe.Throw = true;
        var dictionary = new DeferredFixture.DictionaryRoot();
        DeferredFixture.ContextProbe.SetDictionary(dictionary);
        await using (var initial = FixtureStream(ContextFixtureName))
        {
            new BamlComponentLoader().Load(dictionary, initial);
        }

        var owner = new FrameworkElement { Resources = dictionary };
        try
        {
            await Assert.That(() => dictionary[PayloadKey]).Throws<InvalidOperationException>();
            await Assert.That(() =>
            {
                using var rejected = FixtureStream(ContextFixtureName);
                new BamlComponentLoader().Load(dictionary, rejected);
            }).Throws<InvalidOperationException>();
            DeferredFixture.ContextProbe.Throw = false;
            var value = dictionary[PayloadKey];
            dictionary.Remove(PayloadKey);
            await using var next = FixtureStream(ContextFixtureName);
            new BamlComponentLoader().Load(dictionary, next);

            await Assert.That(value).IsTypeOf<DeferredFixture.ContextProbe>();
            await Assert.That(DeferredFixture.ContextProbe.Attempts).IsEqualTo(RepeatedLookupCount);
            await Assert.That(dictionary.Count).IsEqualTo(1);
        }
        finally
        {
            DeferredFixture.ContextProbe.Throw = false;
            DeferredFixture.ContextProbe.Reenter = false;
            DeferredFixture.ContextProbe.SetDictionary(null);
            DeferredFixture.ContextProbe.FirstCallback = null;
            DeferredFixture.ContextProbe.Nested = null;
            GC.KeepAlive(owner);
        }
    }

    /// <summary>Does not dispose an unfinished writer and invoke its throwing constructor again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingResourceConstructorRunsOnceOnItsFirstLookupAsync()
    {
        DeferredFixture.ThrowingPayload.Attempts = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using var stream = FixtureStream("FailureFixture");
        new BamlComponentLoader().Load(dictionary, stream);
        var beforeLookup = DeferredFixture.ThrowingPayload.Attempts;

        await Assert.That(() => dictionary[PayloadKey]).Throws<Exception>();
        var afterFirst = DeferredFixture.ThrowingPayload.Attempts;
        var repeated = dictionary[PayloadKey];

        await Assert.That(beforeLookup).IsEqualTo(0);
        await Assert.That(afterFirst).IsEqualTo(1);
        await Assert.That(repeated).IsNull();
        await Assert.That(DeferredFixture.ThrowingPayload.Attempts).IsEqualTo(1);
    }

    /// <summary>Keeps unused missing external types lazy instead of resolving them during preflight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnusedMissingResourceTypeDoesNotFailDictionaryLoadingAsync()
    {
        DeferredFixture.RecursivePayload.Attempts = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using var stream = FixtureStream("RecursionFixture");
        new BamlComponentLoader().Load(dictionary, stream);

        await Assert.That(DeferredFixture.RecursivePayload.Attempts).IsEqualTo(0);
        await Assert.That(dictionary.Contains("other")).IsTrue();
    }

    /// <summary>Loads the genuine fixture constants already verified by the native parity suite.</summary>
    /// <param name="name">The fixture constant name.</param>
    /// <param name="nonshared">Whether to select the native nonshared flag.</param>
    /// <returns>The compiled Microsoft WPF fixture stream.</returns>
    private static MemoryStream FixtureStream(string name, bool nonshared = false)
    {
        var field = typeof(DeferredResourceParityTests).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (nonshared)
        {
            bytes[SharedSetOffset] = 1;
        }

        return new(bytes, false);
    }

    /// <summary>Supplies an enclosing writer factory at the internal compiled document boundary.</summary>
    /// <param name="dictionary">The actual component root.</param>
    /// <param name="stream">The full compiled document.</param>
    /// <param name="factory">The externally supplied writer factory.</param>
    private static void LoadWithFactory(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", throwOnError: true)!;
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true);
        var document = Activator.CreateInstance(
            type,
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [dictionary, reader],
            null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Records genuine writer construction and exposes independently chosen parent settings.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of requested parent snapshots.</summary>
        internal int ParentSettingsRequests { get; private set; }

        /// <summary>Gets the number of resource writers actually requested.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets or sets the supplied writer's root extension behavior.</summary>
        internal bool SkipRootProvideValue { get; init; }

        /// <summary>Gets or sets whether the factory supplies no parent settings.</summary>
        internal bool NullParentSettings { get; init; }

        /// <summary>Gets or sets an independently configured parent settings object.</summary>
        internal XamlObjectWriterSettings? ParentSettings { get; init; }

        /// <summary>Gets the effective settings supplied to resource construction.</summary>
        internal XamlObjectWriterSettings? EffectiveSettings { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings()
        {
            ParentSettingsRequests++;
            return NullParentSettings
                ? null!
                : ParentSettings ?? new()
                {
                    SkipProvideValueOnRoot = SkipRootProvideValue,
                };
        }

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            EffectiveSettings = settings;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
