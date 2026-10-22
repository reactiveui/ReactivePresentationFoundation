# TextEmbeddedObject

`TextEmbeddedObject` is the canonical abstract `TextRun` extension point for
application-defined objects embedded in text. It exposes abstract break-before,
break-after and fixed-size getters, measurement and bounding-box callbacks, and
a drawing callback receiving the ordinary WPF DrawingContext API. Length,
Properties and CharacterBufferReference remain inherited abstract slots.

The public class is inheritable with protected parameterless construction.
Its base introduces no validation or default results. Parameter names, slot
flags and nullable-oblivious declarations match the pinned
[WPF v10.0.13 source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextEmbeddedObject.cs).
No analyzer suppression is required for this type.

The [local validation](validation/text-embedded-object-2026-10-22/README.md)
checks application override dispatch, retained drawing, declared signatures,
and an unchanged library compiled against genuine WPF references. The formatter
that automatically measures and places these objects in text lines remains
outstanding; this extension contract does not implement that engine.
