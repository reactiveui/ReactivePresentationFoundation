# Boolean and character animation — 21 October 2026

This follow-up adds ten WPF types: BooleanAnimationBase, BooleanAnimationUsingKeyFrames, BooleanKeyFrame, DiscreteBooleanKeyFrame, BooleanKeyFrameCollection and the corresponding Char family. All additions are C#. SDK/settings-only migration remains unchanged; these managed value operations require no Rust platform bridge.

The pinned target is Microsoft.WindowsDesktop.App.Ref 10.0.13. The metadata-only WpfExtensibilityAudit finds matching class/interface contracts, zero missing accessible method declarations and zero method-contract mismatches for these ten types. The supplemental [C# probe](SurfaceAudit.cs) finds no declared accessible field/property/event differences. It accepts the framework-reference directory, candidate path list and desktop-reference path list. Candidate outputs are PresentationCore, WindowsBase, System.Xaml and PresentationFramework; [hashes](audited-assemblies.sha256) identify the evaluated assemblies.

These reports exclude attributes, nullable annotations, physical assembly binding/forwarding and full runtime behavior. They complement the [previous animation cohort](../animation-parity-2026-10-21/README.md); neither constitutes complete WPF parity or arbitrary prebuilt assembly compatibility.

Strict integrated net10.0 production/test compilation on Linux uses SDK 11.0.100-rc.2.26504.105. Focused tests exercise typed and untyped values, discrete boundaries, progress guards, zero-distance equal-value pacing, exact timeline boundaries, cloning and recursive freezing. The timing/ownership implementation retains the established cached integer-tick and Freezable graph behavior. Broader native and macOS verification remain open.

The integrated build passes with zero warnings/errors. BooleanKeyFrameTests and CharKeyFrameTests each pass two tests. The broader animation selection passes 93 tests and the keyframe selection passes 64; these selections overlap and must not be summed as unique tests.
