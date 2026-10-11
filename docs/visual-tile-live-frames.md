# Live frames in visual tiles

The Skia renderer paints viewport and video commands in VisualBrush source trees, including VideoDrawing inside DrawingImage. Video pixels use the existing straight-alpha RGBA copy path: each tile paint acquires an independent media lease, copies while that lease is valid, and disposes the lease before returning.

During an outer renderer operation, tile playback uses that renderer and its current viewport root scope. It does not open an independent tile root or draw focus adorners. The host's explicit viewport provider remains available, and observed sources belong to the outer root. Repainting retains the target; a later root render that omits the brush retires it through the existing weak root ownership protocol. Reentrant root renders retain the existing generation fences. The ambient renderer and visual traversal path restore in finally blocks, including failures and nested renderer calls.

The new VisualBrushLiveFrameTests exercise viewport pixels, repeated painting, omission, retirement, and failed tile recovery. MediaVideoRenderingTests.VisualBrushVideoFramesPreserveAlphaAndReleaseLeases exercises direct and nested video, padded RGBA pixels, alpha composition, independent lease return, and source closure using the real media event pipeline. Unopened media paints transparently.
