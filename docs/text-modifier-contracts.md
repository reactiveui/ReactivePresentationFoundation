# Text modifier contracts

`TextModifier` is an application extension point for a text source that returns modifier runs. It carries the abstract `TextRun` length and properties slots, supplies an empty character-buffer reference, and asks the application subclass to map a run's properties through `ModifyProperties`. A modifier may also report directional embedding and its associated flow direction.

Nested modifiers compose by passing the inner modifier's returned properties to its enclosing modifier. The formatter scope ends at a matching `TextEndOfSegment` run or at a `TextEndOfParagraph` run. End-of-segment matching matters because modifiers can nest. These carrier runs describe how a future formatter can recognize scope boundaries; this repository does not currently implement an engine that consumes them.

Calls through `TextModifier` dispatch to the application override with no base
validation. Applications own any validation or null policy for that argument.
Subclasses must implement `HasDirectionalEmbedding` and `FlowDirection`; those
properties are abstract and supply no base defaults.

The API follows the pinned [WPF v10.0.13 source](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/textformatting/TextModifier.cs).
See the [Linux validation receipt](validation/text-modifier-2026-10-22/README.md).
