// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks dependency completion waves against pinned WPF source.</summary>
/// <remarks>WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d
/// NameFixupGraph.ResolveDependenciesTo queues dependents when an object finishes.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Resolving a leaf completes every ready dependent before returning to the caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedDependencyChainCompletesInSingleResolutionWave()
    {
        const int expectedNodes = 4;
        const int expectedCompletedNodes = 3;
        var nodes = new List<DependencyNode>();
        var completed = new List<DependencyNode>();
        using var writer = CreateDependencyWriter(new(), nodes, completed);
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            WriteGraphWaveNode(writer, "graphWaveA", "graphWaveB");
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Trigger)));
            WriteGraphWaveNode(writer, "graphWaveB", "graphWaveC");
            writer.WriteEndMember();
            await Assert.That(completed.Count).IsEqualTo(0);

            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Probe)));
            WriteGraphWaveNode(writer, "graphWaveC", null);
            await Assert.That(nodes.Count).IsEqualTo(expectedNodes);
            await Assert.That(nodes[1].Value).IsSameReferenceAs(nodes[2]);
            await Assert.That(nodes[2].Value).IsSameReferenceAs(nodes[3]);
            await Assert.That(nodes[1].EndCalls).IsEqualTo(1);
            await Assert.That(nodes[2].EndCalls).IsEqualTo(1);
            await Assert.That(nodes[0].EndCalls).IsEqualTo(0);
            await Assert.That(completed.Count).IsEqualTo(expectedCompletedNodes);
            await Assert.That(completed[0]).IsSameReferenceAs(nodes[3]);
            await Assert.That(completed[1]).IsSameReferenceAs(nodes[2]);
            await Assert.That(completed[2]).IsSameReferenceAs(nodes[1]);

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(nodes[0].EndCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes a named node with an optional direct dependency.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="name">The node registration.</param>
    /// <param name="reference">The referenced registration, or null.</param>
    private static void WriteGraphWaveNode(XamlObjectWriter writer, string name, string? reference)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(name);
        writer.WriteEndMember();
        if (reference is not null)
        {
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            WriteCollectionReference(writer, reference);
            writer.WriteEndMember();
        }

        writer.WriteEndObject();
    }
}
