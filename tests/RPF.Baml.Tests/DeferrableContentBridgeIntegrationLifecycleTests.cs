// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks retained-reader lifetime with real metadata-free BAML known-type fragments.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationLifecycleTests
{
    /// <summary>The resource value tree size: ElementStart, Int16 type, byte flags and ElementEnd.</summary>
    private const int ValueTreeSize = 5;

    /// <summary>The expected count for a pair of inflations or resources.</summary>
    private const int PairCount = 2;

    /// <summary>The canonical fixed type-key record identifier.</summary>
    private const byte TypeKeyRecord = 39;

    /// <summary>The canonical element-start record identifier.</summary>
    private const byte StartRecord = 3;

    /// <summary>The canonical element-end record identifier.</summary>
    private const byte EndRecord = 4;

    /// <summary>The canonical scalar property record identifier.</summary>
    private const byte PropertyRecord = 5;

    /// <summary>The canonical deferred-section record identifier.</summary>
    private const byte DeferredSectionRecord = 37;

    /// <summary>The byte length of the Unicode Microsoft BAML signature.</summary>
    private const int SignatureLength = 12;

    /// <summary>The supported Microsoft BAML minor version.</summary>
    private const ushort MinorVersion = 96;

    /// <summary>The number of version pairs in a Microsoft BAML header.</summary>
    private const int VersionPairCount = 3;

    /// <summary>Closes the original reader only after the final successful shared resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FinalSharedInflationClosesReaderAndAllowsAnotherSectionAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true, multiple: true);
        _ = Assign(dictionary, stream);
        var afterAssignment = stream.Disposals;
        var first = dictionary[typeof(Border)];
        var afterFirst = stream.Disposals;
        var second = dictionary[typeof(ContentControl)];
        var afterLast = stream.Disposals;
        var repeated = dictionary[typeof(ContentControl)];
        dictionary.Clear();
        await using var next = Fragment(shared: true);
        _ = Assign(dictionary, next);
        var nextValue = dictionary[typeof(Border)];

        await Assert.That(afterAssignment).IsEqualTo(0);
        await Assert.That(first).IsTypeOf<Border>();
        await Assert.That(afterFirst).IsEqualTo(0);
        await Assert.That(second).IsTypeOf<ContentControl>();
        await Assert.That(afterLast).IsEqualTo(1);
        await Assert.That(ReferenceEquals(second, repeated)).IsTrue();
        await Assert.That(stream.Disposals).IsEqualTo(1);
        await Assert.That(nextValue).IsTypeOf<Border>();
        await Assert.That(next.Disposals).IsEqualTo(1);
    }

    /// <summary>Leaves nonshared keys counted even after repeated successful construction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonsharedInflationRetainsTheActiveReaderAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: false);
        _ = Assign(dictionary, stream);
        var first = dictionary[typeof(Border)];
        var second = dictionary[typeof(Border)];
        await using var rejected = Fragment(shared: true);

        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(stream.Disposals).IsEqualTo(0);
        await Assert.That(() => Assign(dictionary, rejected)).Throws<InvalidOperationException>();
        await Assert.That(stream.Disposals).IsEqualTo(0);
    }

    /// <summary>Does not treat removal or clear as successful resource inflation.</summary>
    /// <param name="clear">Whether to clear all local entries instead of removing one key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task UninflatedRemovalRetainsTheActiveReaderAsync(bool clear)
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true);
        _ = Assign(dictionary, stream);
        if (clear)
        {
            dictionary.Clear();
        }
        else
        {
            dictionary.Remove(typeof(Border));
        }

        await using var rejected = Fragment(shared: true);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(stream.Disposals).IsEqualTo(0);
        await Assert.That(() => Assign(dictionary, rejected)).Throws<InvalidOperationException>();
    }

    /// <summary>Retains the reader after construction fails and the resource becomes unavailable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedConstructionDoesNotReleaseTheActiveReaderAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true);
        var factory = Assign(dictionary, stream);
        factory.FailConstruction = true;

        await Assert.That(() => dictionary[typeof(Border)]).Throws<InvalidOperationException>();
        var second = dictionary[typeof(Border)];
        await using var rejected = Fragment(shared: true);
        await Assert.That(second).IsNull();
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(stream.Disposals).IsEqualTo(0);
        await Assert.That(() => Assign(dictionary, rejected)).Throws<InvalidOperationException>();
    }

    /// <summary>Keeps the reader active when its own closure fails before ready-value publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamClosureFailureRetainsTheActiveReaderAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true);
        _ = Assign(dictionary, stream);
        stream.ThrowOnDispose = true;
        try
        {
            await Assert.That(() => dictionary[typeof(Border)]).Throws<InvalidOperationException>();
            await using var rejected = Fragment(shared: true);
            await Assert.That(stream.Disposals).IsEqualTo(1);
            await Assert.That(() => Assign(dictionary, rejected)).Throws<InvalidOperationException>();
        }
        finally
        {
            stream.ThrowOnDispose = false;
        }
    }

    /// <summary>Retains native raw key locations when an override vetoes or throws after base inflation.</summary>
    /// <param name="throwAfterBase">Whether the first completed base inflation is followed by a hook failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task HookVetoRecreatesSharedValuesAndCannotReplayAfterReaderClosureAsync(bool throwAfterBase)
    {
        var dictionary = new VetoDictionary { ThrowAfterInflation = throwAfterBase };
        await using var stream = Fragment(shared: true, multiple: true, mixedSharing: true);
        var factory = Assign(dictionary, stream);
        object? first = null;
        if (throwAfterBase)
        {
            await Assert.That(() => dictionary[typeof(Border)]).Throws<InvalidOperationException>();
        }
        else
        {
            first = dictionary[typeof(Border)];
        }

        var afterFirst = stream.Disposals;
        var second = dictionary[typeof(Border)];

        await Assert.That(afterFirst).IsEqualTo(0);
        await Assert.That(second).IsTypeOf<Border>();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(factory.Writers).IsEqualTo(PairCount);
        await Assert.That(stream.Disposals).IsEqualTo(1);
        await Assert.That(dictionary.Count).IsEqualTo(PairCount);

        // Native stores the key record when canCache is false, while its inflation
        // counter still closes the reader. Further access cannot read that location.
        await Assert.That(() => dictionary[typeof(Border)]).Throws<NullReferenceException>();
        await Assert.That(factory.Writers).IsEqualTo(PairCount);
    }

    /// <summary>Retains earlier keys and the installed reader when sequential key insertion collides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateCompiledKeysRetainPartialInsertionAndTheCountedReaderAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true, multiple: true, duplicateKeys: true);

        await Assert.That(() => Assign(dictionary, stream)).Throws<ArgumentException>();
        await Assert.That(dictionary.Count).IsEqualTo(1);
        await Assert.That(stream.Disposals).IsEqualTo(0);
        var first = dictionary[typeof(Border)];
        dictionary.Remove(typeof(Border));
        await using var rejected = Fragment(shared: true);

        await Assert.That(first).IsTypeOf<Border>();
        await Assert.That(stream.Disposals).IsEqualTo(0);
        await Assert.That(() => Assign(dictionary, rejected)).Throws<InvalidOperationException>();
    }

    /// <summary>Uses the new writer context and clears failed locations even when the new section is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedAssignmentUpdatesWriterContextAndResetsFailedLocationsAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var original = Fragment(shared: true);
        var firstFactory = Assign(dictionary, original);
        firstFactory.FailConstruction = true;
        await Assert.That(() => dictionary[typeof(Border)]).Throws<InvalidOperationException>();
        var unavailable = dictionary.Contains(typeof(Border));
        await using var rejected = Fragment(shared: true);
        ResourceWriterFactory? replacementFactory = null;
        await Assert.That(() => Assign(dictionary, rejected, factory => replacementFactory = factory))
            .Throws<InvalidOperationException>();
        var availableAfterRejectedAssignment = dictionary.Contains(typeof(Border));
        var value = dictionary[typeof(Border)];

        await Assert.That(unavailable).IsFalse();
        await Assert.That(availableAfterRejectedAssignment).IsTrue();
        await Assert.That(value).IsTypeOf<Border>();
        await Assert.That(firstFactory.Writers).IsEqualTo(1);
        await Assert.That(replacementFactory!.Writers).IsEqualTo(1);
        await Assert.That(original.Disposals).IsEqualTo(1);
        await Assert.That(rejected.Disposals).IsEqualTo(0);
    }

    /// <summary>Lets captured enumerators read the ready dictionary value after reader closure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedCapturedEnumerationUsesTheReadyValueAfterSharedClosureAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true);
        var factory = Assign(dictionary, stream);
        var values = dictionary.Values;
        var entries = dictionary.GetEnumerator();
        var moved = entries.MoveNext();
        var first = entries.Value;
        var repeated = entries.Value;
        var capturedValues = values.GetEnumerator();
        var valuesMoved = capturedValues.MoveNext();
        var fromValues = capturedValues.Current;

        await Assert.That(moved).IsTrue();
        await Assert.That(valuesMoved).IsTrue();
        await Assert.That(first).IsTypeOf<Border>();
        await Assert.That(ReferenceEquals(first, repeated)).IsTrue();
        await Assert.That(ReferenceEquals(first, fromValues)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(stream.Disposals).IsEqualTo(1);
    }

    /// <summary>Uses live key lookup for deferred entries replaced or removed after enumeration is captured.</summary>
    /// <param name="remove">Whether to remove the key instead of replacing its value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CapturedEnumerationUsesLiveReplacementOrRemovalAsync(bool remove)
    {
        var dictionary = new ResourceDictionary();
        await using var stream = Fragment(shared: true);
        var factory = Assign(dictionary, stream);
        var entries = dictionary.GetEnumerator();
        var values = dictionary.Values;
        var replacement = new object();
        if (remove)
        {
            dictionary.Remove(typeof(Border));
        }
        else
        {
            dictionary[typeof(Border)] = replacement;
        }

        var moved = entries.MoveNext();
        var entryValue = entries.Value;
        var capturedValues = values.GetEnumerator();
        var valuesMoved = capturedValues.MoveNext();
        var value = capturedValues.Current;

        await Assert.That(moved).IsTrue();
        await Assert.That(valuesMoved).IsTrue();
        await Assert.That(ReferenceEquals(entryValue, remove ? null : replacement)).IsTrue();
        await Assert.That(ReferenceEquals(value, remove ? null : replacement)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(stream.Disposals).IsEqualTo(0);
    }

    /// <summary>Installs all compiled keys directly without public Add callbacks or a read-only guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompiledKeyInstallationBypassesPublicMutationAndReadOnlyChecksAsync()
    {
        var dictionary = new ResourceDictionary();
        typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.IsReadOnly))!.SetValue(dictionary, true);
        var changed = typeof(ResourceDictionary).GetEvent("Changed", BindingFlags.Static | BindingFlags.NonPublic)!;
        var notifications = 0;
        EventHandler handler = (sender, _) =>
        {
            if (!ReferenceEquals(sender, dictionary))
            {
                return;
            }

            notifications++;
        };
        _ = changed.GetAddMethod(true)!.Invoke(null, [handler]);
        try
        {
            await using var stream = Fragment(shared: true, multiple: true);
            _ = Assign(dictionary, stream);

            await Assert.That(dictionary.IsReadOnly).IsTrue();
            await Assert.That(dictionary.Count).IsEqualTo(PairCount);
            await Assert.That(dictionary.Contains(typeof(Border))).IsTrue();
            await Assert.That(dictionary.Contains(typeof(ContentControl))).IsTrue();
            await Assert.That(notifications).IsEqualTo(0);
            await Assert.That(stream.Disposals).IsEqualTo(0);
        }
        finally
        {
            _ = changed.GetRemoveMethod(true)!.Invoke(null, [handler]);
        }
    }

    /// <summary>Does not restore an obsolete failure location after a reentrant assignment reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssignmentResetDuringFailedConstructionDiscardsTheOldLocationAsync()
    {
        var dictionary = new ResourceDictionary();
        await using var original = Fragment(shared: true);
        var originalFactory = Assign(dictionary, original);
        await using var rejected = Fragment(shared: true);
        ResourceWriterFactory? replacementFactory = null;
        originalFactory.FailConstruction = true;
        originalFactory.OnCreateWriter = () =>
        {
            try
            {
                _ = Assign(dictionary, rejected, factory => replacementFactory = factory);
            }
            catch (InvalidOperationException)
            {
                // The original reader remains installed, while its old location list is discarded.
            }
        };

        await Assert.That(() => dictionary[typeof(Border)]).Throws<InvalidOperationException>();
        var availableAfterFailure = dictionary.Contains(typeof(Border));
        var retried = dictionary[typeof(Border)];

        await Assert.That(availableAfterFailure).IsTrue();
        await Assert.That(retried).IsTypeOf<Border>();
        await Assert.That(originalFactory.Writers).IsEqualTo(1);
        await Assert.That(replacementFactory!.Writers).IsEqualTo(1);
        await Assert.That(original.Disposals).IsEqualTo(1);
        await Assert.That(rejected.Disposals).IsEqualTo(0);
    }

    /// <summary>Falls back for a valid Media owner while preserving malformed-property failures.</summary>
    /// <param name="malformed">Whether the serialized property identifier is outside the known table.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task MediaPropertyOwnerFallsBackWithoutSuppressingMalformedRecordsAsync(bool malformed)
    {
        var dictionary = new ResourceDictionary();
        await using var stream = MediaGeometryDocument(malformed);
        if (malformed)
        {
            await Assert.That(() => new BamlComponentLoader().Load(dictionary, stream)).Throws<InvalidDataException>();
            await Assert.That(dictionary.Count).IsEqualTo(0);
            return;
        }

        new BamlComponentLoader().Load(dictionary, stream);
        var value = dictionary[typeof(Border)];

        await Assert.That(value).IsTypeOf<PathGeometry>();
        await Assert.That(((PathGeometry)value).Figures.Count).IsEqualTo(1);
        await Assert.That(((PathGeometry)value).Figures[0].StartPoint).IsEqualTo(new(0, 0));
    }

    /// <summary>Assigns actual BAML bytes through the real reader provider, converter and public property.</summary>
    /// <param name="dictionary">The receiving resource dictionary.</param>
    /// <param name="stream">The genuine compiled fragment and observable retained stream.</param>
    /// <param name="factoryCreated">An optional observer before the public assignment is attempted.</param>
    /// <returns>The exact supplied object writer factory.</returns>
    private static ResourceWriterFactory Assign(
        ResourceDictionary dictionary,
        Stream stream,
        Action<ResourceWriterFactory>? factoryCreated = null)
    {
        var documentType = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var emptyReader = new BinaryReader(Stream.Null);
        var document = Activator.CreateInstance(
            documentType,
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [dictionary, emptyReader],
            null)!;
        var providerType = documentType.GetNestedType("CompiledFragmentReader", BindingFlags.NonPublic)!;
        var readKeys = providerType.GetMethod("ReadKeys", BindingFlags.Instance | BindingFlags.NonPublic)!;
        object? provider = null;
        Func<Stream, IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader> Reader)>> decode = input =>
            (IReadOnlyList<(object Key, bool Shared, Func<System.Xaml.XamlReader> Reader)>)readKeys.Invoke(provider, [input])!;
        var createSchema = typeof(ResourceDictionary)
            .GetMethod("CreateCompiledSchema", BindingFlags.Static | BindingFlags.NonPublic)!;
        var schema = (XamlSchemaContext)createSchema.Invoke(null, [dictionary.GetType().Assembly, decode])!;
        provider = Activator.CreateInstance(
            providerType,
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [document, schema],
            null)!;
        var factory = new ResourceWriterFactory(schema);
        factoryCreated?.Invoke(factory);
        var context = new ConversionContext(dictionary, schema, factory);
        dictionary.DeferrableContent = (DeferrableContent)new DeferrableContentConverter().ConvertFrom(context, null, stream)!;
        return factory;
    }

    /// <summary>Writes a real fragment containing only canonical fixed records and known type identifiers.</summary>
    /// <param name="shared">Whether the serialized entry is shared.</param>
    /// <param name="multiple">Whether to include a second counted resource.</param>
    /// <param name="mixedSharing">Whether the second resource is explicitly nonshared.</param>
    /// <param name="duplicateKeys">Whether the second key collides with the first.</param>
    /// <returns>The compiled fragment with tracked disposal.</returns>
    private static TrackingStream Fragment(
        bool shared,
        bool multiple = false,
        bool mixedSharing = false,
        bool duplicateKeys = false)
    {
        Type[] types = multiple
            ? [typeof(Border), duplicateKeys ? typeof(Border) : typeof(ContentControl)]
            : [typeof(Border)];
        using var bytes = new MemoryStream();
        using (var writer = new BinaryWriter(bytes, System.Text.Encoding.UTF8, true))
        {
            for (var index = 0; index < types.Length; index++)
            {
                writer.Write(TypeKeyRecord); // DefAttributeKeyType.
                writer.Write(KnownTypeId(types[index]));
                writer.Write((byte)0);
                writer.Write(index * ValueTreeSize);
                writer.Write(shared && (!mixedSharing || index == 0));
                writer.Write(true);
            }

            foreach (var type in types)
            {
                writer.Write(StartRecord); // ElementStart.
                writer.Write(KnownTypeId(type));
                writer.Write((byte)0);
                writer.Write(EndRecord); // ElementEnd.
            }
        }

        return new(bytes.ToArray());
    }

    /// <summary>Writes a genuine known-type dictionary containing a converted Media geometry property.</summary>
    /// <param name="malformed">Whether to encode an invalid known property identifier.</param>
    /// <returns>The complete bounded BAML document.</returns>
    private static MemoryStream MediaGeometryDocument(bool malformed)
    {
        const string geometry = "M0,0 L1,1";
        using var section = new MemoryStream();
        using (var writer = new BinaryWriter(section, System.Text.Encoding.UTF8, true))
        {
            writer.Write(TypeKeyRecord);
            writer.Write(KnownTypeId(typeof(Border)));
            writer.Write((byte)0);
            writer.Write(0);
            writer.Write(true);
            writer.Write(true);
            writer.Write(StartRecord);
            writer.Write(KnownTypeId(typeof(PathGeometry)));
            writer.Write((byte)0);
            writer.Write(PropertyRecord);
            writer.Write7BitEncodedInt(sizeof(byte) + sizeof(short) + sizeof(byte) + geometry.Length);
            writer.Write(malformed ? short.MinValue : KnownPropertyId("PathGeometry_Figures"));
            writer.Write(geometry);
            writer.Write(EndRecord);
        }

        return WrapDictionarySection(section.ToArray());
    }

    /// <summary>Wraps a genuine deferred section in the canonical Microsoft BAML document records.</summary>
    /// <param name="section">The key table and serialized value section.</param>
    /// <returns>The complete bounded dictionary document.</returns>
    private static MemoryStream WrapDictionarySection(byte[] section)
    {
        MemoryStream document = new();
        using var writer = new BinaryWriter(document, System.Text.Encoding.UTF8, true);
        writer.Write(SignatureLength);
        writer.Write(System.Text.Encoding.Unicode.GetBytes("MSBAML"));
        for (var version = 0; version < VersionPairCount; version++)
        {
            writer.Write((ushort)0);
            writer.Write(MinorVersion);
        }

        writer.Write((byte)1); // DocumentStart.
        writer.Write(false);
        writer.Write(-1);
        writer.Write(false);
        writer.Write(StartRecord);
        writer.Write(KnownTypeId(typeof(ResourceDictionary)));
        writer.Write((byte)0);
        writer.Write(DeferredSectionRecord);
        writer.Write(section.Length);
        writer.Write(section);
        writer.Write(EndRecord);
        writer.Write((byte)PairCount); // DocumentEnd.
        document.Position = 0;
        return document;
    }

    /// <summary>Finds a negative known property identifier in the canonical Microsoft BAML table.</summary>
    /// <param name="propertyName">The owner-qualified canonical property name.</param>
    /// <returns>The corresponding negative protocol identifier.</returns>
    private static short KnownPropertyId(string propertyName)
    {
        var table = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlKnownProperties", true)!;
        var count = (int)table.GetMethod("GetCount", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!;
        var name = table.GetMethod("GetName", BindingFlags.Static | BindingFlags.NonPublic)!;
        for (var index = 1; index < count; index++)
        {
            if ((string)name.Invoke(null, [index])! == propertyName)
            {
                return checked((short)-index);
            }
        }

        throw new InvalidOperationException("The Media fixture property is missing from the known-property table.");
    }

    /// <summary>Uses the canonical WPF known-type table rather than private protocol identifier guesses.</summary>
    /// <param name="type">The framework type encoded in the fixture.</param>
    /// <returns>The corresponding negative Microsoft BAML type identifier.</returns>
    private static short KnownTypeId(Type type)
    {
        var table = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlKnownTypes", true)!;
        var count = (int)table.GetMethod("GetCount", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, null)!;
        var name = table.GetMethod("GetName", BindingFlags.Static | BindingFlags.NonPublic)!;
        for (var index = 1; index < count; index++)
        {
            if ((string)name.Invoke(null, [index])! == type.FullName)
            {
                return checked((short)-index);
            }
        }

        throw new InvalidOperationException("The genuine fragment type is missing from the known-type table.");
    }

    /// <summary>Exercises virtual value hooks without changing the reader's own shared flag.</summary>
    private sealed class VetoDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets whether the next completed base inflation throws from the override.</summary>
        internal bool ThrowAfterInflation { get; set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            base.OnGettingValue(key, ref value, out canCache);
            if (key is not Type type || type != typeof(Border))
            {
                return;
            }

            canCache = false;
            if (!ThrowAfterInflation)
            {
                return;
            }

            ThrowAfterInflation = false;
            throw new InvalidOperationException("The dictionary hook rejected the inflated value.");
        }
    }

    /// <summary>Observes reader ownership independently of the borrowed outer document stream.</summary>
    /// <param name="bytes">The genuine compiled fragment bytes.</param>
    private sealed class TrackingStream(byte[] bytes) : MemoryStream(bytes, false)
    {
        /// <summary>Gets the observed explicit disposal count.</summary>
        internal int Disposals { get; private set; }

        /// <summary>Gets or sets whether the reader closure throws.</summary>
        internal bool ThrowOnDispose { get; set; }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Disposals++;
                if (ThrowOnDispose)
                {
                    throw new InvalidOperationException("Reader closure failed.");
                }
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>Uses the real supplied writer path and optionally injects a construction failure.</summary>
    /// <param name="schema">The original BAML schema.</param>
    private sealed class ResourceWriterFactory(XamlSchemaContext schema) : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of actual resource writer requests.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets or sets whether construction fails before publishing any resource.</summary>
        internal bool FailConstruction { get; set; }

        /// <summary>Gets or sets an action that runs while the original construction location is active.</summary>
        internal Action? OnCreateWriter { get; set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            OnCreateWriter?.Invoke();
            if (FailConstruction)
            {
                throw new InvalidOperationException("Resource construction failed.");
            }

            return new(schema, settings);
        }
    }

    /// <summary>Supplies actual converter services for a dictionary destination.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="schema">The genuine BAML schema.</param>
    /// <param name="factory">The supplied resource writer factory.</param>
    private sealed class ConversionContext(ResourceDictionary dictionary, XamlSchemaContext schema, IXamlObjectWriterFactory factory) :
        ITypeDescriptorContext, IXamlSchemaContextProvider, IProvideValueTarget, IRootObjectProvider
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object Instance => dictionary;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext => schema;

        /// <inheritdoc/>
        public object TargetObject => dictionary;

        /// <inheritdoc/>
        public object TargetProperty => typeof(ResourceDictionary)
            .GetProperty(nameof(ResourceDictionary.DeferrableContent))!;

        /// <inheritdoc/>
        public object RootObject => dictionary;

        /// <inheritdoc/>
        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IXamlObjectWriterFactory))
            {
                return factory;
            }

            return serviceType == typeof(IXamlSchemaContextProvider) || serviceType == typeof(IProvideValueTarget) ||
                serviceType == typeof(IRootObjectProvider) ? this : null;
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
