// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks FIFO ordering when early completion makes another ancestor ready.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// NameFixupGraph.ResolveDependenciesTo enqueues newly resolved tokens at the tail,
/// and GetNextResolvedTokenPendingProcessing dequeues from the head.
/// This is not a native WPF runtime receipt.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A queued sibling completes before an ancestor newly unblocked by the first sibling.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlyReadySiblingCompletesBeforeNewlyReadyAncestor()
    {
        const string targetName = "earlyFifoTarget";
        const int nodesBeforeTarget = 4;
        const int totalNodes = 5;
        var nodes = new List<DependencyNode>();
        var completed = new List<DependencyNode>();
        using var writer = CreateDependencyWriter(new(), nodes, completed);
        try
        {
            WriteEarlyFifoSiblings(writer, targetName);
            await Assert.That(nodes.Count).IsEqualTo(nodesBeforeTarget);
            await Assert.That(completed.Count).IsEqualTo(0);

            var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Probe)));
            WriteGraphWaveNode(writer, targetName, null);
            await AssertEarlyFifoCompletion(nodes, completed);

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(completed.Count).IsEqualTo(totalNodes);
            await Assert.That(completed[nodesBeforeTarget]).IsSameReferenceAs(nodes[0]);
            await Assert.That(nodes[0].EndCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the parent and two siblings that refer to a later target.</summary>
    /// <param name="writer">The writer building the graph.</param>
    /// <param name="targetName">The unresolved target name.</param>
    private static void WriteEarlyFifoSiblings(XamlObjectWriter writer, string targetName)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
        WriteGraphWaveNode(writer, "earlyFifoFirst", targetName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();

        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Trigger)));
        WriteGraphWaveNode(writer, "earlyFifoSecond", targetName);
        writer.WriteEndMember();
    }

    /// <summary>Checks completion order and references before the root closes.</summary>
    /// <param name="nodes">The nodes in creation order.</param>
    /// <param name="completed">The nodes in completion order.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertEarlyFifoCompletion(List<DependencyNode> nodes, List<DependencyNode> completed)
    {
        const int firstSiblingIndex = 2;
        const int secondSiblingIndex = 3;
        const int targetIndex = 4;
        const int totalNodes = 5;

        // The root remains open, so these observations concern the early queue only.
        // Creation order is root, parent, first sibling, second sibling, target.
        await Assert.That(nodes.Count).IsEqualTo(totalNodes);
        await Assert.That(completed.Count).IsEqualTo(targetIndex);
        await Assert.That(completed[0]).IsSameReferenceAs(nodes[targetIndex]);
        await Assert.That(completed[1]).IsSameReferenceAs(nodes[firstSiblingIndex]);
        await Assert.That(completed[firstSiblingIndex]).IsSameReferenceAs(nodes[secondSiblingIndex]);
        await Assert.That(completed[secondSiblingIndex]).IsSameReferenceAs(nodes[1]);
        await Assert.That(nodes[firstSiblingIndex].Value).IsSameReferenceAs(nodes[targetIndex]);
        await Assert.That(nodes[secondSiblingIndex].Value).IsSameReferenceAs(nodes[targetIndex]);
        await Assert.That(nodes[1].Value).IsSameReferenceAs(nodes[firstSiblingIndex]);
        await Assert.That(nodes[0].EndCalls).IsEqualTo(0);
        for (var index = 1; index < nodes.Count; index++)
        {
            await Assert.That(nodes[index].EndCalls).IsEqualTo(1);
        }
    }
}
