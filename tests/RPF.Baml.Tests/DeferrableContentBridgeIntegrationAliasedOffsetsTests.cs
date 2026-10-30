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

/// <summary>Checks aliased deferred offsets and first-root termination.</summary>
/// <remarks>
/// The authenticated SDK dictionary supplies key and type metadata. All alias and tail
/// variants are explicit protocol mutations; expectations follow pinned WPF source.
/// Rejection of decreasing or beyond-end offsets describes only this bounded RPF cohort.
/// </remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationAliasedOffsetsTests
{
    /// <summary>The original SDK dictionary hash.</summary>
    private const string FixtureHash = "8fba931064d2fd7ec660f65365cf9aed34b74f127c76a9bea9a9567ec11c236d";

    /// <summary>The first resource key and label.</summary>
    private const string RealKey = "real";

    /// <summary>The alias resource key.</summary>
    private const string AliasKey = "empty-shared";

    /// <summary>The later unshared resource key.</summary>
    private const string LaterKey = "empty-unshared";

    /// <summary>The later resource's original SDK label.</summary>
    private const string LaterLabel = "unused1";

    /// <summary>The offset of the section size field.</summary>
    private const int SectionLengthOffset = 1;

    /// <summary>The offset of the second key's value position.</summary>
    private const int SecondKeyOffset = 19;

    /// <summary>The offset of the third key's value position.</summary>
    private const int ThirdKeyOffset = 29;

    /// <summary>The offset of the second key's shared flag.</summary>
    private const int SecondSharedOffset = 23;

    /// <summary>The offset of the second key's shared-set flag.</summary>
    private const int SecondSharedSetOffset = 24;

    /// <summary>The offset of the third key's shared flag.</summary>
    private const int ThirdSharedOffset = 33;

    /// <summary>The offset of the third key's shared-set flag.</summary>
    private const int ThirdSharedSetOffset = 34;

    /// <summary>The offset from the section marker to its value trees.</summary>
    private const int FirstValueOffset = 35;

    /// <summary>The combined section header and size field length.</summary>
    private const int SectionHeaderSize = 5;

    /// <summary>The size of the three SDK key records.</summary>
    private const int KeysSize = 30;

    /// <summary>The number of keys.</summary>
    private const int KeyCount = 3;

    /// <summary>The expected number of first lookups.</summary>
    private const int InitialLookups = 2;

    /// <summary>The number of additional unshared later lookups.</summary>
    private const int LaterLookups = 2;

    /// <summary>The injected line on the first root.</summary>
    private const int RootLine = 41;

    /// <summary>The line that follows the first root but must not be consumed.</summary>
    private const int IgnoredLine = 88;

    /// <summary>The following resource's position-only value.</summary>
    private const int LaterPosition = 5;

    /// <summary>The size of a full line record.</summary>
    private const int FullLineSize = 9;

    /// <summary>The size of a position-only record.</summary>
    private const int PositionRecordSize = 5;

    /// <summary>The serialized full-line record kind.</summary>
    private const byte FullLine = 53;

    /// <summary>The serialized position-only record kind.</summary>
    private const byte PositionOnly = 54;

    /// <summary>The serialized invalid record after the first complete root.</summary>
    private const byte InvalidRecord = 255;

    /// <summary>Aliased keys inflate independently and retain their own sharing and lease state.</summary>
    /// <param name="aliasUnshared">Whether the alias disables sharing.</param>
    /// <param name="reverse">Whether to request the alias before the original key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task NonterminalAliasKeysInflateIndependentlyAsync(bool aliasUnshared, bool reverse)
    {
        WritableInterfaceParent.Constructions = 0;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(MakeAliases(GetSdkFixture(), aliasUnshared), false))
        {
            Load(dictionary, stream, factory);
        }

        var lease = GetReaderLease(dictionary);
        await Assert.That(lease).IsNotNull();
        await Assert.That(dictionary.Count).IsEqualTo(KeyCount);
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(0);
        var firstKey = reverse ? AliasKey : RealKey;
        var secondKey = reverse ? RealKey : AliasKey;
        var first = (WritableInterfaceParent)dictionary[firstKey]!;
        var second = (WritableInterfaceParent)dictionary[secondKey]!;
        await Assert.That(first.Label).IsEqualTo(RealKey);
        await Assert.That(second.Label).IsEqualTo(RealKey);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(factory.Writers).IsEqualTo(InitialLookups);
        var real = reverse ? second : first;
        var alias = reverse ? first : second;
        await Assert.That(ReferenceEquals(dictionary[RealKey], real)).IsTrue();
        await Assert.That(ReferenceEquals(dictionary[AliasKey], alias)).IsEqualTo(!aliasUnshared);
        await CheckLaterUnshared(dictionary);
        var expected = InitialLookups + LaterLookups + (aliasUnshared ? 1 : 0);
        await Assert.That(factory.Writers).IsEqualTo(expected);
        await Assert.That(WritableInterfaceParent.Constructions).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), lease)).IsTrue();
    }

    /// <summary>Counts each shared alias separately and releases the lease after the final shared key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedAliasesReleaseLeaseOnlyAfterEachKeyInflatesAsync()
    {
        var bytes = MakeAliases(GetSdkFixture(), aliasUnshared: false);
        var section = FindSection(bytes);
        bytes[section + ThirdSharedOffset] = 1;
        bytes[section + ThirdSharedSetOffset] = 1;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        var lease = GetReaderLease(dictionary);
        await Assert.That(lease).IsNotNull();
        var real = (WritableInterfaceParent)dictionary[RealKey]!;
        await Assert.That(ReferenceEquals(dictionary[RealKey], real)).IsTrue();
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), lease)).IsTrue();
        var alias = (WritableInterfaceParent)dictionary[AliasKey]!;
        await Assert.That(ReferenceEquals(real, alias)).IsFalse();
        await Assert.That(ReferenceEquals(dictionary[AliasKey], alias)).IsTrue();
        await Assert.That(ReferenceEquals(GetReaderLease(dictionary), lease)).IsTrue();
        var later = (WritableInterfaceParent)dictionary[LaterKey]!;
        await Assert.That(later.Label).IsEqualTo(LaterLabel);
        await Assert.That(ReferenceEquals(dictionary[LaterKey], later)).IsTrue();
        await Assert.That(factory.Writers).IsEqualTo(KeyCount);
        await Assert.That(GetReaderLease(dictionary)).IsNull();
    }

    /// <summary>Stops at the first completed root even if its segment has an unsupported trailing byte.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostRootMalformedByteIsNotReadAsync()
    {
        var bytes = MakeAliases(GetSdkFixture(), aliasUnshared: false);
        bytes = InsertPostRootTail(bytes, [InvalidRecord]);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        var first = (WritableInterfaceParent)dictionary[RealKey]!;
        var alias = (WritableInterfaceParent)dictionary[AliasKey]!;
        await Assert.That(first.Label).IsEqualTo(RealKey);
        await Assert.That(alias.Label).IsEqualTo(RealKey);
        await Assert.That(ReferenceEquals(first, alias)).IsFalse();
        await CheckLaterUnshared(dictionary);
    }

    /// <summary>Does not retain a debug line that occurs after the first completed resource root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostRootLineDoesNotAffectLaterPositionOnlyResourceAsync()
    {
        var bytes = MakeAliases(GetSdkFixture(), aliasUnshared: false);
        bytes = AddPostRootLineAndPositionOnlyNext(bytes);
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(bytes, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(factory.Writers).IsEqualTo(0);
        _ = dictionary[RealKey];
        _ = dictionary[AliasKey];
        _ = dictionary[LaterKey];
        await Assert.That(factory.RootLines.Count).IsEqualTo(KeyCount);
        await Assert.That(factory.RootLines[0].Line).IsEqualTo(RootLine);
        await Assert.That(factory.RootLines[1].Line).IsEqualTo(RootLine);
        await Assert.That(factory.RootLines[KeyCount - 1].Line).IsEqualTo(RootLine);
        await Assert.That(factory.RootLines[KeyCount - 1].Position).IsEqualTo(LaterPosition);
    }

    /// <summary>Retains the separate supported case of several keys pointing at section end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalEqualOffsetsRemainEmptyWithoutWriterAsync()
    {
        var bytes = GetSdkFixture();
        var method = typeof(DeferrableContentBridgeIntegrationEmptyValuesTests).GetMethod(
            "MakeTrailingEmptyValues",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var terminal = (byte[])method.Invoke(null, [bytes, true, false])!;
        var dictionary = new DictionaryRoot();
        var factory = new RecordingFactory();
        await using (var stream = new MemoryStream(terminal, false))
        {
            Load(dictionary, stream, factory);
        }

        await Assert.That(dictionary[AliasKey]).IsNull();
        await Assert.That(dictionary[LaterKey]).IsNull();
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(((WritableInterfaceParent)dictionary[RealKey]!).Label).IsEqualTo(RealKey);
        await Assert.That(factory.Writers).IsEqualTo(1);
    }

    /// <summary>The bounded RPF reader rejects unsupported decreasing or beyond-end positions.</summary>
    /// <param name="decreasing">Whether to write a decreasing position instead of an out-of-range one.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BoundedReaderRejectsUnsupportedOffsetsAsync(bool decreasing)
    {
        var bytes = MakeAliases(GetSdkFixture(), aliasUnshared: false);
        var section = FindSection(bytes);
        var valueLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset)) - KeysSize;
        if (decreasing)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), KeysSize);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), 0);
        }
        else
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), valueLength + 1);
        }

        var factory = new RecordingFactory();
        await using var stream = new MemoryStream(bytes, false);
        var error = await Assert.That(() => Load(new DictionaryRoot(), stream, factory)).Throws<TargetInvocationException>();
        await Assert.That(error!.InnerException).IsTypeOf<InvalidDataException>();
        await Assert.That(factory.Writers).IsEqualTo(0);
    }

    /// <summary>Checks that the later resource remains unshared and independent.</summary>
    /// <param name="dictionary">The populated dictionary.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckLaterUnshared(DictionaryRoot dictionary)
    {
        var first = (WritableInterfaceParent)dictionary[LaterKey]!;
        var second = (WritableInterfaceParent)dictionary[LaterKey]!;
        await Assert.That(first.Label).IsEqualTo(LaterLabel);
        await Assert.That(second.Label).IsEqualTo(LaterLabel);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    /// <summary>Reads the original authenticated SDK dictionary.</summary>
    /// <returns>The unmodified compiler output.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationEmptyValuesTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != FixtureHash)
        {
            throw new InvalidDataException("The authenticated SDK fixture changed.");
        }

        return bytes;
    }

    /// <summary>Makes two keys alias the first root and points the third at the next root.</summary>
    /// <param name="bytes">The original compiler output.</param>
    /// <param name="aliasUnshared">Whether the alias key disables sharing.</param>
    /// <returns>The synthetic alias document.</returns>
    private static byte[] MakeAliases(byte[] bytes, bool aliasUnshared)
    {
        var section = FindSection(bytes);
        var oldLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset));
        var firstLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset));
        var secondEnd = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset));
        var values = section + FirstValueOffset;
        var end = section + SectionHeaderSize + oldLength;
        var cutStart = values + secondEnd;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset), KeysSize + secondEnd);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SecondKeyOffset), 0);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), firstLength);
        bytes[section + SecondSharedOffset] = aliasUnshared ? (byte)0 : (byte)1;
        bytes[section + SecondSharedSetOffset] = 1;
        var result = new byte[bytes.Length - (end - cutStart)];
        bytes.AsSpan(0, cutStart).CopyTo(result);
        bytes.AsSpan(end).CopyTo(result.AsSpan(cutStart));
        return result;
    }

    /// <summary>Inserts bytes after the first completed root and adjusts the later key position.</summary>
    /// <param name="bytes">The alias document.</param>
    /// <param name="tail">The post-root records.</param>
    /// <returns>The adjusted document.</returns>
    private static byte[] InsertPostRootTail(byte[] bytes, byte[] tail)
    {
        var section = FindSection(bytes);
        var oldLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset));
        var laterOffset = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset));
        var insertion = section + FirstValueOffset + laterOffset;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset), oldLength + tail.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset), laterOffset + tail.Length);
        return ReplaceRange(bytes, insertion, 0, tail);
    }

    /// <summary>Places an ignored full line after the first root and makes the next root position-only.</summary>
    /// <param name="bytes">The alias document.</param>
    /// <returns>The synthetic line-state control.</returns>
    private static byte[] AddPostRootLineAndPositionOnlyNext(byte[] bytes)
    {
        var section = FindSection(bytes);
        var first = section + FirstValueOffset;
        const int firstLineOffset = 5;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(first + firstLineOffset), RootLine);
        var tail = new byte[FullLineSize];
        tail[0] = FullLine;
        BinaryPrimitives.WriteInt32LittleEndian(tail.AsSpan(1), IgnoredLine);
        BinaryPrimitives.WriteInt32LittleEndian(tail.AsSpan(1 + sizeof(int)), LaterPosition);
        bytes = InsertPostRootTail(bytes, tail);
        section = FindSection(bytes);
        var laterOffset = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + ThirdKeyOffset));
        var line = section + FirstValueOffset + laterOffset + sizeof(int);
        if (bytes[line] != FullLine)
        {
            throw new InvalidDataException("The next SDK root line record changed.");
        }

        var position = new byte[PositionRecordSize];
        position[0] = PositionOnly;
        BinaryPrimitives.WriteInt32LittleEndian(position.AsSpan(1), LaterPosition);
        var sectionLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + SectionLengthOffset), sectionLength - FullLineSize + position.Length);
        return ReplaceRange(bytes, line, FullLineSize, position);
    }

    /// <summary>Replaces a bounded byte range with the requested bytes.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <param name="offset">The range start.</param>
    /// <param name="length">The range length.</param>
    /// <param name="replacement">The replacement bytes.</param>
    /// <returns>The adjusted document.</returns>
    private static byte[] ReplaceRange(byte[] bytes, int offset, int length, byte[] replacement)
    {
        var result = new byte[bytes.Length - length + replacement.Length];
        bytes.AsSpan(0, offset).CopyTo(result);
        replacement.CopyTo(result.AsSpan(offset));
        bytes.AsSpan(offset + length).CopyTo(result.AsSpan(offset + replacement.Length));
        return result;
    }

    /// <summary>Finds the unique SDK key-table marker.</summary>
    /// <param name="bytes">The original or synthetic output.</param>
    /// <returns>The section marker offset.</returns>
    private static int FindSection(byte[] bytes)
    {
        var prefix = Convert.FromHexString("2609000000000000000026090100");
        var key = bytes.AsSpan().IndexOf(prefix);
        if (key < SectionHeaderSize || bytes.AsSpan(key + 1).IndexOf(prefix) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK key table changed.");
        }

        return key - SectionHeaderSize;
    }

    /// <summary>Reads the retained compiled-content lease without materializing a value.</summary>
    /// <param name="dictionary">The resource dictionary.</param>
    /// <returns>The current lease.</returns>
    private static object? GetReaderLease(ResourceDictionary dictionary) =>
        typeof(ResourceDictionary).GetField("_compiledContentLease", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dictionary);

    /// <summary>Loads compiled BAML with the supplied writer factory.</summary>
    /// <param name="dictionary">The receiving dictionary.</param>
    /// <param name="stream">The compiled document.</param>
    /// <param name="factory">The deferred writer factory.</param>
    private static void Load(ResourceDictionary dictionary, Stream stream, IXamlObjectWriterFactory factory)
    {
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
    }

    /// <summary>Counts deferred writers and captures root source coordinates.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the writer count.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets root line observations in inflation order.</summary>
        internal List<(int Line, int Position)> RootLines { get; } = [];

        /// <inheritdoc/>
        public XamlObjectWriterSettings GetParentSettings() => new();

        /// <inheritdoc/>
        public XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings)
        {
            Writers++;
            var previous = settings.AfterBeginInitHandler;
            settings.AfterBeginInitHandler = (sender, args) =>
            {
                if (args.Instance is WritableInterfaceParent)
                {
                    RootLines.Add((args.ElementLineNumber, args.ElementLinePosition));
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
