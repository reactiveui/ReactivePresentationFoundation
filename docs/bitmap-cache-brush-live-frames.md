# Live frames in BitmapCacheBrush snapshots

Cache snapshots borrow the active Skia renderer, its viewport provider and the
outer root's observation/lifetime scope. Repainting an included viewport keeps its
target alive; omission by the outer root retires it. Reentrant same-root renders
preserve the newer generation's observations. Failed cache snapshots restore the
ambient renderer and leave the next root render able to retire omitted content.

Direct video commands and VideoDrawing inside DrawingImage acquire a fresh frame
copy lease for every cache snapshot and return it before paint returns. Player
closure releases the fixture-native allocation and subsequent painting clears the
old frame. Tests assert real supplied quadrant pixels and straight alpha rather
than merely accepting transparent output.

The fixtures exercise production Skia playback, viewport scene providers and the
asynchronous media frame/lease protocol using bounded native buffers. They do not
verify a hardware GPU, external decoder, native compositor or macOS host. Cache
snapshots remain live per-paint rasters; persistent compositor caching and complete
WPF equivalence remain separate work.
