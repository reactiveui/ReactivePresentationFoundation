# Brush transforms

Brush exposes Transform and RelativeTransform dependency properties with a shared frozen identity default. Transform.Identity is cached and immutable; repeated reads allocate no new transform. Brush cloning copies assigned transforms, freezing freezes their child graphs, and mutable child changes propagate through the resource graph.

The Skia linear gradient renderer composes RelativeTransform in the unit rectangle of the painted bounds, then applies Transform in content coordinates. Geometry stays in place while its paint changes. Null transforms act as identity. Both encoded sRGB and sampled linear-light interpolation use the same composed shader transform.

The processing order follows the [WPF brush transformation overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/brush-transformation-overview). Pixel tests compare relative translations with absolute equivalents on offset bounds and verify the order of reflection and translation.

Other brush families need their own renderer support. These additions do not certify pixel identity for all WPF brushes or devices.

SolidColorBrush scalar serialization now refuses a nonidentity absolute transform, so color text cannot silently discard it. Restoring identity permits scalar serialization again. The serializer guard has a focused round-trip eligibility test.
