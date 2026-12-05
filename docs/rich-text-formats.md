# Rich text formats of TextRange

`TextRange.Load`, `Save`, `CanLoad` and `CanSave` read and write the formats `DataFormats.Text`, `UnicodeText`,
`Rtf`, `Xaml`, `XamlPackage` and `Html`. The codecs live in `src/RPF.PresentationFramework/Documents`
(`RichRtfCodec*`, `RichXamlCodec*`, `RichXamlPackageCodec`, `RichHtmlCodec*`, `RichDocumentFormats`).
The clipboard and drag-and-drop paths of `RichTextBox` use the same codecs through `RichDocumentFormats.CopySelection`.

## RTF reading

Based on the control words of `RtfToXamlReader` of WPF 11.0.0.

- Character formatting: font, size, bold, italic, underline, strike-through, foreground and highlight colors,
  subscript and superscript (`\sub`, `\super`), hidden text (`\v`, dropped).
- Paragraph formatting: alignment, left and right indent, first-line indent, space before and after (`\li`, `\ri`, `\fi`, `\sb`, `\sa`),
  right-to-left paragraphs (`\rtlpar`). Paragraphs inside lists take their indentation from the list.
- Tables: `\trowd`, `\cellx`, `\cell`, `\row`, `\intbl`, `\itap`, nested tables (`\nestcell`, `\nesttableprops`, `\nestrow`), cell borders
  (`\clbrdrl/t/r/b` with `\brdrw`, `\brdrcf`, `\brdrnone`), cell shading (`\clcbpat`), horizontal merges (`\clmgf`, `\clmrg`),
  vertical merges (`\clvmgf`, `\clvmrg`), cell padding from `\trgaph`. The result is a `Table` with one `TableRowGroup`, rows, cells and column
  widths computed from the cell boundaries; cell spans follow the boundaries that the rows share. `CellSpacing` is zero as in WPF.
  Not mapped: row borders (`\trbrdr*`), `\trleft` indentation, vertical cell alignment, shading patterns and percentages.
- Lists: the `\listtable` and `\listoverridetable` with `\ls` and `\ilvl`, and the old `\pn` paragraph numbering.
  Numbering formats map as WPF maps them: 0, 5 and 6 and all unknown codes to `Decimal`, 1 `UpperRoman`, 2 `LowerRoman`, 3 `UpperLatin`,
  4 `LowerLatin`, 23 `Disc`, 255 `None`. Levels create nested `List` elements inside the preceding `ListItem`; level start numbers and
  start overrides set `StartIndex`. The `\listtext` and `\pntext` marker text is dropped; the marker comes from the list.
- Code pages: `\ansicpg`, `\mac`, `\pc`, `\pca`, `\fcharset` per font, `\'hh` escapes decoded by a stateful decoder (double-byte code pages
  such as Shift JIS, GBK, Big5 and Hangul work across escapes), `\uN` with `\ucN` fallback skipping for escapes and plain bytes.
  Encodings other than Windows-1252 come from `CodePagesEncodingProvider`, which `PresentationCore` and `WindowsBase` already use.
  A code page without an encoding falls back to the Windows-1252 table.
- Pictures: `\pngblip`, `\jpegblip` and `\dibitmap` (decoded through a bitmap file header), display size from `\picwgoal` and `\pichgoal`
  with `\picscalex` and `\picscaley`. Metafile pictures (`\wmetafile`, `\emfblip`) and device-dependent bitmaps are dropped, because there
  is no metafile renderer; the load does not fail.
- Objects: as in WPF, the native object data is dropped; the picture in `\result` is kept.

## RTF writing

As `XamlToRtfWriter` writes: header, `\fonttbl`, `\colortbl`, `\listtable` and `\listoverridetable`, paragraphs as `{\pard ... \par}` groups.
Tables are written as `\trowd` rows with `\cellx` boundaries from the column widths, merges for column and row spans, borders and shading;
nested tables use `\itap`, `\nestcell`, `\nesttableprops` and `\nestrow`. Lists get one list definition per top-level list with up to nine
levels (marker style and start index of the first list found at each depth) and a `\listtext` group with the marker text. Bitmap
pictures use `\pngblip` and `\jpegblip`; every other format, device-independent bitmaps included, is converted to PNG, as WPF does (when no PNG encoder is registered, a bitmap file is written as `\dibitmap0` instead). Text outside printable ASCII is written
as `\uN?` escapes, so every code page round trips. Paragraph indentation, spacing, direction and sub- and superscript are written too.
Marker styles `Circle`, `Square` and `Box` are written as bullets and read back as `Disc`, as in WPF. A list item that holds several
paragraphs writes only the first as a list paragraph.

A complete document keeps its lists and tables when it is saved or copied in RTF. A partial selection is flattened to paragraphs, as for all
formats.

## XAML and XAML package

`RichXamlCodec` reads and writes `Table`, `TableRowGroup`, `TableRow` and `TableCell` (spans, border thickness and brush, padding, alignment,
`Table.Columns` with `Auto`, star and pixel widths). The whole-document output is wrapped in `Section`.

