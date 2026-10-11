// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks unresolved direct-reference diagnostics against pinned WPF source.</summary>
/// <remarks>
/// ThrowUnresolvedRefs in validation/COHORTS.md (cohort XamlMarkupReceiverParityV1172); license: third-party/dotnet-wpf/LICENSE.TXT
/// appends both location suffixes for a token with a nonzero column, and constructs the final
/// exception without coordinates. Resource text comes from
/// validation/COHORTS.md (cohort XamlServicesParity); license: third-party/dotnet-wpf/LICENSE.TXT.
/// Expectations derive from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d;
/// this source-derived check is not a native runtime receipt.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The first unresolved reference's source line.</summary>
    private const int FirstUnresolvedLine = 11;

    /// <summary>The first unresolved reference's source column.</summary>
    private const int FirstUnresolvedColumn = 3;

    /// <summary>The second unresolved reference's source line.</summary>
    private const int SecondUnresolvedLine = 22;

    /// <summary>The closing root's source line, distinct from both tokens.</summary>
    private const int UnresolvedRootLine = 99;

    /// <summary>The closing root's source column, distinct from both tokens.</summary>
    private const int UnresolvedRootColumn = 9;

    /// <summary>Unresolved references report each token's saved location without root coordinates.</summary>
    /// <param name="retrieved">Whether the collection is retrieved from its containing root.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnresolvedCollectionReferencesPreserveIndividualDiagnosticLocations(bool retrieved)
    {
        var holder = new CollectionFixupRoot();
        using var writer = CreateCollectionWriter(holder, new(), retrieved);
        try
        {
            StartCollectionItems(writer, retrieved);
            writer.SetLineInfo(FirstUnresolvedLine, FirstUnresolvedColumn);
            WriteCollectionReference(writer, RequestedName);
            writer.SetLineInfo(SecondUnresolvedLine, 0);
            WriteCollectionReference(writer, SecondCollectionName);
            writer.WriteEndMember();
            writer.SetLineInfo(UnresolvedRootLine, UnresolvedRootColumn);

            var error = await Assert.That(() => CompleteCollectionRoot(writer, retrieved))
                .Throws<XamlObjectWriterException>();

            // WPF falls through from the column suffix to the line-only suffix.
            var expected = $"Unresolved reference '{RequestedName}'.'' Line number '{FirstUnresolvedLine}' and line position '{FirstUnresolvedColumn}'.'' Line number '{FirstUnresolvedLine}'."
                + Environment.NewLine
                + $"Unresolved reference '{SecondCollectionName}'.'' Line number '{SecondUnresolvedLine}'.";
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
}
