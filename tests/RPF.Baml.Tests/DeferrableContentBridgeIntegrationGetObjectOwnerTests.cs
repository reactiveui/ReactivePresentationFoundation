// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Reflection;

namespace RPF.Baml.Tests;

/// <summary>Retains serialized base ownership through mixed legacy fallback sections.</summary>
[NotInParallel]
public sealed class DeferrableContentBridgeIntegrationGetObjectOwnerTests
{
    /// <summary>The native existing-object flag.</summary>
    private const int RetrievedFlag = 2;

    /// <summary>The native existing-object and type-converter flags.</summary>
    private const int RetrievedConverterFlag = 3;

    /// <summary>The child label serialized by the authenticated fixture.</summary>
    private const string ChildLabel = "child";

    /// <summary>The shared resource key.</summary>
    private const string SharedKey = "shared";

    /// <summary>The neighbor's nonshared resource key.</summary>
    private const string NonsharedKey = "unshared";

    /// <summary>Mutates only the base owner's existing child when the derived type hides its name.</summary>
    /// <param name="flags">The native retrieval flags.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RetrievedFlag)]
    [Arguments(RetrievedConverterFlag)]
    public async Task MixedFallbackUsesSerializedBaseOwnerAsync(int flags)
    {
        const int expectedBaseGets = 4;
        const int expectedConstructions = 15;
        DeferredFixture.HiddenHolder.BaseGets = 0;
        DeferredFixture.HiddenHolder.BaseSets = 0;
        DeferredFixture.HiddenParent.HiddenGets = 0;
        DeferredFixture.HiddenParent.HiddenSets = 0;
        DeferredFixture.HiddenParent.Constructions = 0;
        var dictionary = new DeferredFixture.DictionaryRoot();
        await using (var stream = FixtureStream(flags))
        {
            new BamlComponentLoader().Load(dictionary, stream);
        }

        await Assert.That(DeferredFixture.HiddenParent.Constructions).IsEqualTo(0);
        await Assert.That(DeferredFixture.HiddenHolder.BaseGets).IsEqualTo(0);
        var shared = (DeferredFixture.HiddenParent)dictionary[SharedKey]!;
        await Assert.That(ReferenceEquals(shared, dictionary[SharedKey])).IsTrue();
        var first = (DeferredFixture.HiddenParent)dictionary[NonsharedKey]!;
        var second = (DeferredFixture.HiddenParent)dictionary[NonsharedKey]!;
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(shared.OriginalBaseChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(shared.OriginalBaseChild.OriginalBaseChild!.Label).IsEqualTo("grandchild");
        await Assert.That(first.OriginalBaseChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(second.OriginalBaseChild!.Label).IsEqualTo(ChildLabel);
        await Assert.That(shared.OriginalHiddenChild!.Label).IsNull();
        await Assert.That(first.OriginalHiddenChild!.Label).IsNull();
        await Assert.That(second.OriginalHiddenChild!.Label).IsNull();
        await Assert.That(DeferredFixture.HiddenHolder.BaseGets).IsEqualTo(expectedBaseGets);
        await Assert.That(DeferredFixture.HiddenHolder.BaseSets).IsEqualTo(0);
        await Assert.That(DeferredFixture.HiddenParent.HiddenGets).IsEqualTo(0);
        await Assert.That(DeferredFixture.HiddenParent.HiddenSets).IsEqualTo(0);
        await Assert.That(DeferredFixture.HiddenParent.Constructions).IsEqualTo(expectedConstructions);
    }

    /// <summary>Builds explicitly protocol-mutated bytes with a real serialized declaring-owner type.</summary>
    /// <param name="flags">The native retrieval flags.</param>
    /// <returns>The independently retained mutated fixture.</returns>
    private static MemoryStream FixtureStream(int flags)
    {
        const int firstChildFlag = 956;
        const int flagsOffset = 3;
        const int attributeOwnerOffset = 4;
        const int linePositionLength = 5;
        const int contentPropertyLength = 3;
        const int oldTypeRecordLength = 33;
        var field = typeof(DeferrableContentBridgeIntegrationNestedTests).GetField("Fixture", BindingFlags.NonPublic | BindingFlags.Static)!;
        var bytes = Convert.FromBase64String((string)field.GetRawConstantValue()!);
        bytes[firstChildFlag] = checked((byte)flags);
        bytes[Find(bytes, "030000003622000000") + flagsOffset] = checked((byte)flags);
        bytes[Find(bytes, "03000000361E000000") + flagsOffset] = checked((byte)flags);
        var childAttribute = Find(bytes, "1F0C0100000000054368696C64");
        bytes[childAttribute + attributeOwnerOffset] = 1;
        var neighborLine = Find(bytes, "3637000000070100");
        var sectionHeader = Find(bytes, "25EC000000");
        var sectionSize = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(sectionHeader + 1));
        BinaryPrimitives.WriteInt32LittleEndian(
            bytes.AsSpan(sectionHeader + 1),
            sectionSize - linePositionLength + contentPropertyLength);
        var records = new List<byte>(bytes);

        // ContentProperty is native legacy-supported metadata outside the finite writer cohort.
        records.RemoveRange(neighborLine, linePositionLength);
        records.InsertRange(neighborLine, Convert.FromHexString("2E0000"));
        var typeOffset = Find(bytes, "1D20000000001A");
        records.RemoveRange(typeOffset, oldTypeRecordLength);

        // Preserve assembly ID 0 (Fixture, Version=1.0.0.0), explicitly add owner type ID 1.
        // These are protocol mutations of an authenticated SDK fixture, not natural SDK output.
        var types = new List<byte>(Convert.FromHexString("1D22000000001C"));
        types.AddRange("DeferredFixture.HiddenParent"u8.ToArray());
        types.AddRange(Convert.FromHexString("1D22010000001C"));
        types.AddRange("DeferredFixture.HiddenHolder"u8.ToArray());
        records.InsertRange(typeOffset, types);
        return new(records.ToArray(), false);
    }

    /// <summary>Requires an exact marker in the authenticated SDK bytes.</summary>
    /// <param name="bytes">The original bytes.</param>
    /// <param name="hex">The marker in hexadecimal.</param>
    /// <returns>The marker offset.</returns>
    private static int Find(byte[] bytes, string hex)
    {
        var offset = bytes.AsSpan().IndexOf(Convert.FromHexString(hex));
        return offset >= 0 ? offset : throw new InvalidDataException("The authenticated owner fixture marker changed.");
    }
}
