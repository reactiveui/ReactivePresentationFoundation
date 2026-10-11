// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the final ordinary cross-reference edges introduced by direct fixups.</summary>
/// <remarks>WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d adds end-of-parse
/// dependencies for referenced incomplete objects, then visits their dependencies deepest first.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A sibling referencing the root completes before a sibling referencing it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinalCrossReferenceCycleInitializesReferencedSiblingFirst()
    {
        const int expectedNodes = 3;
        var nodes = new List<DependencyNode>();
        var completed = new List<DependencyNode>();
        var firstReferencedEndCalls = -1;
        var secondReferencedEndCalls = -1;
        using var writer = CreateDependencyWriter(new(), nodes, completed);
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartObject(type);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue("graphCycleRoot");
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            WriteGraphWaveNode(writer, "graphCycleFirst", "graphCycleSecond");
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Trigger)));
            WriteGraphWaveNode(writer, "graphCycleSecond", "graphCycleRoot");
            writer.WriteEndMember();
            await Assert.That(nodes.Count).IsEqualTo(expectedNodes);
            await Assert.That(completed.Count).IsEqualTo(0);

            nodes[1].OnEnd = () => firstReferencedEndCalls = ((DependencyNode)nodes[1].Value!).EndCalls;
            nodes[2].OnEnd = () => secondReferencedEndCalls = ((DependencyNode)nodes[2].Value!).EndCalls;
            writer.WriteEndObject();

            await Assert.That(nodes[1].Value).IsSameReferenceAs(nodes[2]);
            await Assert.That(nodes[2].Value).IsSameReferenceAs(nodes[0]);
            await Assert.That(firstReferencedEndCalls).IsEqualTo(1);
            await Assert.That(secondReferencedEndCalls).IsEqualTo(0);
            await Assert.That(completed.Count).IsEqualTo(expectedNodes);
            await Assert.That(completed[0]).IsSameReferenceAs(nodes[2]);
            await Assert.That(completed[1]).IsSameReferenceAs(nodes[1]);
            await Assert.That(completed[2]).IsSameReferenceAs(nodes[0]);
            foreach (var node in nodes)
            {
                await Assert.That(node.EndCalls).IsEqualTo(1);
            }
        }
        finally
        {
            writer.Clear();
        }
    }
}
