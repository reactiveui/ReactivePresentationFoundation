# Retained drawing groups

`DrawingGroup` supplies the WPF drawing resource graph: ordered children, clipping, opacity/mask, transform, guideline and legacy bitmap-effect properties, typed cloning and recording through `Open`/`Append`. Child collections are independent per owner. Bounds union the child bounds, intersect the clip bounds and then transform the result. This is a bounding-box operation; exact clipped path extents and native composition remain separate.

Recording supports rectangle, geometry, image and clip commands. Closing a replacement recording publishes its new children together. Append uses a single collection notification and rolls back appended entries if that notification throws. Unsupported text, video, visual and viewport commands throw `NotSupportedException` before publication. The existing drawing context retains its broader declaration/behavior debt; this resource implementation does not establish renderer playback parity.

The legacy `BitmapEffect` extension points and `BitmapEffectInput` types retain the public/protected WPF contract. Current WPF itself implements the retired unmanaged helpers as no-ops/null, and `GetOutput` returns an independent clone of explicit bitmap input rather than applying an effect. RPF follows that retired behavior. Context input uses a shared frozen empty marker without allocating a native bitmap. Null and context-derived inputs cannot be passed to `GetOutput`.

RPF allows legacy bitmap-effect subclasses to be constructed on Linux/macOS without a Windows STA requirement. COM/ActiveX and native bitmap-effect execution are not supplied. Pixel output, arbitrary prebuilt WPF assembly binding, and full platform equivalence are not implied by matching these managed declarations.
