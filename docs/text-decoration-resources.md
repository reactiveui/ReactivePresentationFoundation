# Text decoration resources

TextDecoration is now a sealed Animatable with canonical Location, Pen, PenOffset, PenOffsetUnit and PenThicknessUnit dependency properties, constructors, typed copies and recursive freezing. Unit/location enum guards and nested pen change propagation use the normal dependency/freezable machinery. The four TextDecorations standard resources are shared, recursively frozen collections; clone them before editing.

TextDecorationCollection follows the canonical Animatable, generic and nongeneric list contracts, including its nested versioned enumerator. It rejects null entries and negative capacity and supports deep copies, freeze propagation, child notifications and Add(IEnumerable<TextDecoration>).

TryRemove first deep-clones the source and then removes every matching decoration from the clone. The source remains unchanged and a new mutable result is returned even when nothing matches. Equality follows the canonical property comparisons, including exact pen-offset comparison and Pen.Equals; pens use identity equality, so copying a pen-bearing decoration can prevent a match with the original pen-bearing source. This preserves the official implementation rather than inferring alternative behavior from its summary comment.

Editor snapshots and underline toggling now retain complete cloned decoration resources, preserving custom pens, offsets and units. Renderer support for arbitrary decoration pens/units and rich-format interchange of every custom decoration property remain separate from these managed contracts. This does not establish full WPF rendering or binary compatibility.
