# Content positions

System.Windows.Documents.ContentPosition is the canonical PresentationCore abstract base for document positions. Its protected construction supports custom position implementations. The public static readonly Missing field retains one non-null missing-position sentinel.

TextPointer uses this base as its public WPF contract. Structural text positions count UTF-16 characters, opening/closing element edges and embedded objects independently; editor text projection is a separate concern. See the later symbol-pointer implementation and validation notes for that model's behavior and limits.
