# Pen and dash resources

`System.Windows.Media.Pen` is a sealed `Animatable` with the WPF dependency-property surface: brush, thickness, endpoint and dash caps, line join, miter limit and dash style. Its default brush is null, thickness is 1, endpoint caps are flat, dash caps are square, line joins are mitered, the miter limit is 10, and the dash style is the shared frozen solid style.

`DashStyle` is a sealed `Animatable` with offset and dash-collection dependency properties. Mutable default collections are independent between instances. `DashStyles` supplies frozen solid, dash, dot, dash-dot and dash-dot-dot patterns. Pen and DashStyle support typed deep clones and recursive freezing through their property graphs.

`GeometryPenTests` covers defaults, construction, nested clone independence and freezing. The focused presentation test project builds on Linux for net10.0 with analyzers enabled and zero warnings/errors. A preliminary WPF 10.0.13 class/method metadata audit reports matching class shapes and no method-contract mismatches for Pen, DashStyle and DashStyles. These checks do not establish complete stroke rasterization equivalence; see [geometry compatibility](geometry-compatibility.md) for the following renderer/calculation integration and its limits.
