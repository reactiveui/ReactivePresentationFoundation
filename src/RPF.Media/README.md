# RPF.Media

This package plays audio and video in portable RPF apps. It drives `MediaElement` with the FFmpeg libraries on the computer.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. Set `RPFEnableMedia` to `false` to leave it out.

## Play a file

```csharp
var player = new MediaElement
{
    LoadedBehavior = MediaState.Manual,
    Source = new Uri("/home/me/clip.mp4"),
};
player.Play();
```

Add the element to a window to see the picture.

## Limits

- You must install FFmpeg 6.1 to 9 shared libraries, or place them beside your app. The package does not include them.
- Linux needs the PulseAudio client library (`libpulse-simple`), which PipeWire also serves.
- The codecs depend on your FFmpeg build. Check its license before you ship it.

## Documentation

- [MediaElement](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/media-element.md)

## License

MIT license. External libraries keep their own licenses.
