// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks SDK-compiled x:Static keys in deferred resource dictionaries.</summary>
/// <remarks>The unchanged WPF SDK fixture was compiled on Fedora; expected timing follows pinned WPF source.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationStaticKeyTests
{
    /// <summary>The authentic SDK dictionary with two distinct namespace prefixes.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AwAAAAIAAAAbGxJjbHItbmFtZXNwYWNlOktleUEES2V5QQAANQQAAAACAAAAGxsSY2xyLW5hbWVzcGFjZTpLZXlCBEtleUIAADUFAAAAAgAAABxYAQBUUHJlc2VudGF0aW9uQ29yZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HF0CAFlQcmVzZW50YXRpb25GcmFtZXdvcmssIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxmAwBiU3lzdGVtLldpbmRvd3MuQ29udHJvbHMuUmliYm9uLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkcUwQAT1dpbmRvd3NCYXNlLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcUwUAT1N5c3RlbS5YYW1sLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPWI3N2E1YzU2MTkzNGUwODkdRQAAAAA/RGVmZXJyZWRGaXh0dXJlLkRlZmVycmFibGVDb250ZW50QnJpZGdlSW50ZWdyYXRpb25SZXNvdXJjZVByb2JlHwwAAAAAAAVMYWJlbAP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCMBZB1jbHItbmFtZXNwYWNlOkRlZmVycmVkRml4dHVyZQAANQMAAAACAAAAFBgBYRJjbHItbmFtZXNwYWNlOktleUEAADUEAAAAAgAAABQYAWISY2xyLW5hbWVzcGFjZTpLZXlCAAA1BQAAAAIAAAAlkwAAACim/QAAAAAAAAA1BgAAADUAAAAqEBQSYTpTY29wZWRLZXlzLlRva2VuKykopv0AHwAAAAAANQcAAAA1AAAAKhAUEmI6U2NvcGVkS2V5cy5Ub2tlbispAwAAADUGAAAAAwAAACQLAAAFYWxwaGGZ/TZbAAAABAMAAAA1BwAAAAMAAAAkCgAABGJldGGZ/TZbAAAABAQ1CAAAAAMAAAAC";

    /// <summary>The SHA-256 of the unchanged SDK output.</summary>
    private const string FixtureHash = "55862dabac12506bfd6d72109d5416384ab334dda4238f4ecec8753bb7a0b45b";

    /// <summary>The number of SDK keys.</summary>
    private const int KeyCount = 2;

    /// <summary>The first SDK resource label.</summary>
    private const string AlphaLabel = "alpha";

    /// <summary>The second SDK resource label.</summary>
    private const string BetaLabel = "beta";

    /// <summary>The first key getter observation.</summary>
    private const string FirstCall = "A";

    /// <summary>The second key getter observation.</summary>
    private const string SecondCall = "B";

    /// <summary>Evaluates key getters during installation while keeping keyed values lazy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticKeysResolveAtInstallationAndValuesRemainLazyAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            var bytes = GetSdkFixture();
            await using (var stream = new MemoryStream(bytes, false))
            {
                Load(dictionary, stream, factory);
            }

            await CheckKeyCalls(state);
            await Assert.That(dictionary.Count).IsEqualTo(KeyCount);
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(dictionary.ContainsKey(state.KeyB)).IsTrue();
            await Assert.That(factory.KeyWriters).IsEqualTo(KeyCount);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(state.ValueSetters).IsEqualTo(0);
            var first = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyA]!;
            var second = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyB]!;
            await Assert.That(first.Label).IsEqualTo(AlphaLabel);
            await Assert.That(second.Label).IsEqualTo(BetaLabel);
            await Assert.That(ReferenceEquals(first, second)).IsFalse();
            await Assert.That(ReferenceEquals(dictionary[state.KeyA], first)).IsTrue();
            await Assert.That(ReferenceEquals(dictionary[state.KeyB], second)).IsTrue();
            await Assert.That(factory.ValueWriters).IsEqualTo(KeyCount);
            await Assert.That(state.ValueConstructions).IsEqualTo(KeyCount);
            await Assert.That(state.ValueSetters).IsEqualTo(KeyCount);
            await CheckKeyCalls(state);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Resolves SDK prefixes through the built-in deferred writer factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInFactoryResolvesStaticKeysAndKeepsValuesLazyAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, null);
            }

            await CheckKeyCalls(state);
            await Assert.That(dictionary.Count).IsEqualTo(KeyCount);
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(dictionary.ContainsKey(state.KeyB)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(state.ValueSetters).IsEqualTo(0);
            var first = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyA]!;
            var second = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyB]!;
            await Assert.That(first.Label).IsEqualTo(AlphaLabel);
            await Assert.That(second.Label).IsEqualTo(BetaLabel);
            await Assert.That(ReferenceEquals(dictionary[state.KeyA], first)).IsTrue();
            await Assert.That(ReferenceEquals(dictionary[state.KeyB], second)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(KeyCount);
            await Assert.That(state.ValueSetters).IsEqualTo(KeyCount);
            await CheckKeyCalls(state);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects Source before evaluating complex keys or constructing values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceRejectionPrecedesKeyGetterAndWriterAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var source = new Uri("https://example.test/complex-key-source-precedence.xaml");
            ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
            var dictionary = new DictionaryRoot { Source = source };
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Rejects a second reader before evaluating its keys while retaining its writer factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActiveReaderRejectionPrecedesSecondKeyEvaluationAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var firstFactory = new RecordingFactory();
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, firstFactory);
            }

            await CheckKeyCalls(state);
            state.Calls.Clear();
            var secondFactory = new RecordingFactory();
            await using var secondStream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, secondStream, secondFactory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(secondFactory.KeyWriters).IsEqualTo(0);
            await Assert.That(secondFactory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            var value = (DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyA]!;
            await Assert.That(value.Label).IsEqualTo(AlphaLabel);
            await Assert.That(ReferenceEquals(dictionary[state.KeyA], value)).IsTrue();
            await Assert.That(firstFactory.KeyWriters).IsEqualTo(KeyCount);
            await Assert.That(firstFactory.ValueWriters).IsEqualTo(0);
            await Assert.That(secondFactory.KeyWriters).IsEqualTo(0);
            await Assert.That(secondFactory.ValueWriters).IsEqualTo(1);
            await Assert.That(state.ValueConstructions).IsEqualTo(1);
            await Assert.That(state.ValueSetters).IsEqualTo(1);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Uses the replaced factory and the outer provider after a reentrant rejected assignment.</summary>
    /// <remarks>The rejected document has a synthetic unsupported mapping for the second key prefix.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantRejectedAssignmentChangesFactoryButKeepsOuterKeyProviderAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var secondFactory = new RecordingFactory();
            var firstFactory = new RecordingFactory();
            TargetInvocationException? rejection = null;
            var callsBeforeRejection = -1;
            firstFactory.FirstKeyWriterCallback = () =>
            {
                callsBeforeRejection = state.Calls.Count;
                using var stream = new MemoryStream(ReplaceStaticKeyNamespace(GetSdkFixture(), "clr-namespace:KeyB"u8), false);
                try
                {
                    Load(dictionary, stream, secondFactory);
                }
                catch (TargetInvocationException exception)
                {
                    rejection = exception;
                }
            };
            await using (var stream = new MemoryStream(GetSdkFixture(), false))
            {
                Load(dictionary, stream, firstFactory);
            }

            await Assert.That(rejection).IsNotNull();
            await Assert.That(rejection!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(callsBeforeRejection).IsEqualTo(0);
            await CheckKeyCalls(state);
            await Assert.That(firstFactory.KeyWriters).IsEqualTo(1);
            await Assert.That(secondFactory.KeyWriters).IsEqualTo(1);
            await Assert.That(firstFactory.ValueWriters).IsEqualTo(0);
            await Assert.That(secondFactory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(dictionary.ContainsKey(state.KeyB)).IsTrue();
            await Assert.That(((DeferrableContentBridgeIntegrationResourceProbe)dictionary[state.KeyB]!).Label).IsEqualTo(BetaLabel);
            await Assert.That(secondFactory.ValueWriters).IsEqualTo(1);
            await CheckKeyCalls(state);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Preserves ordered partial key insertion when a later key is already present.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateSecondKeyLeavesFirstKeyInstalledAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var existing = new object();
            dictionary.Add(state.KeyB, existing);
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(ContainsException<ArgumentException>(error)).IsTrue();
            await CheckKeyCalls(state);
            await Assert.That(factory.KeyWriters).IsEqualTo(KeyCount);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(ReferenceEquals(dictionary[state.KeyB], existing)).IsTrue();
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Preserves the original later getter failure and the earlier installed key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingSecondKeyPreservesEarlierInsertionAsync()
    {
        var failure = new InvalidOperationException("static key getter failure");
        var state = new DeferrableContentBridgeIntegrationComplexKeyState { FailureB = failure };
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetSdkFixture(), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(ContainsException(error, failure)).IsTrue();
            await CheckKeyCalls(state);
            await Assert.That(factory.KeyWriters).IsEqualTo(KeyCount);
            await Assert.That(factory.ValueWriters).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(dictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(dictionary.ContainsKey(state.KeyB)).IsFalse();
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Uses custom writer resolution and rejects unsupported provider resolution for a synthetic namespace.</summary>
    /// <remarks>Both equal-length namespace occurrences in the authenticated SDK output are replaced.</remarks>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedStaticKeyNamespaceUsesFactoryResolutionOrRejectsProviderAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var bytes = ReplaceStaticKeyNamespace(GetSdkFixture(), "clr-namespace:KeyA"u8);
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(bytes, false);
            var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(ContainsException<NotSupportedException>(error)).IsTrue();
            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);

            var customFactory = new RecordingFactory { ResolveKeys = true };
            var customDictionary = new DictionaryRoot();
            await using (var customStream = new MemoryStream(bytes, false))
            {
                Load(customDictionary, customStream, customFactory);
            }

            await CheckKeyCalls(state);
            await Assert.That(customFactory.KeyWriters).IsEqualTo(KeyCount);
            await Assert.That(customDictionary.ContainsKey(state.KeyA)).IsTrue();
            await Assert.That(customDictionary.ContainsKey(state.KeyB)).IsTrue();
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            state.Calls.Clear();

            var source = new Uri("https://example.test/complex-key-unsupported-source.xaml");
            ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
            var sourced = new DictionaryRoot { Source = source };
            var sourceFactory = new RecordingFactory();
            await using var sourceStream = new MemoryStream(bytes, false);
            var sourceError = await Assert.That(() => Load(sourced, sourceStream, sourceFactory)).Throws<TargetInvocationException>();
            await Assert.That(sourceError!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(sourceFactory.KeyWriters).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Checks the two static getter callbacks in source order.</summary>
    /// <param name="state">The current test state.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckKeyCalls(DeferrableContentBridgeIntegrationComplexKeyState state)
    {
        await Assert.That(state.Calls.Count).IsEqualTo(KeyCount);
        await Assert.That(state.Calls[0]).IsEqualTo(FirstCall);
        await Assert.That(state.Calls[1]).IsEqualTo(SecondCall);
    }

    /// <summary>Finds an exception type in the wrapper chain.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="error">The outer failure.</param>
    /// <returns>Whether the chain contains the requested type.</returns>
    private static bool ContainsException<T>(Exception? error)
        where T : Exception
    {
        for (var current = error; current is not null; current = current.InnerException)
        {
            if (current is T)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the exact exception instance in the wrapper chain.</summary>
    /// <param name="error">The outer failure.</param>
    /// <param name="expected">The expected instance.</param>
    /// <returns>Whether the chain contains the instance.</returns>
    private static bool ContainsException(Exception? error, Exception expected)
    {
        for (var current = error; current is not null; current = current.InnerException)
        {
            if (ReferenceEquals(current, expected))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Decodes and authenticates the SDK output.</summary>
    /// <returns>The original compiler bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Replaces both SDK namespace strings with an equally sized unsupported URI.</summary>
    /// <param name="bytes">The authenticated SDK bytes to mutate.</param>
    /// <param name="original">The SDK namespace bytes to replace.</param>
    /// <returns>The mutated document bytes.</returns>
    private static byte[] ReplaceStaticKeyNamespace(byte[] bytes, ReadOnlySpan<byte> original)
    {
        var replacement = "urn:unsupportedKey"u8;
        const int expectedOccurrences = 2;
        var remaining = bytes.AsSpan();
        for (var index = 0; index < expectedOccurrences; index++)
        {
            var offset = remaining.IndexOf(original);
            if (offset < 0)
            {
                throw new InvalidDataException("The authenticated SDK namespace marker changed.");
            }

            replacement.CopyTo(remaining[offset..]);
            remaining = remaining[(offset + original.Length)..];
        }

        if (remaining.IndexOf(original) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK namespace marker is not unique.");
        }

        return bytes;
    }

    /// <summary>Loads a compiled dictionary through the supplied deferred writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The supplied writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory? factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        if (factory is not null)
        {
            type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        }

        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts key writers requested with null settings separately from value writers.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets or sets a callback invoked for the first key-writer request.</summary>
        internal Action? FirstKeyWriterCallback { get; set; }

        /// <summary>Gets a value indicating whether this factory resolves keys in its own writer.</summary>
        internal bool ResolveKeys { get; init; }

        /// <summary>Gets the number of null-settings key writers.</summary>
        internal int KeyWriters { get; private set; }

        /// <summary>Gets the number of deferred value writers.</summary>
        internal int ValueWriters { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            if (settings is null)
            {
                KeyWriters++;
                if (KeyWriters == 1)
                {
                    FirstKeyWriterCallback?.Invoke();
                }

                if (!ResolveKeys)
                {
                    return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), new XamlObjectWriterSettings { SkipProvideValueOnRoot = true });
                }

                var writer = new XamlObjectWriter(System.Windows.Markup.XamlReader.GetWpfSchemaContext());
                var assembly = typeof(KeyA.ScopedKeys).Assembly.GetName().Name;
                writer.WriteNamespace(new($"clr-namespace:KeyA;assembly={assembly}", "a"));
                writer.WriteNamespace(new($"clr-namespace:KeyB;assembly={assembly}", "b"));
                return writer;
            }

            ValueWriters++;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
