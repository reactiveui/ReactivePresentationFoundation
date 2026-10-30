// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;
using DeferredFixture;

namespace RPF.Baml.Tests;

/// <summary>Checks deferred keys at the end of a compiled value section.</summary>
/// <remarks>
/// The original three-key dictionary is unchanged WPF SDK output compiled on Fedora.
/// All empty-resource variants are explicit protocol mutations; expectations follow pinned WPF source.
/// Nonterminal repeated offsets remain outside the current RPF cohort and are not claimed invalid in WPF.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationEmptyValuesTests
{
    /// <summary>The authenticated three-key SDK dictionary.</summary>
    private const string Fixture = "DAAAAE0AUwBCAEEATQBMAAAAYAAAAGAAAABgAAEA/////wEcQgAAPkZpeHR1cmUsIFZlcnNpb249MS4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1udWxsGzEdY2xyLW5hbWVzcGFjZTpEZWZlcnJlZEZpeHR1cmUPRGVmZXJyZWRGaXh0dXJlAAA1AgAAADkAAAAcWAEAVFByZXNlbnRhdGlvbkNvcmUsIFZlcnNpb249MTAuMC4wLjAsIEN1bHR1cmU9bmV1dHJhbCwgUHVibGljS2V5VG9rZW49MzFiZjM4NTZhZDM2NGUzNRxdAgBZUHJlc2VudGF0aW9uRnJhbWV3b3JrLCBWZXJzaW9uPTEwLjAuMC4wLCBDdWx0dXJlPW5ldXRyYWwsIFB1YmxpY0tleVRva2VuPTMxYmYzODU2YWQzNjRlMzUcZgMAYlN5c3RlbS5XaW5kb3dzLkNvbnRyb2xzLlJpYmJvbiwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HFMEAE9XaW5kb3dzQmFzZSwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj0zMWJmMzg1NmFkMzY0ZTM1HFMFAE9TeXN0ZW0uWGFtbCwgVmVyc2lvbj0xMC4wLjAuMCwgQ3VsdHVyZT1uZXV0cmFsLCBQdWJsaWNLZXlUb2tlbj1iNzdhNWM1NjE5MzRlMDg5HS0AAAAAJ0RlZmVycmVkRml4dHVyZS5Xcml0YWJsZUludGVyZmFjZVBhcmVudCAIAAAEcmVhbB8MAAAAAAAFTGFiZWwgEAEADGVtcHR5LXNoYXJlZCASAgAOZW1wdHktdW5zaGFyZWQD9P0ANQEAAAAVAAAAFEYAOWh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sL3ByZXNlbnRhdGlvbgQAAQACAAMABAAUOgF4LGh0dHA6Ly9zY2hlbWFzLm1pY3Jvc29mdC5jb20vd2luZngvMjAwNi94YW1sBAABAAIABQAEADUCAAAAAgAAABQnBWxvY2FsHWNsci1uYW1lc3BhY2U6RGVmZXJyZWRGaXh0dXJlAAA2OQAAACV+AAAAJgkAAAAAAAAAACYJAQAeAAAAAAAmCQIAPwAAAAABAwAAADUDAAAAAwAAACQKAAAEcmVhbJn9Ni4AAAAEAwAAADUEAAAAAwAAACQNAAAHdW51c2VkMZn9NjYAAAAEAwAAADUFAAAAAwAAACQNAAAHdW51c2VkMpn9NkkAAAAEBDUGAAAAAwAAAAI=";

    /// <summary>The SHA-256 of the original SDK output.</summary>
    private const string FixtureHash = "8fba931064d2fd7ec660f65365cf9aed34b74f127c76a9bea9a9567ec11c236d";

    /// <summary>The original real resource key.</summary>
    private const string RealKey = "real";

    /// <summary>The shared empty resource key.</summary>
    private const string SharedEmptyKey = "empty-shared";

    /// <summary>The resource key that can be shared or unshared.</summary>
    private const string LastEmptyKey = "empty-unshared";

    /// <summary>The serialized deferred-content start record.</summary>
    private const byte DeferredContentStart = 37;

    /// <summary>The size of the deferred-content record header.</summary>
    private const int SectionHeaderSize = 5;

    /// <summary>The section length field offset from its record marker.</summary>
    private const int SectionLengthOffset = 1;

    /// <summary>The second key offset field offset from the section marker.</summary>
    private const int SecondKeyOffset = 19;

    /// <summary>The third key offset field offset from the section marker.</summary>
    private const int ThirdKeyOffset = 29;

    /// <summary>The third key shared flag offset from the section marker.</summary>
    private const int ThirdSharedOffset = 33;

    /// <summary>The third key shared-set flag offset from the section marker.</summary>
    private const int ThirdSharedSetOffset = 34;

    /// <summary>The offset from the section marker to the first value.</summary>
    private const int FirstValueOffset = 35;

    /// <summary>The serialized size of the three key records.</summary>
    private const int KeysSize = 30;

    /// <summary>The number of keys in the original dictionary.</summary>
    private const int KeyCount = 3;

    /// <summary>Two trailing end-offset keys return null without a reader, writer, base URI or construction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedTrailingOffsetsDoNotInflateAWriterAsync()
    {
        WritableInterfaceParent.Constructions = 0;
        var original = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(original))).IsEqualTo(FixtureHash);
        var dictionary = new ObservedDictionary();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeTrailingEmptyValues(original, keepFirstValue: true, lastShared: false), false))
        {
            Load(dictionary, stream, factory);
        }

        dictionary.UriReads = 0;
        await Assert.That(dictionary.Count).IsEqualTo(KeyCount);
        await Assert.That(dictionary.ContainsKey(SharedEmptyKey)).IsTrue();
        await Assert.That(dictionary.ContainsKey(LastEmptyKey)).IsTrue();
        await Assert.That(dictionary[SharedEmptyKey]).IsNull();
        await Assert.That(dictionary[SharedEmptyKey]).IsNull();
        await Assert.That(dictionary[LastEmptyKey]).IsNull();
        await Assert.That(dictionary[LastEmptyKey]).IsNull();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(dictionary.UriReads).IsEqualTo(0);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(0);
        var real = (WritableInterfaceParent)dictionary[RealKey]!;
        await Assert.That(real.Label).IsEqualTo(RealKey);
        await Assert.That(factory.Writers).IsEqualTo(1);
        await Assert.That(dictionary.UriReads > 0).IsTrue();
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(1);
        await Assert.That(ReferenceEquals(dictionary[RealKey], real)).IsTrue();
        await Assert.That(GetReaderLease(dictionary)).IsNotNull();
    }

    /// <summary>Empty shared entries release the lease only once each; an unshared entry retains it.</summary>
    /// <param name="lastShared">Whether the last empty resource is shared.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task KeysOnlySectionRespectsSharedLeaseAccountingAsync(bool lastShared)
    {
        WritableInterfaceParent.Constructions = 0;
        var bytes = Convert.FromBase64String(Fixture);
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(bytes))).IsEqualTo(FixtureHash);
        var dictionary = new ObservedDictionary();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeTrailingEmptyValues(bytes, keepFirstValue: false, lastShared), false))
        {
            Load(dictionary, stream, factory);
        }

        dictionary.UriReads = 0;
        var initialLease = GetReaderLease(dictionary);
        await Assert.That(initialLease).IsNotNull();
        await Assert.That(dictionary[RealKey]).IsNull();
        await Assert.That(dictionary[RealKey]).IsNull();
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), initialLease)).IsTrue();
        await Assert.That(dictionary[SharedEmptyKey]).IsNull();
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), initialLease)).IsTrue();
        await Assert.That(dictionary[LastEmptyKey]).IsNull();
        await Assert.That(dictionary[LastEmptyKey]).IsNull();
        await Assert.That(GetReaderLease(dictionary) is null).IsEqualTo(lastShared);
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(dictionary.UriReads).IsEqualTo(0);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(0);
    }

    /// <summary>A position beyond the bounded section remains rejected before any writer or user object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OffsetBeyondSectionIsRejectedDuringPreflightAsync()
    {
        WritableInterfaceParent.Constructions = 0;
        var bytes = MakeTrailingEmptyValues(Convert.FromBase64String(Fixture), keepFirstValue: true, lastShared: true);
        var section = FindSection(bytes);
        var second = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), second + 1);
        var dictionary = new ObservedDictionary();
        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(dictionary, stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<InvalidDataException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(0);
    }

    /// <summary>Removes final value trees and points their keys exactly at the new section end.</summary>
    /// <param name="bytes">The original authenticated SDK output.</param>
    /// <param name="keepFirstValue">Whether the first resource keeps its original value tree.</param>
    /// <param name="lastShared">Whether the last resource is shared.</param>
    /// <returns>The bounded synthetic document.</returns>
    private static byte[] MakeTrailingEmptyValues(byte[] bytes, bool keepFirstValue, bool lastShared)
    {
        var section = FindSection(bytes);
        var oldLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset));
        var firstLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset));
        var keepLength = keepFirstValue ? firstLength : 0;
        var values = section + FirstValueOffset;
        var cutStart = values + keepLength;
        var cutEnd = section + SectionHeaderSize + oldLength;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset), KeysSize + keepLength);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), keepLength);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), keepLength);
        bytes[section + ThirdSharedOffset] = lastShared ? (byte)1 : (byte)0;
        bytes[section + ThirdSharedSetOffset] = 1;
        var result = new byte[bytes.Length - (cutEnd - cutStart)];
        bytes.AsSpan(0, cutStart).CopyTo(result);
        bytes.AsSpan(cutEnd).CopyTo(result.AsSpan(cutStart));
        return result;
    }

    /// <summary>Finds the unique authenticated SDK key table.</summary>
    /// <param name="bytes">The SDK output or its bounded mutation.</param>
    /// <returns>The section marker offset.</returns>
    private static int FindSection(byte[] bytes)
    {
        var prefix = Convert.FromHexString("2609000000000000000026090100");
        var key = bytes.AsSpan().IndexOf(prefix);
        const int recordHeaderSize = 5;
        if (key < recordHeaderSize || bytes[key - recordHeaderSize] != DeferredContentStart || bytes.AsSpan(key + 1).IndexOf(prefix) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK key table changed.");
        }

        return key - recordHeaderSize;
    }

    /// <summary>Reads the compiled reader lease without materializing a resource.</summary>
    /// <param name="dictionary">The observed dictionary.</param>
    /// <returns>The retained lease, or null after release.</returns>
    private static object? GetReaderLease(ResourceDictionary dictionary) =>
        typeof(ResourceDictionary).GetField("_compiledContentLease", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dictionary);

    /// <summary>Loads compiled BAML through a supplied deferred writer factory.</summary>
    /// <param name="dictionary">The receiving component root.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, reader], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts base URI reads on the actual component root.</summary>
    private sealed class ObservedDictionary : ResourceDictionary, IUriContext
    {
        /// <summary>The stored base URI.</summary>
        private Uri _uri = new("https://example.invalid/component.xaml", UriKind.Absolute);

        /// <summary>Gets or sets the base URI getter count.</summary>
        internal int UriReads { get; set; }

        /// <inheritdoc/>
        Uri IUriContext.BaseUri
        {
            get
            {
                UriReads++;
                return _uri;
            }

            set => _uri = value;
        }
    }

    /// <summary>Counts deferred writer creation.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writers.</summary>
        internal int Writers { get; private set; }

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
