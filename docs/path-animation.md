# Double path animation

DoubleAnimationUsingPath supplies the canonical PathGeometry and Source dependency properties, additive/cumulative settings, typed Clone, and resource hooks. It samples the managed geometry by normalized path length. Source selects X, Y, or the clockwise tangent angle expressed in positive-turn degrees.

A null path returns the default destination. Additive output includes the underlying origin. Cumulative iterations add the difference between the source values at the path endpoints; angle accumulation uses the raw endpoint-angle difference. Endpoint displacement is cached until resource changes invalidate it. Geometry and its transforms participate in clone/freeze ownership.

Four focused Linux tests cover transformed polyline length, both coordinates, tangent quadrants, additive/cumulative repeats, null paths, enum validation and deep cloning/freezing. The class/interface and declared accessible method contracts match WindowsDesktop10.0.13. Path sampling inherits the existing managed flattening tolerance and geometry limitations; arbitrary native WPF raster/timing equivalence is not certified.
