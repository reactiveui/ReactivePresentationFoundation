# Image drawing resources

`ImageSource` now follows the WPF abstract Animatable/Freezable contract, including typed cloning, abstract dimensions and metadata, formatting and the protected pixel-to-DIP conversion helper. `ImageMetadata` supplies the canonical abstract Freezable base. `ImageDrawing` retains an image and destination rectangle; null sources produce empty bounds. `DrawingImage` exposes live drawing-bound dimensions, zero dimensions for empty content, null metadata and deep graph copies.

Existing encoded BitmapSource snapshots and BitmapImage initialization now participate in Freezable copy/freeze behavior. Cloning owns independent encoded bytes and preserves image dimensions, resolution and initialization state. The RPF-specific immutable RGBA image freezes after construction so producer-thread frames remain readable by renderers on other threads; Clone returns an independent unfrozen resource.

This section matches the selected managed image/drawing declarations. BitmapSource and BitmapImage retain their existing convenience APIs and substantial separate WPF surface debt. Image conversion/serialization attributes, complete WIC metadata/decoder extensibility, retained drawing-image renderer playback, native composition and arbitrary prebuilt WPF-library binding are not established by this change. SDK/settings-only migration is preserved.
