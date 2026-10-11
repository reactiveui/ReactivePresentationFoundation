# Value converters and serializers

This page describes how the gesture, cursor and image converters, and the command and routed event value serializers, behave in RPF.

## Gesture converters

`KeyGestureConverter` and `MouseGestureConverter` read and write text through `KeyConverter`, `ModifierKeysConverter` and `MouseActionConverter`, as WPF does. The value serializers `KeyGestureValueSerializer` and `MouseGestureValueSerializer` go through the converters, so both read and write the same text.

- The text is split at its last plus sign. The part before it is the modifiers, the part after it is the key or mouse action. A key gesture may end with a comma and a display string.
- Modifiers read `Ctrl`, `Control`, `Alt`, `Shift`, `Win` and `Windows` without regard to case, and are written as `Ctrl`, `Alt`, `Windows` and `Shift`, in that order, joined by plus signs.
- A mouse action reads only its names (`LeftClick`, `LeftDoubleClick` and so on); a number is rejected.
- Unknown text raises the exception of the converter that reads that part: `ArgumentException` for an unknown key name, `NotSupportedException` for an unknown modifier or mouse action and for a key and modifier combination that is not valid.
- `CanConvertFrom` is true for `string` only. `CanConvertTo` is true for `string` only when the context carries a `KeyGesture` or `MouseGesture` with a defined key or action and defined modifiers.
- A key gesture without a key is written as the empty text. A mouse gesture with modifiers and no action is written with a trailing plus sign (`Ctrl+`) and reads back the same.
- `KeyGesture.GetDisplayStringForCulture` is unchanged: it returns the display string when there is one and otherwise the same modifier and key text that the converter writes.

## CursorConverter

Text without a dot is a standard cursor name (`Arrow`, `Hand`, and so on; a name is case sensitive, as in WPF). Text that ends in `.cur` or `.ani`, without regard to case, is a cursor file:

- A path or a file URI is loaded with `new Cursor(path)`.
- A relative path is resolved against the base URI that the converter context supplies through `IUriContext`, or against the application base (`pack://application:,,,/`).
- A pack or web address is read through the request helpers and loaded with `new Cursor(stream)`.

Empty text is no cursor. Any other text raises `NotSupportedException`. `CanConvertFrom` and `CanConvertTo` accept only `string`; a value that is not a cursor is written as the empty text.

## ImageSourceConverter

The converter returns the first `BitmapFrame` of the image, as WPF does, so a frame carries its `Decoder`, `Thumbnail`, `ColorContexts` and `Metadata`:

- text and `Uri` values are resolved against the context base URI (or the application base) and decoded with `BitmapFrame.CreateFromUriOrStream`,
- a `Stream` is decoded with `BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default)`; the stream stays open,
- a `byte[]` is first checked for the OLE object header that Access wraps around pictures (signature `0x1c15`, class name `PBrush`). When it matches, the bitmap is read from the `BM` signature that follows the header; otherwise the bytes are decoded as they are.

`ImageSourceValueSerializer` returns the same frames. A frame can be written back as text when its decoder was created from a URI.

Differences from WPF: the converter does not call `IProvidePropertyFallback`, because RPF has no such interface, and a header whose size lies outside the data raises the same `ArgumentOutOfRangeException` as in WPF, while a search that would run past the end of the data stops there.

## Command and routed event value serializers

`RoutedCommand` names `CommandValueSerializer` and `RoutedEvent` names `RoutedEventValueSerializer` in their `[ValueSerializer]` attribute, as in WPF; both types are internal to PresentationFramework.

- A command of `ApplicationCommands`, `NavigationCommands`, `ComponentCommands`, `EditingCommands` or `MediaCommands` is written by name (`Copy`). Another command is written as its owner type, a dot and the member name (`Owner.FrobnicateCommand`); this needs a type serializer in the serializer context and a public static property or field of that name on the owner. Reading accepts both forms, and the empty text is no command.
- A routed event is written as its owner type, a dot and its name (`ButtonBase.Click`) and read through the registered events of that type and its base types.

## RPF additions

- On Linux and macOS, `CursorConverter`, `ImageSourceConverter` and `ImageSourceValueSerializer` read text that starts with a slash and names an existing file as that file. .NET calls such text a relative URI, so WPF-style app-root-relative references (`/Images/a.cur`) stay relative unless a file with that exact rooted path exists.

## Performance

No benchmark has been run for this change; the owner deferred measurement. Entry points for a later pass: `KeyGestureConverter` and `MouseGestureConverter` `ConvertFromString` and `ConvertToString`, `CursorConverter.ConvertFrom` for a `.cur` path, and `ImageSourceConverter.ConvertFrom` for a byte array that is a PBrush OLE object. The converters keep their own `KeyConverter`, `ModifierKeysConverter` and `MouseActionConverter` instances and do not use LINQ or regular expressions.

Verified on Linux. Not verified on Windows or macOS.
