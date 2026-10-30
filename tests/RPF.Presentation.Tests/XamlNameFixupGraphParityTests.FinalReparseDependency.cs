// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks dependencies introduced by final markup-extension reparses.</summary>
/// <remarks>Pinned WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// XamlObjectWriter.cs lines 2342-2359: final reparses add an end-of-parse dependency
/// from the returned instance to the assignment target before pending EndInit calls.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The root held open while both children are written.</summary>
    private const string FinalDependencyRootName = "finalDependencyRoot";

    /// <summary>The child returned by the final reparse.</summary>
    private const string FinalDependencyChildName = "finalDependencyChild";

    /// <summary>The initial evaluation and final reparse.</summary>
    private const int FinalDependencyExpectedCalls = 2;

    /// <summary>The named child's position in begin-initialization order.</summary>
    private const int FinalDependencyChildIndex = 2;

    /// <summary>A final reparse result initializes before its assignment owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FinalReparseResultInitializesBeforeItsAssignmentTarget()
    {
        var root = new DependencyNode();
        var state = new FinalDependencyState();
        var nodes = new List<DependencyNode>();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode node)
                {
                    return;
                }

                nodes.Add(node);
            },
        });
        try
        {
            WriteFinalDependencyGraph(writer, state);

            var first = nodes[1];
            var second = nodes[FinalDependencyChildIndex];
            var secondInitializedAtFirstEnd = false;
            first.OnEnd = () => secondInitializedAtFirstEnd = second.EndCalls == 1;
            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(first.EndCalls).IsEqualTo(0);
            await Assert.That(second.EndCalls).IsEqualTo(0);

            writer.WriteEndObject();

            await Assert.That(state.Calls).IsEqualTo(FinalDependencyExpectedCalls);
            await Assert.That(state.FinalTokensAvailable).IsFalse();
            await Assert.That(state.InitialResult).IsNull();
            await Assert.That(state.FinalResult).IsSameReferenceAs(second);
            await Assert.That(first.Value).IsSameReferenceAs(second);
            await Assert.That(second.Value).IsSameReferenceAs(root);
            await Assert.That(secondInitializedAtFirstEnd).IsTrue();
            await Assert.That(first.EndCalls).IsEqualTo(1);
            await Assert.That(second.EndCalls).IsEqualTo(1);
            await Assert.That(root.EndCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the pending final-reparse dependency graph.</summary>
    /// <param name="writer">The writer receiving the graph.</param>
    /// <param name="state">The extension evaluation observations.</param>
    private static void WriteFinalDependencyGraph(XamlObjectWriter writer, FinalDependencyState state)
    {
        var nodeType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(FinalDependencyExtension));
        writer.WriteStartObject(nodeType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(FinalDependencyRootName);
        writer.WriteEndMember();
        writer.WriteStartMember(nodeType.GetMember(nameof(DependencyNode.Value)));
        writer.WriteStartObject(nodeType);
        writer.WriteStartMember(nodeType.GetMember(nameof(DependencyNode.Value)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(FinalDependencyExtension.State)));
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteStartMember(nodeType.GetMember(nameof(DependencyNode.Probe)));
        writer.WriteStartObject(nodeType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(FinalDependencyChildName);
        writer.WriteEndMember();
        writer.WriteStartMember(nodeType.GetMember(nameof(DependencyNode.Value)));
        WriteCollectionReference(writer, FinalDependencyRootName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Stores observations of initial and final resolution.</summary>
    public sealed class FinalDependencyState
    {
        /// <summary>Gets or sets the number of extension evaluations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets whether the final evaluation can request tokens.</summary>
        public bool FinalTokensAvailable { get; set; } = true;

        /// <summary>Gets or sets the first lookup result.</summary>
        public object? InitialResult { get; set; }

        /// <summary>Gets or sets the final lookup result.</summary>
        public object? FinalResult { get; set; }
    }

    /// <summary>Defers a forward lookup until the final reparse.</summary>
    public sealed class FinalDependencyExtension : MarkupExtension
    {
        /// <summary>Gets or sets this writer's observations.</summary>
        public FinalDependencyState? State { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            var state = State!;
            state.Calls++;
            var resolved = resolver.Resolve(FinalDependencyChildName);
            if (state.Calls == 1)
            {
                state.InitialResult = resolved;
                return resolver.GetFixupToken([FinalDependencyChildName], false);
            }

            state.FinalTokensAvailable = resolver.IsFixupTokenAvailable;
            state.FinalResult = resolved;
            return resolved!;
        }
    }
}
