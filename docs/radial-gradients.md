# Radial gradients

RadialGradientBrush now provides the WPF resource API: Center, GradientOrigin, RadiusX, RadiusY, canonical constructors, typed copies and Freezable graph ownership. The normalized center, origin and radii default to 0.5. The radius dependency properties preserve unrestricted doubles, matching WPF registration rather than introducing extra validation.

The Skia renderer uses an elliptical radial shader with an independently positioned focal origin. Both absolute and bounding-box coordinates use the same gradient-stop sorting, clipping, spread modes, opacity and sampled scRGB interpolation as linear gradients. RelativeTransform and Transform apply after the ellipse projection. Stop preparation is shared between both brush families.

Linux pixel checks cover independent ellipse radii, a displaced focal origin, absolute brush translation and opacity. Resource tests cover defaults, constructors, stop/transform copying and freezing, and radius property values. Existing linear-gradient raster checks guard the shared stop-processing refactor.

Rendering of negative radii uses their magnitude, zero radii use the final color, and nonfinite shader coordinates produce transparent paint. These degenerate choices and focal origins outside the ellipse have not been compared against a native WPF raster. Full pixel equivalence and native Windows/macOS execution remain open.
