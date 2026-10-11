# Image conversion and markup strings

ImageSourceConverter accepts URI/string references, encoded byte arrays and streams. It loads ordinary local URI images through BitmapImage and uses the host decoder for encoded data, retaining caller ownership of streams. Markup URI services resolve relative references against an available IUriContext.BaseUri. ImageSource now carries the canonical converter and value-serializer attributes.

ImageSourceValueSerializer exposes the canonical markup conversion methods. URI-backed BitmapImage resources provide reversible URI strings; arbitrary DrawingImage resources do not advertise string serialization. Direct formatting of a non-URI resource retains its object representation. Empty or unsupported inputs retain the normal converter/serializer failure path.

This portable path eagerly snapshots the first image frame. It does not supply WPF BitmapFrame's complete runtime identity or WIC metadata, pack/HTTP fetching, native Access/OLE embedded-image decoding, or WPF's internal property-fallback integration. Existing BitmapImage local-file policy remains in force. These limits are distinct from the selected converter/serializer declaration match and do not change SDK/settings-only migration.
