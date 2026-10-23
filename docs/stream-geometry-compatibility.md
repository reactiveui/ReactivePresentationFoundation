# Stream geometry compatibility

This section documents the current managed `StreamGeometry` command and writer
contract. Its source authority is WPF v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`, specifically `StreamGeometry.cs`,
`StreamGeometryContext.cs` and `ByteStreamGeometryContext.cs` under
`src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media`.

Adjacent line, cubic or quadratic commands coalesce when their kind,
`IsStroked` and `IsSmoothJoin` flags agree. Scalar and poly calls participate in
the same batch. A kind or flag change, arc, new figure or writer completion
ends the batch. Materialization produces a scalar segment for one complete
command and a polysegment for several. Arcs remain individual segments.
Poly calls consume only complete groups of one, three or two points,
respectively; trailing incomplete groups are discarded per call. Null and empty
poly inputs add nothing and do not split a batch, but still require a current
figure. Commands before `BeginFigure` throw `InvalidOperationException`.

`Open` creates an independent writer without clearing or publishing the existing
content. Readers continue to see the last committed immutable path until that
writer completes, when its entire path replaces the content. Multiple writers
may coexist; completion order determines the published result. `Clear` publishes
empty content without cancelling outstanding writers. Completion uses the
owner's current fill rule. An already open writer can publish after its owner
is frozen; opening a new writer or calling `Clear` on a frozen owner fails the
normal Freezable write check. Clones retain the committed snapshot independently
of later writer publication.

The concrete writer's `Close` publishes once and subsequently throws
`ObjectDisposedException`, as do further commands. Explicit
`IDisposable.Dispose` publishes once and is otherwise idempotent. Both enforce
the context's dispatcher access, including repeated disposal. Disposal is
exposed through `IDisposable`, rather than a public `Dispose` method.

Content publication and `Clear` do not raise the public Freezable `Changed`
event. Dependency-property changes such as `FillRule` retain their normal
notification behavior. RPF separately raises an internal content notification
so retained `Path` and `DrawingVisual` resources refresh after publication.
`GeometryResourceObserver` tracks streams through geometry, drawing, brush,
pen and image graphs, including frozen streams with open writers. It reconciles
subscriptions after mutable graph edits, guards shared or cyclic traversal and
holds the invalidated resource owner weakly. This internal invalidation does
not synthesize public `Changed` events on the stream or its containers.

These are source-derived implementation contracts, not a Windows runtime oracle
or a claim of full WPF parity. RPF retains immutable managed path snapshots
rather than WPF's native byte stream; byte serialization metadata and full native
geometry/rendering equivalence remain outside this section. No build or test
result is asserted by this document. See [figure assembly](geometry-figure-assembly.md)
for conversion and transformed-arc limits.

Local Linux validation on 23 October 2026 passed 63 selected cases (49 managed,
14 Skia), with zero warnings or errors in the strict builds. The declared API
and top-level reference annotation audits found no missing or extra entries for
the two stream types; the nullable caller compiled against both RPF and WPF
reference assemblies. These scoped results and their limits are recorded in
[validation receipts](validation/stream-geometry-2026-10-23/tests.json).

Scalar converter eligibility follows the stream's filled/stroked and identity
transform checks. Smooth joins do not prevent stream conversion; path markup
cannot preserve the smooth-join flag, so successful conversion does not promise
that metadata survives a text round trip. `PathGeometry` inherits WPF's contextual scalar rejection, even for a filled,
fully stroked path. With no conversion context, or a context with no instance,
`GeometryConverter.ConvertTo` permits path text without this eligibility check;
a context with an instance makes ineligible values throw `NotSupportedException`.

The scalar conversion follow-up passed 22 selected Linux cases and a strict build
with zero warnings or errors. It covers smooth line/arc/coalesced cubic streams,
contextual rejection for gaps, hollows, transformed streams and PathGeometry,
and context-free conversion. See the [conversion receipts](validation/stream-serialization-2026-10-23/tests.json).
See [transform identity compatibility](transform-identity-compatibility.md) for
the subsequent animated-transform and cancelling-group identity work and its limits.
