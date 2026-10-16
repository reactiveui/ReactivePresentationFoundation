# Text, fonts and rich documents

[Canonical README](../../README.md) · [Guide index](README.md)

## Plain and masked editing

`TextBox` supports text, read-only state, multiline/tab acceptance, maximum length, character casing, caret/selection and selected text within the portable subset. Bind `Text` with `Mode=TwoWay, UpdateSourceTrigger=PropertyChanged` for immediate view-model updates; use the [binding guide](controls-and-xaml.md#bindings-resources-and-templates-in-practice) for other trigger choices.

[CharacterCasing](../textbox-character-casing.md) applies to committed user input while preserving programmatic text. `PasswordBox.Password` is a CLR property, with no dependency-property binding; its mutable text buffer is wiped and `SecurePassword` returns an independent read-only snapshot. See the [interaction guide](../desktop-interaction-controls.md) and [scoped evidence](compatibility-evidence.md) for grapheme, lifetime, threading and editing limits.

## Fonts and Unicode

Measurement, hit testing and CPU Skia drawing share grapheme-aware fallback. On Ubuntu install `fonts-dejavu-core` and `fonts-dejavu-extra` for Latin regular/bold/italic faces, and `fonts-noto-cjk` plus `fonts-noto-color-emoji` for available CJK/emoji glyphs. Restart after installing fonts: missing files are cached for the process lifetime.

Linux lazily checks Noto Sans/Serif CJK Regular/Bold collections under `/usr/share/fonts/opentype/noto` and `/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf`. CJK italic requests use available regular/bold fallback. Supply direct font paths using the supported `RPF_FONT_*_PATH` environment variables described by [rendering configuration](../architecture-and-compatibility.md). `RPF_FONT_PATH` is an environment variable, not an MSBuild property.

Native font matching paths exist for Windows/macOS; this does not establish macOS execution evidence. Installed coverage determines whether a character or emoji sequence can render. Bidi, IME, complete Unicode shaping and WPF metrics remain incomplete.

## FlowDocument and RichTextBox

The portable document subset includes rich text editing and formatting, inline images/hyperlinks, clipboard integration and supported stream formats. The [OperationsDashboard Rich report editor](../../samples/OperationsDashboard/README.md#rich-report-editor) is the complete consumer example: its reusable ribbon raises edit requests and the host applies them to the selection or future caret input.

The example covers font family/size, bold/italic/underline, foreground/highlight, paragraph alignment, clipboard, undo/redo, image and hyperlink insertion. Its seeded report includes Unicode and scrolling content. `TextRange.CanSave`/`CanLoad` should determine active-backend format capabilities rather than assuming every format is shared. The sample inspects Text, UnicodeText, RTF, HTML, XAML and XamlPackage where supported; native WPF does not support HTML or UnicodeText through `TextRange.Save`. UnicodeText remains a clipboard format; plain-text serialization intentionally drops formatting.

Flow content supports explicit `FrameworkContentElement.Style`, `BasedOn` and local-value restoration after a style is removed. Hyperlinks have blue/underline defaults, with gray foreground when the owning editor disables document interaction. See [document architecture and limits](../architecture-and-compatibility.md) and the [control ledger](../control-compatibility.md).

Native interaction, font fallback, bidi, scrolling chrome and document structures have remaining gaps. This example does not establish full RichTextBox, FlowDocument, pagination or printing parity.
