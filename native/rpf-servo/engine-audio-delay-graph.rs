// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See LICENSE in the repository root.

//! Per-context render ordering for cyclic delay readers and writers.

use petgraph::Direction;
use petgraph::algo::tarjan_scc;
use petgraph::graph::DefaultIx;
use petgraph::stable_graph::NodeIndex;
use petgraph::visit::{DfsPostOrder, EdgeFiltered, EdgeRef, IntoEdges, NodeIndexable, Reversed};
use rustc_hash::FxHashSet;

use super::{AudioGraph, InputPort, PortIndex};
use crate::audio_node::AudioNodeType;

#[derive(Clone, Copy, PartialEq, Eq)]
pub(super) enum DelayGraphPhase {
    Process,
    Read,
    Write,
}

pub(super) struct DelayGraphStep {
    pub(super) index: NodeIndex<DefaultIx>,
    pub(super) phase: DelayGraphPhase,
}

pub(super) struct DelayGraphPlan {
    pub(super) steps: Vec<DelayGraphStep>,
    pub(super) muted: FxHashSet<NodeIndex<DefaultIx>>,
}

impl DelayGraphPhase {
    /// A reader consumes parameter dependencies; its writer consumes audio inputs.
    pub(super) fn accepts(self, input: PortIndex<InputPort>) -> bool {
        match self {
            Self::Process => true,
            Self::Read => !matches!(input, PortIndex::Port(_)),
            Self::Write => matches!(input, PortIndex::Port(_)),
        }
    }
}

impl AudioGraph {
    /// Rebuild only after topology changes, keeping quantum scheduling allocation-free.
    pub(super) fn build_delay_graph_plan(&self) -> DelayGraphPlan {
        let bound = self.graph.node_bound();
        let mut delays = vec![false; bound];
        for index in self.detect_nodes_in_cycles() {
            delays[index.index()] =
                self.graph[index].node.borrow().node_type() == AudioNodeType::DelayNode;
        }

        // Cutting audio-input dependencies makes a cyclic Delay a source for this
        // quantum. Parameter dependencies remain, so automation uses current data.
        let reduced = EdgeFiltered::from_fn(&self.graph, |edge| {
            !delays[edge.target().index()]
                || edge
                    .weight()
                    .connections
                    .iter()
                    .any(|connection| !matches!(connection.input_idx, PortIndex::Port(_)))
        });
        let mut muted = FxHashSet::default();
        for component in tarjan_scc(&reduced) {
            if component.len() > 1
                || component.first().is_some_and(|index| {
                    (&reduced).edges(*index).any(|edge| edge.target() == *index)
                })
            {
                muted.extend(component);
            }
        }

        // Reachability uses the original graph: writers still need their upstream
        // sources even though the reader's audio dependencies were cut.
        let reversed = Reversed(&self.graph);
        let mut visit = DfsPostOrder::empty(reversed);
        let mut reachable = vec![false; bound];
        for destination in &self.dests {
            visit.move_to(destination.0);
            while let Some(index) = visit.next(reversed) {
                reachable[index.index()] = true;
            }
        }

        let mut steps = Vec::with_capacity(self.graph.node_count() * 2);
        let mut pending = vec![0usize; bound];
        let mut ready = Vec::with_capacity(self.graph.node_count());
        for index in self
            .graph
            .node_indices()
            .filter(|index| reachable[index.index()])
        {
            if muted.contains(&index) {
                // Publish all muted outputs before their downstream consumers.
                steps.push(DelayGraphStep {
                    index,
                    phase: DelayGraphPhase::Process,
                });
                continue;
            }
            pending[index.index()] = self
                .graph
                .edges_directed(index, Direction::Incoming)
                .filter(|edge| {
                    !muted.contains(&edge.source())
                        && (!delays[index.index()]
                            || edge.weight().connections.iter().any(|connection| {
                                !matches!(connection.input_idx, PortIndex::Port(_))
                            }))
                })
                .count();
            if pending[index.index()] == 0 {
                ready.push(index);
            }
        }

        while let Some(index) = ready.pop() {
            steps.push(DelayGraphStep {
                index,
                phase: if delays[index.index()] {
                    DelayGraphPhase::Read
                } else {
                    DelayGraphPhase::Process
                },
            });
            for edge in (&reduced).edges(index) {
                let target = edge.target();
                if !reachable[target.index()] || muted.contains(&target) {
                    continue;
                }
                pending[target.index()] -= 1;
                if pending[target.index()] == 0 {
                    ready.push(target);
                }
            }
        }

        // Readers have published old ring samples and all feedback producers are
        // finished. Writers now store this quantum and advance each ring once.
        for index in self.graph.node_indices() {
            if reachable[index.index()] && delays[index.index()] && !muted.contains(&index) {
                steps.push(DelayGraphStep {
                    index,
                    phase: DelayGraphPhase::Write,
                });
            }
        }
        DelayGraphPlan { steps, muted }
    }
}
