// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived name bucket ordering of remaining direct fixups.</summary>
/// <remarks>
/// WPF NameFixupGraph.GetRemainingSimpleFixups enumerates the name dictionary before each
/// bucket's tokens, preserving token insertion order within each name. Expectations derive
/// from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// These checks are source-derived and are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The repeated first name's later source line.</summary>
    private const int RepeatedFirstNameLine = 33;

    /// <summary>The repeated second name's later source line.</summary>
    private const int RepeatedSecondNameLine = 44;

    /// <summary>Unresolved diagnostics enumerate name buckets before interleaved token chronology.</summary>
    /// <param name="retrieved">Whether items populate a retrieved read-only collection.</param>
    /// <param name="repeatSecond">Whether both name buckets contain repeated references.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task UnresolvedCollectionReferencesFollowNameBucketOrder(bool retrieved, bool repeatSecond)
    {
        var holder = new CollectionFixupRoot();
        using var writer = CreateCollectionWriter(holder, new(), retrieved);
        try
        {
            StartCollectionItems(writer, retrieved);
            writer.SetLineInfo(FirstUnresolvedLine, 0);
            WriteCollectionReference(writer, RequestedName);
            writer.SetLineInfo(SecondUnresolvedLine, 0);
            WriteCollectionReference(writer, SecondCollectionName);
            writer.SetLineInfo(RepeatedFirstNameLine, 0);
            WriteCollectionReference(writer, RequestedName);
            if (repeatSecond)
            {
                writer.SetLineInfo(RepeatedSecondNameLine, 0);
                WriteCollectionReference(writer, SecondCollectionName);
            }

            writer.WriteEndMember();
            writer.SetLineInfo(UnresolvedRootLine, UnresolvedRootColumn);
            var error = await Assert.That(() => CompleteCollectionRoot(writer, retrieved))
                .Throws<XamlObjectWriterException>();

            var expected = NameBucketDiagnostic(RequestedName, FirstUnresolvedLine)
                + Environment.NewLine
                + NameBucketDiagnostic(RequestedName, RepeatedFirstNameLine)
                + Environment.NewLine
                + NameBucketDiagnostic(SecondCollectionName, SecondUnresolvedLine);
            if (repeatSecond)
            {
                expected += Environment.NewLine
                    + NameBucketDiagnostic(SecondCollectionName, RepeatedSecondNameLine);
            }

            await Assert.That(error!.Message).IsEqualTo(expected);
            await Assert.That(error.LineNumber).IsEqualTo(0);
            await Assert.That(error.LinePosition).IsEqualTo(0);
            await Assert.That(holder.Items.Count).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Formats an unresolved name diagnostic with its source line.</summary>
    /// <param name="name">The unresolved name.</param>
    /// <param name="line">The source line of the reference.</param>
    /// <returns>The formatted diagnostic.</returns>
    private static string NameBucketDiagnostic(string name, int line) =>
        $"Unresolved reference '{name}'.'' Line number '{line}'.";
}
