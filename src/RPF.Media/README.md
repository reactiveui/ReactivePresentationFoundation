# RPF.Media

Managed media provider for FFmpeg-backed playback and desktop audio. It binds the FFmpeg libraries installed on the machine and contains no native code of its own.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

ReactiveUI.RPF.Sdk enables this provider for portable executable projects by default. Set `<RPFEnableMedia>false</RPFEnableMedia>` to omit it. Consult the media guide before distributing an application that depends on FFmpeg.

Add `<PackageReference Include="RPF.Media" Version="YOUR_ARTIFACT_VERSION" />` using the exact version from that feed. For ordinary XAML applications, start with ReactiveUI.RPF.Sdk so it selects a consistent backend and dependency graph.

## Requirements and limits

Media is optional and needs the FFmpeg 6.1 to 9.x shared libraries (avformat, avcodec, avutil, swscale, swresample) and an audio output (PulseAudio or PipeWire, winmm, or AudioToolbox) on the machine. Codec availability and redistribution terms depend on the deployed build; this package does not establish complete WPF MediaElement parity.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/ChrisPulman/ReactivePresentationFoundation/blob/main/docs/native-media.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.