`TextRange.Save(stream, format, preserveTextElements)` follows `TextRangeSerialization`: without the flag a custom `TextElement` subclass is
written as its closest standard type (`Run`, `Span`, `Paragraph`, ...); with the flag it is written under its own name in an
`xmlns:<namespace>="clr-namespace:<namespace>;assembly=<assembly>"` declaration. The flag applies to `DataFormats.Xaml` and
`DataFormats.XamlPackage`; the RTF, HTML and text formats ignore it. Only the formatting properties the codec knows are written for custom
elements; their own dependency properties are not. Loading rejects `clr-namespace` elements: the passive reader instantiates only the
framework element whitelist and does not resolve types by name, which keeps it trim and Native AOT compatible.

## HTML

WPF has no HTML converter in `TextRange`; `DataFormats.Html` here is an RPF addition. Two readers exist.

`TextRange.Load(stream, DataFormats.Html)` and the strict `RichHtmlCodec.Read` accept only the passive subset RPF writes (a bounded set of
inline tags and styles and embedded PNG and JPEG images) and throw for anything else.

Paste uses a second, tolerant reader (`RichHtmlCodec.ReadTolerant`, `RichHtmlImporter`), because the HTML other applications put on the
clipboard is arbitrary markup. It never throws for the content: unknown elements are transparent, unknown attributes and `class` are ignored,
entities are decoded, and `script`, `style`, `head`, `svg`, `iframe`, form controls and elements hidden by `hidden` or `display:none` are
skipped. It converts paragraphs, `div`/`section` and the other block containers (a container without formatting adds no `Section`),
headings (bold, sized), `pre` (monospace, whitespace and line breaks kept), `blockquote`, `hr` (an empty paragraph), ordered and unordered
lists (`start`, `type`, `list-style-type`, nesting), tables (`thead`/`tbody`/`tfoot`, `th`, `colspan`, `rowspan`, `border`, captions become
paragraphs), `br`, `a` (relative, HTTP(S) and `mailto` destinations; any other `href` leaves plain text), `b`/`strong`, `i`/`em`, `u`,
`s`/`strike`/`del`, `sub`/`sup` (`BaselineAlignment`), `code`/`kbd`/`samp`/`tt` (monospace), `mark`, and `font` (`color`, `face`, `size`).
Inline `style` declarations for colour (names, `#rgb`, `#rrggbb`, `#rrggbbaa`, `rgb()`, `rgba()`), `background`/`background-color`,
`font-family` (the first usable family), `font-size` (px, pt, em, rem, %), `font-weight`, `font-style`, `text-decoration`, `text-align`
and `vertical-align: sub|super` are applied; a declaration that does not parse is skipped. `img` is kept only when its `src` is a PNG or
JPEG data URI that decodes; any other image is skipped. The reader honours the clipboard HTML header (`StartFragment`/`EndFragment` byte
offsets) and, without a usable header, the `<!--StartFragment-->` comments. Nesting deeper than 96 levels is flattened to text.

Not converted: stylesheets and CSS classes, floats and positioning, image formats other than PNG and JPEG, `colgroup` widths, nested
inline `display:block`.

The strict reader reads back the tables and lists that the writer writes (`RichHtmlCodec.Structure.cs`): `table` with `tbody`, `tr` and
`td` (`colspan`, `rowspan`, `border`, padding, spacing and text alignment in the CSS box order top, right, bottom, left), and `ul`/`ol`
with `li` (marker style, `start`, nesting). The grammar stays strict: a `th`, `thead`, `caption`, other content of a row or a list, an
unknown attribute or an unsupported style throws. The writer used to write the CSS box lengths of a border or padding in XAML order
(left, top, right, bottom); it now writes the CSS order, so a document saved with the previous order reads back with the sides turned.

## Copying part of a table or list

A copy whose range starts or ends inside a table or list keeps the structure, as `TextRangeSerialization` does in WPF
(`FlowDocument.ExtractStructuredRange`). The range is widened to the smallest block that holds it, ignoring tables, row groups, rows,
lists and block containers as common ancestors, so a range that covers cells of one row copies that row and the cells, and a range
from one list item into the next copies both items with the list. Rows and items that the range does not touch are left out. A table
whose rows are all cut away and a list without items disappear. Block UI containers are not copied by this path. When the widened range
holds no table or list, the copy is the flat run of paragraphs as before. `RichDocumentFormats.ExtractFragment` passes this mode to every
format that is copied (HTML, RTF, XAML and the XAML package).

## Paste order

`ApplicationCommands.Paste` and `EditingCommands.PasteFormat` of `RichTextBox` follow `TextEditorCopyPaste.PasteContentData`: the formats
are tried in the order XAML package, XAML, RTF, (RPF addition: HTML), Unicode text, text, and an image when nothing else is present, and
the `DataObject.Pasting` event can cancel the paste, replace the data object or choose another first format
(`DataObjectPastingEventArgs.FormatToApply`). A format that is present but cannot be read (for XAML that WPF's reader rejects too, RTF
that does not parse, HTML without content) falls through to the next format; the chain ends at plain text, filtered for
`AcceptsReturn` and `AcceptsTab`. `Copy` and `Cut` raise `DataObject.SettingData` for each format before it is added and
`DataObject.Copying` before the data reaches the clipboard; a cancelled `Cut` leaves the text in place. `TextBox` raises the same events
for its two text formats.

Verified on Linux. Not verified on Windows or macOS.
