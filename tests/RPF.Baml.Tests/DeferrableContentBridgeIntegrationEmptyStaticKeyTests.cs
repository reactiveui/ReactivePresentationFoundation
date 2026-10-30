// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks synthetic empty static keys through the real deferred dictionary bridge.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationEmptyStaticKeyTests
{
    /// <summary>The original SDK-compiled named static-key dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HUUAAAAAP0RlZmVycmVkRml4dHVyZS5EZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VQcm9iZR8MAAAAAAAFTGFiZWwfDQEApv0ABk1lbWJlcgP0/QA1AQAAABUAAAAURgA5aHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwvcHJlc2VudGF0aW9uBAABAAIAAwAEABQ6AXgsaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93aW5meC8yMDA2L3hhbWwEAAEAAgAFAAQANQIAAAACAAAAFCcFbG9jYWwdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUAADY5AAAAJXsAAAAopv0AAAAAAAAANQMAAAA5AAAAJEQBAD5sb2NhbDpEZWZlcnJhYmxlQ29udGVudEJyaWRnZUludGVncmF0aW9uUmVzb3VyY2VLZXlzLkltcG9ydGFudJn9KQMAAAA2AwAAACQSAAAMbmFtZWQtc3RhdGljmf02kgAAAAQENQQAAAADAAAAAg==";

    /// <summary>The original SDK output hash.</summary>
    private const string FixtureHash = "e9e29666a6bc9aa14b03909af7a9acb6de7b5c88d2bbbb0472e51e75b0149d5d";

    /// <summary>The SDK-compiled static member text.</summary>
    private const string MemberText = "local:DeferrableContentBridgeIntegrationResourceKeys.Important";

    /// <summary>The start and end nodes in an empty static key.</summary>
    private const int EmptyKeyNodeCount = 2;

    /// <summary>Passes an empty key to the supplied writer before evaluation fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyKeyReachesWriterBeforeProvideValueAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetFixture(true), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.Nodes.Count).IsEqualTo(EmptyKeyNodeCount);
            await Assert.That(factory.Nodes[0]).IsEqualTo("StartObject:StaticExtension");
            await Assert.That(factory.Nodes[1]).IsEqualTo("EndObject");
            await Assert.That(factory.CompletedKeys).IsEqualTo(1);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(dictionary.Count).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Evaluates an empty root extension within the key writer when root evaluation is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyKeyFailsWithinWriterWhenRootEvaluationIsEnabledAsync()
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            var factory = new RecordingFactory { SkipRoot = false };
            await using var stream = new MemoryStream(GetFixture(true), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<XamlObjectWriterException>();
            await Assert.That(error.InnerException!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(1);
            await Assert.That(factory.Nodes.Count).IsEqualTo(EmptyKeyNodeCount);
            await Assert.That(factory.CompletedKeys).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
            await Assert.That(dictionary.Count).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Applies dictionary guards before requesting an empty-key writer.</summary>
    /// <param name="activeReader">Whether a previously active reader supplies the guard.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyKeyHonorsDictionaryGuardsAsync(bool activeReader)
    {
        var state = new DeferrableContentBridgeIntegrationComplexKeyState();
        var previous = DeferrableContentBridgeIntegrationComplexKeyState.Current;
        DeferrableContentBridgeIntegrationComplexKeyState.Current = state;
        try
        {
            var dictionary = new DictionaryRoot();
            if (activeReader)
            {
                await using var initial = new MemoryStream(GetFixture(false), false);
                Load(dictionary, initial, new RecordingFactory());
                state.Calls.Clear();
            }
            else
            {
                var source = new Uri("https://example.test/empty-static-key-source.xaml");
                ResourceDictionary.RegisterSource(source, static () => new ResourceDictionary());
                dictionary.Source = source;
            }

            var factory = new RecordingFactory();
            await using var stream = new MemoryStream(GetFixture(true), false);
            var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(factory.KeyWriters).IsEqualTo(0);
            await Assert.That(factory.Nodes.Count).IsEqualTo(0);
            await Assert.That(state.Calls.Count).IsEqualTo(0);
            await Assert.That(state.ValueConstructions).IsEqualTo(0);
        }
        finally
        {
            DeferrableContentBridgeIntegrationComplexKeyState.Current = previous;
        }
    }

    /// <summary>Authenticates the SDK output and optionally removes its complete named member record.</summary>
    /// <param name="empty">Whether to synthesize an empty static extension.</param>
    /// <returns>The independent compiled document.</returns>
    private static byte[] GetFixture(bool empty)
    {
        var bytes = Convert.FromBase64String(Fixture);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(FixtureHash)))
        {
            throw new InvalidDataException("The SDK static key fixture changed.");
        }

        if (!empty)
        {
            return bytes;
        }

        var section = UniqueOffset(bytes, Convert.FromHexString("257B00000028A6FD00000000000000"));
        var member = UniqueOffset(bytes, Convert.FromHexString("244401003E"));
        const int recordPrefixSize = 5;
        const int converterSize = 2;
        const int sectionLengthOffset = 1;
        var length = recordPrefixSize + Encoding.UTF8.GetByteCount(MemberText) + converterSize;
        var result = new byte[bytes.Length - length];
        bytes.AsSpan(0, member).CopyTo(result);
        bytes.AsSpan(member + length).CopyTo(result.AsSpan(member));
        var sectionLength = BinaryPrimitives.ReadInt32LittleEndian(result.AsSpan(section + sectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(section + sectionLengthOffset), sectionLength - length);
        return result;
    }

    /// <summary>Finds a unique authenticated SDK record marker.</summary>
    /// <param name="bytes">The compiled document.</param>
    /// <param name="marker">The marker to find.</param>
    /// <returns>The marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The SDK record marker changed.");
        }

        return offset;
    }

    /// <summary>Loads a compiled dictionary using the supplied key writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The supplied writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Records the key writer's nodes and preserves its root extension.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets whether the key writer preserves the root extension.</summary>
        internal bool SkipRoot { get; init; } = true;

        /// <summary>Gets the number of key objects whose end completed.</summary>
        internal int CompletedKeys { get; private set; }

        /// <summary>Gets the captured key nodes.</summary>
        internal List<string> Nodes { get; } = [];

        /// <summary>Gets the number of requested key writers.</summary>
        internal int KeyWriters { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            if (settings is null)
            {
                KeyWriters++;
                return new RecordingWriter(Nodes, SkipRoot, () => CompletedKeys++);
            }

            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }

    /// <summary>Captures the empty static extension nodes.</summary>
    /// <param name="nodes">The node observations.</param>
    /// <param name="skipRoot">Whether to preserve the root extension.</param>
    /// <param name="completed">The successful end callback.</param>
    private sealed class RecordingWriter(List<string> nodes, bool skipRoot, Action completed) : XamlObjectWriter(
        System.Windows.Markup.XamlReader.GetWpfSchemaContext(),
        new XamlObjectWriterSettings { SkipProvideValueOnRoot = skipRoot })
    {
        /// <inheritdoc/>
        public override void WriteStartObject(XamlType xamlType)
        {
            nodes.Add($"StartObject:{xamlType.Name}");
            base.WriteStartObject(xamlType);
        }

        /// <inheritdoc/>
        public override void WriteEndObject()
        {
            nodes.Add("EndObject");
            base.WriteEndObject();
            completed();
        }
    }
}
