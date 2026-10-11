# Parallel timeline and clock trees

TimelineGroup and ParallelTimeline allocate immutable ClockGroup trees. Each root uses the existing dispatcher scheduler; children derive time from the parent's current iteration instead of registering separate timers. Root pause, seek, speed, reverse playback, stop and removal propagate through nested groups. Descendant Controller properties remain null, while HasControllableRoot reflects the root's controls.

Parallel natural duration is the maximum enabled child end, including begin delay, speed, reverse playback and repetition. Unresolved children yield Automatic unless another child yields Forever. Disabled children contribute zero. Explicit parent durations clip descendant activity; HoldEnd children retain their clipped progress during parent fill. Sibling timing/removal continues if another child's callback throws, and the first failure is preserved.

Late media-duration metadata refreshes natural durations through the ancestor chain before publishing updated tree timing. Root begins and seeks propagate discontinuity hooks through nested groups, preserving media transport fencing. A managed metadata-boundary test verifies propagation without claiming native playback coverage.

Children are per-owner mutable Freezable collections. Clocks capture frozen descriptions, so later edits to source timelines do not change existing trees. TimelineGroup retains WPF's guarded markup dispatch and rejects text, including whitespace.

ClockCollection is a read-only view whose equality identifies the owning group. Generic enumeration visits children. WPF's nongeneric enumerator throws when a child list exists, while an empty group enumerates no entries. Empty views also retain WPF's no-op CopyTo behavior. Reset deliberately throws NotImplementedException. These observable contracts follow the [official collection source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Animation/TimelineClockCollection.cs).

Slip mode retains the simple-root restrictions in the [official ClockGroup source](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Animation/ClockGroup.cs). Native synchronized media slipping and complete WPF timing-tree event ordering require further work. Managed tests do not certify those paths or arbitrary prebuilt-library binding. SDK/settings-only migration is unchanged; these operations use C#.
