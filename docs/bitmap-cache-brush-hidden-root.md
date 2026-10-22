# BitmapCacheBrush hidden target roots

A hidden or collapsed UIElement target root uses its last completed local drawing
from VisualTreeHelper.GetDrawing. Dirty hidden roots retain those pixels without
calling OnRender; visible roots use normal immediate content playback and rebuild
dirty retained content. A root that has never recorded content contributes no
local pixels. Ordinary children are still traversed once, using their own
visibility, position, opacity and clips. Root position, opacity and renderer clips
remain bypassed by cache playback.

The canonical drawing conversion supports rectangles, geometry, images, video and
clips. Text, embedded Visual commands and viewport extension commands throw
NotSupportedException during conversion. Hidden replay does not synthesize a
fallback or invoke hidden OnRender. Unsupported embedded commands therefore never
reach descendant playback and cannot duplicate ordinary children. Visible roots
retain their existing command playback support.

Playback stays within the existing visual recursion guard, ambient renderer and
outer viewport ownership lifetime. Exceptions unwind those scopes and allow the
same renderer and source to recover after supported content is recorded.

BitmapCacheBrushHiddenRootTests supplies five cases: hidden and collapsed dirty
retention with visible rebuild, never-recorded transparency, visible child
traversal under a hidden root, and unsupported-command rejection with recovery.
This is bounded C# playback behavior, not a complete native WPF equivalence claim.
