# Native Bezier path rendering

Skia playback now preserves the control points of PathGeometry and StreamGeometry
when their segments are lines, cubics or quadratics, including the poly variants.
Geometry transforms apply to every endpoint/control point before native path
construction. Fills retain FillRule and IsFilled; strokes move across unstroked
segments. Curve clips use the same native path construction. Null Figures or
Segments retain empty coverage behavior.

Paths containing arcs or unsupported segment families use the established
whole-path flattening fallback. Other geometry families also retain their previous
fallback. Stream geometry is converted through the existing canonical path-copy
API, preserving its geometry transform. This removes rendering subdivision for
supported paths while retaining existing resource ownership.

Local tests compare every bitmap pixel against independent SKPathBuilder curves,
including transformed path/stream fills, curve clips, poly-curves and stroke gaps.
A mixed arc contour is compared with explicit flattening. These verify Linux CPU
Skia behavior; they do not establish native Windows WPF raster equivalence.

The [validation receipt](validation/native-bezier-paths-2026-10-22/README.md) includes
a fixed-input allocation/timing sample. In that sample managed allocation fell
from 799,224 to 396,432 bytes/frame, with elapsed time falling from 1.96 to 1.17 s
over 500 frames. These single samples exclude native allocation and general
workloads. Coverage intentionally changes from subdivided approximations to native
curves, so this is a feature comparison rather than an identical-output benchmark.

Core bounds/hits still use existing geometric algorithms. Arc fidelity, complete
pen dash/cap/join behavior and IsSmoothJoin remain separate work; this change does
not repair all existing stroke semantics. WPF guideline snapping still requires
widened device-space outlines and original brush/image sampling, as recorded in
[guideline prerequisites](drawing-guideline-prerequisites.md). No guideline API
slot is added until its rendering behavior is implemented.
