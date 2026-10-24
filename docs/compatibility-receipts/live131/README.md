# CollectionViewSource live shaping

The live-shaping surface includes three requested flags, three read-only
capability flags, three read-only nullable actual-state properties, and three
stable property-name collections. The flags/states have nine dependency
properties; the name collections have no dependency properties.

Configuration runs inside the candidate view's refresh deferral after culture,
sorting, filtering and grouping. Each mode changes the underlying setting and
property list only when its capability permits changes. The destination list
is cleared and receives source names only when that mode is requested. The
capability and actual state are then published before the next mode. A view
without live shaping publishes false capabilities and null actual states.

Name-list mutations and requested-flag changes participate in the existing
forwarding, owner-version, lazy-currency and deferral lifecycle.

Authority: dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`PresentationFramework/System/Windows/Data/CollectionViewSource.cs`, and .NET
WindowsDesktop 10.0.13 reference metadata. Full WPF API/runtime parity remains
incomplete; view-type selection and weak-event APIs are separate work.

Linux x64 net10.0 validation: strict framework/test builds passed with zero
warnings/errors; all 42 new focused TUnit cases passed. The regression cohort
passed 1,721 core cases plus 19 isolated implicit-style cases (1,740 unique
total, zero failures/skips). Focused cases are included in the total. The style
process separation follows the retained fixture-interference limitation
documented in currency123. No new analyzer suppressions were introduced.
