# Projection verification on 21 December 2026

Windows x64 native WPF 11.0.0 passed all 27 GeneralTransform3DTo2D oracle cases with no skips. The oracle pinned Microsoft.WindowsDesktop.App 11.0.0 with roll-forward disabled and ran each object observation on an STA thread. The first execution passed all 26 behavior cases and failed the version guard because that guard still expected 10.0.13. Updating that native-only guard to 11.0.0 produced 27 passing cases.

The cases cover perspective, orthographic and matrix cameras, default camera behavior, ancestor composition, depth-clipped bounds, degenerate bounds, infinite and NaN results, singular camera transforms, nested transform groups, and frozen snapshots. These tests validate the ordinary 3D-to-2D projection path.

A separate shared TUnit case measures the translated surface. Explicitly arranging the hosted 100 by 100 border gives a point at (25, 50) on the visual, (-0.5, 0, 1) on the translated mesh and (50, 100) in a 200 by 200 viewport. The inverse maps back to the original point within 1e-8 DIP. This case passed on genuine WPF 11 and in the Windows and Fedora RPF selections. The native harness used its own STA and no physical window. An unarranged standalone WPF panel had zero size and did not define a mapping.

The 1,037-case RPF Presentation selection includes this case, GeneralTransform3DTo2DTests and Viewport2DVisual3D tests. Native touch and stylus packets over hosted surfaces remain unverified. These runs do not establish Native AOT parity.
