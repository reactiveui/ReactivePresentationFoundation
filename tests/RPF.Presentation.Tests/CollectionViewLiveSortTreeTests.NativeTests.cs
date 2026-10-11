// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Checks native sorting order and dense restoration receipts.</summary>
public sealed partial class CollectionViewLiveSortTreeTests
{
    /// <summary>Initial native sorting retains the block history that controls equal-key destinations.</summary>
    /// <param name="equalCount">The equal-key occurrence population.</param>
    /// <param name="expectedTarget">The native post-removal move destination.</param>
    /// <param name="expectedBlocks">The native block populations immediately after sorting.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(100, 60, "64,38")]
    [Arguments(350, 41, "44,42,43,43,64,20,64,32")]
    public async Task InitialSortPreservesNativeEqualKeyBlockHistory(int equalCount, int expectedTarget, string expectedBlocks)
    {
        const int IntermediateKey = 2;
        var tree = new Tree();
        Row changed = new(1);
        var handle = tree.Append(changed);
        _ = tree.Append(new(IntermediateKey));
        for (var index = 0; index < equalCount; index++)
        {
            _ = tree.Append(new(MutationKinds));
        }

        tree.Sort();
        tree.Validate();
        await Assert.That(string.Join(",", tree.BlockSizes())).IsEqualTo(expectedBlocks);
        changed.Key = MutationKinds;
        tree.SetDirty(handle, true);
        var position = tree.FindPosition(handle);
        await Assert.That(position).IsEqualTo((0, expectedTarget + 1));
        tree.Move(position.OldIndex, expectedTarget);
        tree.SetDirty(handle, false);
        tree.Validate();
        await Assert.That(tree.IndexOf(handle)).IsEqualTo(expectedTarget);
    }

    /// <summary>All live371 threshold cohorts reproduce the retained ordered moves and final occurrence order.</summary>
    /// <remarks>Expected hashes derive from the net11 live371 native receipt of the decorations215 cohort.</remarks>
    /// <param name="count">The accepted occurrence population.</param>
    /// <param name="dirtyCount">The changed occurrence population.</param>
    /// <param name="reverse">Whether dirty notifications arrive in reverse source order.</param>
    /// <param name="ties">Whether all updated sort keys are equal.</param>
    /// <param name="expectedDigest">SHA-256 of native events, newline, final order and newline.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(100, 79, false, true, "AA309B0E4F96D3F54727BF04EC7AC28E04CEFE1A38E4B1716D2B6D76883E9278")]
    [Arguments(100, 79, true, true, "48B0F885E268DB07AB54D6BC0406B8009E7C531F8F7074C3580A49E0EFA7AA7D")]
    [Arguments(100, 79, false, false, "18C882EED70CFDA3B04B7EB5F352EFD15A9C81D64880FDB77448ABF273F03D7A")]
    [Arguments(100, 79, true, false, "185AE7E4B765EBECA27549DC5CD52566FEF37B9037E5C47CAD395CCEAC6852ED")]
    [Arguments(100, 80, false, true, "17AABDE5DBBEC59C7063AD080E2A954D407394A2A0ECA758E461FC8519196464")]
    [Arguments(100, 80, true, true, "25A4C88726666F88F60020685D5BD1DA420E55418B9D4598A7EF45C6D6A7F473")]
    [Arguments(100, 80, false, false, "F7BD81FAC3467663D923FF3B83AF8F5762C66199E6AE0B26BE06B5D235B93574")]
    [Arguments(100, 80, true, false, "D237964091ED4818F0361352A4BCBF152AB1D32F338DA1E9E75656A83958972C")]
    [Arguments(100, 81, false, true, "3286F5C2A6650279A517C9FAABC13056C1B5967CC3B4A2DD9B1804CC2D17834C")]
    [Arguments(100, 81, true, true, "3286F5C2A6650279A517C9FAABC13056C1B5967CC3B4A2DD9B1804CC2D17834C")]
    [Arguments(100, 81, false, false, "E181BA93E8C8D4809A73A568E3DF38AD0C14536328257B2015B9C0F046A28DE1")]
    [Arguments(100, 81, true, false, "E181BA93E8C8D4809A73A568E3DF38AD0C14536328257B2015B9C0F046A28DE1")]
    [Arguments(99, 80, false, true, "61BB715B570771C7DF7E3B3CDB99C10899E44432114AEBC44CCF7C05FD9DCBC5")]
    [Arguments(99, 80, true, true, "61BB715B570771C7DF7E3B3CDB99C10899E44432114AEBC44CCF7C05FD9DCBC5")]
    [Arguments(99, 80, false, false, "B998A16A844C086890A6BF3EE5E6582B19EA3F5D1567688F0B051C6935F6177D")]
    [Arguments(99, 80, true, false, "B998A16A844C086890A6BF3EE5E6582B19EA3F5D1567688F0B051C6935F6177D")]
    public async Task NativeDensityBoundaryReceiptsMatch(int count, int dirtyCount, bool reverse, bool ties, string expectedDigest)
    {
        const double DenseThreshold = 0.8;
        var tree = new Tree();
        var rows = CreateRows(count);
        var handles = AppendRows(tree, rows);
        tree.Sort();
        for (var index = 0; index < dirtyCount; index++)
        {
            rows[index].Key = ties ? UpperKey : UpperKey + dirtyCount - 1 - index;
            tree.SetDirty(handles[index], true);
        }

        var moves = dirtyCount / (count + 1D) >= DenseThreshold
            ? tree.RestoreDense()
            : RestoreSparse(tree, handles, dirtyCount, reverse);
        var order = new List<string>(count);
        for (var index = 0; index < count; index++)
        {
            order.Add($"r{tree.Identity(tree.At(index)) - 1:D3}");
        }

        var body = $"{string.Join("|", moves)}\n{string.Join(",", order)}\n";
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        await Assert.That(digest).IsEqualTo(expectedDigest);
        tree.Validate();
    }

