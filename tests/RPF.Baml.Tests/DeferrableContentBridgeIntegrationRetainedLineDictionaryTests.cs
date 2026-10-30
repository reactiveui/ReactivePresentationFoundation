// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xaml;

namespace RPF.Baml.Tests;

/// <summary>Checks retained BAML lines during lazy resource inflation.</summary>
/// <remarks>Injected SDK line records exercise behavior derived from pinned WPF source, not native runtime receipts.</remarks>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationRetainedLineDictionaryTests
{
    /// <summary>The authenticated original compiler output.</summary>
    private const string FixtureHash = "03571d1a949b0ac7ebd5fa5210c62a35cdce7de796f8985682a911d168faf9b4";

    /// <summary>The first resource's source line.</summary>
    private const int FirstLine = 41;

    /// <summary>The first resource's starting position.</summary>
    private const int FirstPosition = 13;

    /// <summary>The last source position in the first resource.</summary>
    private const int LastPosition = 9;

    /// <summary>The position-only update in the second resource.</summary>
    private const int NextPosition = 5;

    /// <summary>The size of the removed second integer.</summary>
    private const int RemovedBytes = 4;

    /// <summary>The number of distinct resource inflations in each test.</summary>
    private const int InflationCount = 2;

    /// <summary>The line field offset within the first resource marker.</summary>
    private const int FirstLineFieldOffset = 5;

    /// <summary>The position field offset within the first resource marker.</summary>
    private const int FirstPositionFieldOffset = 9;

    /// <summary>The second resource line-record offset within the boundary marker.</summary>
    private const int SecondLineRecordOffset = 10;

    /// <summary>The serialized position-only record identifier.</summary>
    private const byte PositionOnlyRecord = 54;

    /// <summary>The size of a position-only record including its identifier.</summary>
    private const int PositionRecordSize = 5;

    /// <summary>The size of a full line record including its identifier.</summary>
    private const int FullLineRecordSize = 9;

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The nonshared resource key.</summary>
    private const string UnsharedKey = "unshared";

    /// <summary>Lazy resource line state follows lookup order, including after object replay fails.</summary>
    /// <param name="failFirst">Whether the first resource's setter fails during replay.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EarlierInflationSeedsLaterPositionOnlyResourceAsync(bool failFirst)
    {
        var factory = new RecordingFactory();
        var fixture = GetSdkFixture();
        await Assert.That(Convert.ToHexStringLower(SHA256.HashData(fixture))).IsEqualTo(FixtureHash);
        var dictionary = Load(RewriteLines(fixture), factory);
        await Assert.That(factory.Writers).IsEqualTo(0);
        DeferredFixture.WritableListNode.ThrowLabelSetter = failFirst;
        try
        {
            if (failFirst)
            {
                var exception = await Assert.That(() => dictionary[SharedKey]).Throws<System.Windows.Markup.XamlParseException>();
                await Assert.That(exception!.InnerException).IsTypeOf<InvalidOperationException>();
            }
            else
            {
                await Assert.That(dictionary[SharedKey]).IsTypeOf<DeferredFixture.WritableInterfaceParent>();
            }

            DeferredFixture.WritableListNode.ThrowLabelSetter = false;
            await Assert.That(dictionary[UnsharedKey]).IsTypeOf<DeferredFixture.WritableInterfaceParent>();
            await Assert.That(factory.Writers).IsEqualTo(InflationCount);
            await Assert.That(factory.RootLines.Count).IsEqualTo(InflationCount);
            await Assert.That(factory.RootLines[0]).IsEqualTo((FirstLine, FirstPosition));
            await Assert.That(factory.RootLines[1]).IsEqualTo((FirstLine, NextPosition));
        }
        finally
        {
            DeferredFixture.WritableListNode.ThrowLabelSetter = false;
        }
    }

    /// <summary>Inflating the second serialized resource first does not inherit a line from preflight.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReverseLookupDoesNotSeedFromSerializedFirstResourceAsync()
    {
        var factory = new RecordingFactory();
        var dictionary = Load(RewriteLines(GetSdkFixture()), factory);
        await Assert.That(factory.Writers).IsEqualTo(0);
        await Assert.That(dictionary[UnsharedKey]).IsTypeOf<DeferredFixture.WritableInterfaceParent>();
        await Assert.That(dictionary[SharedKey]).IsTypeOf<DeferredFixture.WritableInterfaceParent>();
        await Assert.That(factory.RootLines.Count).IsEqualTo(InflationCount);
        await Assert.That(factory.RootLines[0]).IsEqualTo((0, 0));
        await Assert.That(factory.RootLines[1]).IsEqualTo((FirstLine, FirstPosition));
    }

    /// <summary>Loads the SDK fixture through the deferred writer factory.</summary>
    /// <param name="bytes">The modified compiled dictionary.</param>
    /// <param name="factory">The recording writer factory.</param>
    /// <returns>The lazy dictionary.</returns>
    private static DeferredFixture.DictionaryRoot Load(byte[] bytes, RecordingFactory factory)
    {
        var dictionary = new DeferredFixture.DictionaryRoot();
        var type = typeof(BamlComponentLoader).Assembly.GetType("RPF.Baml.BamlDocumentReader", true)!;
        using var stream = new MemoryStream(bytes, false);
        using var binary = new BinaryReader(stream, Encoding.UTF8, true);
        var document = Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [dictionary, binary], null)!;
        type.GetProperty("DeferredObjectWriterFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(document, factory);
        _ = type.GetMethod("Populate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(document, null);
        return dictionary;
    }

    /// <summary>Obtains the unmodified SDK-compiled dictionary.</summary>
    /// <returns>The original BAML bytes.</returns>
    private static byte[] GetSdkFixture()
    {
        var field = typeof(DeferrableContentBridgeIntegrationWritableListInterfaceTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        return Convert.FromBase64String((string)field.GetRawConstantValue()!);
    }

    /// <summary>Changes the first resource's coordinates and makes the second start with a position-only record.</summary>
    /// <param name="bytes">The authenticated compiler output.</param>
    /// <returns>The modified BAML with the deferred section length adjusted.</returns>
    private static byte[] RewriteLines(byte[] bytes)
    {
        var sectionMarker = Convert.FromHexString("259A0000002609000000000000000026090100430000000001");
        var firstMarker = Convert.FromHexString("030000003502000000020000000700003630000000030100003658000000");
        var boundaryMarker = Convert.FromHexString("36F90000000403000000350300000002000000");
        var section = UniqueOffset(bytes, sectionMarker);
        var first = UniqueOffset(bytes, firstMarker);
        var boundary = UniqueOffset(bytes, boundaryMarker);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(first + FirstLineFieldOffset), FirstLine);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(first + FirstPositionFieldOffset), FirstPosition);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(boundary + 1), LastPosition);
        var secondLineRecord = boundary + SecondLineRecordOffset;
        bytes[secondLineRecord] = PositionOnlyRecord;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(secondLineRecord + 1), NextPosition);
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(section + 1));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(section + 1), length - RemovedBytes);
        var result = new byte[bytes.Length - RemovedBytes];
        bytes.AsSpan(0, secondLineRecord + PositionRecordSize).CopyTo(result);
        bytes.AsSpan(secondLineRecord + FullLineRecordSize).CopyTo(result.AsSpan(secondLineRecord + PositionRecordSize));
        return result;
    }

    /// <summary>Finds one authenticated record marker.</summary>
    /// <param name="bytes">The fixture bytes.</param>
    /// <param name="marker">The record marker.</param>
    /// <returns>The unique marker offset.</returns>
    private static int UniqueOffset(byte[] bytes, byte[] marker)
    {
        var offset = bytes.AsSpan().IndexOf(marker);
        if (offset < 0 || bytes.AsSpan(offset + 1).IndexOf(marker) >= 0)
        {
            throw new InvalidDataException("The authenticated SDK line-record marker changed.");
        }

        return offset;
    }

    /// <summary>Records source coordinates reported at each deferred root's initialization.</summary>
    private sealed class RecordingFactory : IXamlObjectWriterFactory
    {
        /// <summary>Gets the number of deferred writer requests.</summary>
        internal int Writers { get; private set; }

        /// <summary>Gets the root line observations in inflation order.</summary>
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
                if (args.Instance is DeferredFixture.WritableInterfaceParent)
                {
                    RootLines.Add((args.ElementLineNumber, args.ElementLinePosition));
                }

                previous?.Invoke(sender, args);
            };
            return new(System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
        }
    }
}
