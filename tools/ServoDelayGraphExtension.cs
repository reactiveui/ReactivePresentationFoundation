// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Installs cached delay reader and writer ordering through guarded graph edits.</summary>
internal static class ServoDelayGraphExtension
{
    /// <summary>The graph implementation path.</summary>
    private const string GraphPath = "components/media/audio/graph.rs";

    /// <summary>Gets owned modules paired with external installation paths.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/media/audio/rpf_audio_delay_graph.rs", "engine-audio-delay-graph.rs"),
    ];

    /// <summary>Gets source paths requiring a composed reversible edit.</summary>
    internal static string[] TextPaths => [GraphPath];

    /// <summary>Applies the graph integration to the composed source snapshot.</summary>
    /// <param name="relativePath">The external checkout path.</param>
    /// <param name="text">The source snapshot after other audio extensions.</param>
    /// <returns>The source with cyclic delays split into readers and writers.</returns>
    internal static string Transform(string relativePath, string text)
    {
        if (relativePath.Replace('\\', '/') != GraphPath)
        {
            return text;
        }

        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        text = ReplaceOnce(text, "use petgraph::visit::{DfsPostOrder, EdgeRef, Reversed};", "use petgraph::visit::EdgeRef;");
        text = ReplaceOnce(text, "pub struct AudioGraph {", """
            #[path = "rpf_audio_delay_graph.rs"]
            mod rpf_audio_delay_graph;
            use self::rpf_audio_delay_graph::{DelayGraphPhase, DelayGraphPlan};

            pub struct AudioGraph {
                delay_graph_plan: Option<DelayGraphPlan>,
            """);
        text = ReplaceOnce(text, "        AudioGraph {\n            graph,", "        AudioGraph {\n            delay_graph_plan: None,\n            graph,");
        text = InvalidateTopologyChanges(text);
        return TransformProcessing(text);
    }

    /// <summary>Invalidates the per-context plan when graph topology changes.</summary>
    /// <param name="text">The normalized graph source.</param>
    /// <returns>The graph source with plan invalidation.</returns>
    private static string InvalidateTopologyChanges(string text)
    {
        string[] anchors =
        [
            "    pub(crate) fn add_node(&mut self, node: Box<dyn AudioNodeEngine>) -> NodeId {",
            "    pub fn add_edge(&mut self, out: PortId<OutputPort>, inp: PortId<InputPort>) {",
            "    pub fn disconnect_all_from(&mut self, node: NodeId) {",
            "    pub fn disconnect_output(&mut self, out: PortId<OutputPort>) {",
            "    pub fn disconnect_between(&mut self, from: NodeId, to: NodeId) {",
            "    pub fn disconnect_output_between(&mut self, out: PortId<OutputPort>, to: NodeId) {",
            "    pub fn disconnect_to(&mut self, node: NodeId, inp: PortId<InputPort>) {",
            "    pub fn disconnect_output_between_to(\n        &mut self,\n        out: PortId<OutputPort>,\n        inp: PortId<InputPort>,\n    ) {",
            "    pub fn add_extra_dest(&mut self, dest: NodeId) {",
        ];
        foreach (var anchor in anchors)
        {
            text = ReplaceOnce(text, anchor, $"{anchor}\n        self.delay_graph_plan = None;");
        }

        return text;
    }

    /// <summary>Replaces traversal with the cached split schedule.</summary>
    /// <param name="text">The normalized graph source.</param>
    /// <returns>The graph source with phase-specific cache consumption.</returns>
    private static string TransformSchedule(string text)
    {
        text = ReplaceOnce(
            text,
            "        let cycle_nodes = self.detect_nodes_in_cycles();",
            """
                    if self.delay_graph_plan.is_none() {
                        self.delay_graph_plan = Some(self.build_delay_graph_plan());
                    }
                    let plan = self.delay_graph_plan.as_ref().expect("Graph plan was built");
                    let cycle_nodes = &plan.muted;
            """);
        text = ReplaceOnce(
            text,
            """
                    // DFS post order: Children are processed before their parent,
                    // which is exactly what we need since the parent depends on the
                    // children's output
                    //
                    // This will only visit each node once
                    let reversed = Reversed(&self.graph);
            """, "        // The cached schedule visits each node, and each cyclic delay phase, once.");
        text = ReplaceOnce(
            text,
            """
                    let mut visit = DfsPostOrder::empty(reversed);

                    for dest in &self.dests {
                        visit.move_to(dest.0);

                        while let Some(ix) = visit.next(reversed) {
            """, """
                    for step in &plan.steps {
                        let ix = step.index;
            """);
        return text;
    }

    /// <summary>Retains input mixing and fan-out with phase-specific cache consumption.</summary>
    /// <param name="text">The normalized graph source.</param>
    /// <returns>The source using the cached schedule and delay phases.</returns>
    private static string TransformProcessing(string text)
    {
        text = TransformSchedule(text);
        text = ReplaceOnce(
            text,
            """
                                for connection in &edge.connections {
                                    let mut block = connection
            """, """
                                for connection in &edge.connections {
                                    if !step.phase.accepts(connection.input_idx) {
                                        continue;
                                    }
                                    let mut block = connection
            """);
        text = ReplaceOnce(
            text,
            "                let mut out = curr.process(chunk, info);",
            """
                            let mut out = match step.phase {
                                DelayGraphPhase::Process => curr.process(chunk, info),
                                DelayGraphPhase::Read => curr.delay_cycle_read(info),
                                DelayGraphPhase::Write => {
                                    curr.delay_cycle_write(chunk, info);
                                    continue;
                                },
                            };
            """);
        text = ReplaceOnce(
            text,
            "            }\n        }\n        // The destination node stores its output on itself, extract it.",
            "        }\n        // The destination node stores its output on itself, extract it.");
        return ReplaceOnce(
            text,
            """
                /// TODO: Implement steps 4.2.4–4.2.6 for cyclic `DelayNode`s by replacing
                /// each with a `DelayWriter` and `DelayReader`.
            """, """
                /// The owned delay graph planner uses this original cycle membership to
                /// split Delay readers and writers, then detects and mutes remaining cycles.
            """);
    }

    /// <summary>Requires one exact pinned anchor before applying an edit.</summary>
    /// <param name="text">The normalized source.</param>
    /// <param name="anchor">The expected unique fragment.</param>
    /// <param name="replacement">The authored replacement fragment.</param>
    /// <returns>The transformed source.</returns>
    /// <exception cref="InvalidDataException">The anchor is absent or duplicated.</exception>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        anchor = anchor.Replace("\r\n", "\n", StringComparison.Ordinal);
        replacement = replacement.Replace("\r\n", "\n", StringComparison.Ordinal);
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo delay graph source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