    /// <summary>Repeated native sorts preserve all occurrence handles at quicksort and block boundaries.</summary>
    /// <param name="count">The occurrence population.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(14)]
    [Arguments(15)]
    [Arguments(16)]
    [Arguments(63)]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(100)]
    [Arguments(350)]
    [Arguments(1000)]
    public async Task RepeatedSortPreservesOccurrenceOwnership(int count)
    {
        const int SortPasses = 12;
        const int KeyRange = 7;
        var tree = new Tree();
        var rows = CreateRows(count);
        var handles = AppendRows(tree, rows);
        var generator = new SequenceGenerator(RandomSeed);
        for (var pass = 0; pass < SortPasses; pass++)
        {
            foreach (var row in rows)
            {
                row.Key = generator.Next(KeyRange);
            }

            tree.Sort();
            tree.Validate();
            for (var index = 1; index < count; index++)
            {
                await Assert.That(tree.RowAt(index - 1).Key <= tree.RowAt(index).Key).IsTrue();
            }

            foreach (var handle in handles)
            {
                var index = tree.IndexOf(handle);
                await Assert.That(index >= 0 && index < count).IsTrue();
                await Assert.That(ReferenceEquals(tree.At(index), handle)).IsTrue();
            }
        }
    }

    /// <summary>Restores one sparse batch in notification order, translating insertion boundaries after removal.</summary>
    /// <param name="tree">The order component.</param>
    /// <param name="handles">The source occurrence handles.</param>
    /// <param name="dirtyCount">The changed occurrence population.</param>
    /// <param name="reverse">Whether to process reverse notification order.</param>
    /// <returns>The ordered move descriptions.</returns>
    private static List<string> RestoreSparse(Tree tree, List<object> handles, int dirtyCount, bool reverse)
    {
        var moves = new List<string>();
        for (var turn = 0; turn < dirtyCount; turn++)
        {
            var index = reverse ? dirtyCount - 1 - turn : turn;
            var position = tree.FindPosition(handles[index]);
            var destination = position.Boundary > position.OldIndex ? position.Boundary - 1 : position.Boundary;
            if (destination != position.OldIndex)
            {
                tree.Move(position.OldIndex, destination);
                moves.Add($"Move:{position.OldIndex}>{destination}:r{index:D3}");
            }

            tree.SetDirty(handles[index], false);
        }

        return moves;
    }
}
