# Video drawings

`System.Windows.Media.VideoDrawing` retains a nullable `MediaPlayer` and destination `Rect` as dependency properties. The default player is null and the default rectangle is `Rect.Empty`. Its public surface follows the pinned Microsoft.WindowsDesktop.App.Ref 10.0.13 reference: a default constructor, `Player`, `Rect`, their dependency-property fields, and typed `Clone` / `CloneCurrentValue` methods.

Bounds are empty with no player. With a player, bounds follow the current destination, including for a closed player with no decoded video. This matches the [WPF bounds walker](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/BoundsDrawingContextWalker.cs), which uses the destination whenever the player exists. NaN destination components conservatively produce unbounded bounds, consistent with other retained drawing resources.

The inherited Freezable graph machinery deep-copies closed players and freezes them with the drawing. Closed player settings are copied independently. The existing MediaPlayer contract rejects cloning open sessions and prevents freezing players with a live controller or clock association. VideoDrawing preserves those resource restrictions; it does not transfer live playback ownership.

Managed tests cover defaults, null/closed player bounds, live dependency-property destination changes, typed graph copies, settings isolation, recursive freezing and context recording identity. These tests require no media provider and make no hardware playback claim. The [Skia drawing-image walker](drawing-image-rendering.md) dispatches video nodes through the existing frame-lease rendering path; an available player frame and configured media provider are still required.
