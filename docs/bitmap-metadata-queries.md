# Bitmap metadata queries

`BitmapFrame.Metadata` (and `BitmapDecoder.Metadata` for GIF) return a read-only, frozen `BitmapMetadata` that answers WIC metadata query paths and the photo property policies. Encoders write the metadata of their frames, mutable `BitmapMetadata` objects accept `SetQuery`, `RemoveQuery` and the policy setters, and `CreateInPlaceBitmapMetadataWriter` updates JPEG, PNG, TIFF and GIF files in their original stream. The metadata is read from the encoded bytes that `BitmapDecoder` already holds, independently of the pixel decoder host, so it works with any registered `IImageFrameDecoder`. All readers are managed, span-based, bounds-checked and never throw on malformed input: a block that cannot be read is omitted.

Verified on Linux. Not verified on Windows or macOS. The behaviour of native WIC was not available for comparison; every WIC-specific detail below that was reconstructed from the Microsoft documentation and file-format specifications rather than observed is marked "unconfirmed".

## Supported containers and blocks

| Container | Query root | Blocks |
| --- | --- | --- |
| JPEG (frame) | `/` (`jpg`) | `/app0` (present, no fields), `/app1/ifd` (IFD0) with `exif`, `gps` and `exif/interop` sub-directories, `/app1/thumb` (IFD1), `/xmp`, `/app13/irb/8bimiptc/iptc`, `/com/TextEntry` |
| TIFF (frame = one directory) | `/` (`tiff`) | `/ifd` with `exif`, `gps`, `exif/interop`, `/ifd/xmp` (tag 700), `/ifd/iptc` (tag 33723 when stored as bytes) |
| PNG (frame) | `/` (`png`) | `/tEXt/{str=Keyword}`, `/iTXt/{str=Keyword}`, `/gAMA/ImageGamma`, `/cHRM/*`, `/sRGB/RenderingIntent`, `/tIME/*`, `/bKGD/BackgroundColor`, `/hIST/Frequencies`, `/xmp` (iTXt `XML:com.adobe.xmp`) |
| GIF (decoder) | `/` (`gif`) | `/logscrdesc/*`, `/appext/Application`, `/appext/Data`, `/commentext/TextEntry` |
| GIF (frame) | `/` (`gif`) | `/grctlext/*`, `/imgdesc/*` |

Names are matched case-insensitively. A repeated block name is addressed with an index (`/app1[1]`); `[0]` is the first block. Block queries return a nested `BitmapMetadata` that shares the block, reports the WIC short name as `Format` (`ifd`, `exif`, `gps`, `interop`, `xmp`, `xmpalt`, `xmpbag`, `xmpseq`, `xmpstruct`, `irb`, `8bimiptc`, `iptc`, `grctlext`, `imgdesc`, ...) and the absolute path as `Location`, and accepts queries relative to the block (`/{ushort=271}`). Enumerating a metadata object lists blocks as `/name` and items as their bracketed identifier, in file order.

## Query syntax and value types

Items are addressed as `{ushort=271}` (IFD tags and IPTC datasets), `{ulong=0}` (XMP array items) and `{str=Title}` (PNG text keywords, case-insensitive). Identifiers can be written in decimal or `0x` hexadecimal. `GetQuery` returns the WIC value type of the stored data:

| Stored as | Returned |
| --- | --- |
| BYTE (1) | `byte`, `byte[]` for a count above one |
| ASCII | `string` (up to the first NUL) |
| SHORT / LONG | `ushort` / `uint`, arrays for a count above one |
| RATIONAL | `ulong` (numerator in the low half, denominator in the high half), `ulong[]` |
| SBYTE / SSHORT / SLONG | `sbyte` / `short` / `int`, arrays for a count above one |
| SRATIONAL | `long` packed the same way, `long[]` |
| FLOAT / DOUBLE | `float` / `double`, arrays for a count above one |
| UNDEFINED | `BitmapMetadataBlob` |
| XMP text | `string`; `rdf:Alt` -> `xmpalt` block keyed by language (`x-default`), `rdf:Bag` -> `xmpbag` and `rdf:Seq` -> `xmpseq` blocks keyed `{ulong=n}`, structures -> `xmpstruct` |
| IPTC dataset | `string` (UTF-8), `string[]` when the dataset repeats; dataset 0 is `ushort` |
| GIF flags | `bool`; sizes and indexes `byte`; positions and delays `ushort`; signature, application identifier and data `byte[]` |

Arrays are returned as copies. `GetQuery` returns `null` for an absent entry, throws `NotSupportedException` for a query that does not start with `/` (and is not a policy name) and `IOException` when the first segment is not a block of the container. `ContainsQuery` returns `false` instead. `SetQuery` and `RemoveQuery` throw `InvalidOperationException` on decoder metadata. `Clone()` returns a mutable copy (`IsReadOnly` is false) that answers the same queries.

XMP namespaces use the WIC prefixes (`dc`, `xmp`, `xmpRights`, `xmpMM`, `xmpBJ`, `photoshop`, `tiff`, `exif`, `aux`, `crs`, `Iptc4xmpCore`, `MicrosoftPhoto`); other namespaces keep the prefix written in the packet. Packets are read with `XmlReader` (DTD processing disabled, no resolver) and limited in size, depth and property count.

## Policy properties

`Title`, `Subject`, `Comment`, `Author`, `Keywords`, `Copyright`, `ApplicationName`, `CameraManufacturer`, `CameraModel`, `DateTaken` and `Rating` (and the `System.*` policy names through `GetQuery` / `ContainsQuery`) read the first path of the lists below that has a usable value.

The WPF source contains no policy tables: WPF forwards the policy names to the native WIC policy engine. The lists here are reconstructed from the Microsoft "Photo Metadata Policies" documentation and are **unconfirmed** against native WIC.

JPEG (`E` = `/app1/ifd`, `X` = `/xmp`, `I` = `/app13/irb/8bimiptc/iptc`), TIFF uses `/ifd`, `/ifd/xmp`, `/ifd/iptc` and has no comment segment:

| Policy | Paths in order |
| --- | --- |
| Title | `X/dc:title`, `E/{ushort=40091}` (XPTitle), `I/{ushort=5}`, `E/{ushort=270}` |
| Subject | `E/{ushort=40095}` (XPSubject) |
| Comment | `E/{ushort=40092}` (XPComment), `X/exif:UserComment`, `E/exif/{ushort=37510}`, JPEG `/com/TextEntry` |
| Author | `E/{ushort=40093}` (XPAuthor, `;` separated), `X/dc:creator`, `E/{ushort=315}`, `I/{ushort=80}` |
| Keywords | `E/{ushort=40094}` (XPKeywords, `;` separated), `X/dc:subject`, `I/{ushort=25}` |
| Copyright | `E/{ushort=33432}`, `X/dc:rights`, `I/{ushort=116}` |
| ApplicationName | `E/{ushort=305}`, `X/xmp:CreatorTool` |
| CameraManufacturer / CameraModel | `E/{ushort=271}` / `E/{ushort=272}`, `X/tiff:Make` / `X/tiff:Model` |
| DateTaken | `E/exif/{ushort=36867}`, `E/exif/{ushort=36868}`, `X/exif:DateTimeOriginal`, `X/xmp:CreateDate`; returned as `FILETIME`, EXIF dates are local time |
| Rating | `E/{ushort=18246}` (0-5), `E/{ushort=18249}` (percent mapped to 1-5), `X/xmp:Rating` |

PNG: `Title`, `Comment`, `Author`, `Keywords`, `Copyright`, `ApplicationName` read `/tEXt/{str=Title|Comment|Author|Keywords|Copyright|Software}` then the XMP property of the table above; `CameraManufacturer`, `CameraModel`, `DateTaken` and `Rating` read XMP only; `Subject` throws `NotSupportedException`. GIF has no policy properties (`NotSupportedException`).

## Not supported

- Unconfirmed WIC detail: the IPTC datasets are addressed by number (`{ushort=n}`); the symbolic IPTC names native WIC may accept are not supported. The `bKGD` value (palette index as `byte`, gray as `ushort`, RGB as packed `uint` 0x00RRGGBB from the high bytes) and the GIF `ColorResolution`, `GlobalColorTableSize` and `LocalColorTableSize` (raw field values) are reconstructed, not observed.
- `/app0` has no fields. JPEG `/ifd`, `/exif` and the other sub-directories are not aliased to `/app1/ifd`; the full path is required. XMP APP1 segments are exposed as `/xmp`, not as `/app1`. Extended XMP, ICC, `/app14` and other segments are not exposed.
- PNG `zTXt`, `iCCP`, `pHYs`, `sPLT` and other chunks, PNG `tEXt` `Keyword`/`TextEntry` field access, compressed `iTXt` text and the iTXt `LanguageTag`/`TranslatedKeyword` fields are not exposed.
- TIFF IPTC stored as a LONG array and TIFF Photoshop resources are not exposed; TIFF has no `/ifd/thumb`.
- GIF `/plaintext`, repeated `/appext` and `/commentext` blocks beyond the first comment, and frame-level application extensions are not exposed. GIF frames are numbered by image descriptor, so a host that returns a different number of frames than the file has image descriptors gets no metadata for the extra frames.
- Decoder-level metadata is provided for GIF only. JPEG and TIFF decoders report `NotSupportedException` and BMP, ICO and PNG return `null` from `BitmapDecoder.Metadata`, as before.
- `IsFixedSize` is always false.
- Writing: `/app0` fields, `bKGD`/`hIST` chunks, the thumbnail image, TIFF IPTC as a LONG array and unknown XMP namespaces (a property whose prefix is not in the list above is skipped when writing) are not supported.

## Writing

`new BitmapMetadata("jpg")`, `("tiff")`, `("png")` and the nested formats (`ifd`, `exif`, `gps`, `xmp`, `iptc`, `app1`, `irb`, `8bimiptc`, `tEXt`, `xmpalt`, `xmpbag`, `xmpseq`) are mutable block trees. `SetQuery` creates the blocks on the way (`/app1/ifd/exif/{ushort=36867}` creates `app1`, `ifd` and `exif`), stores typed values (`string`, `byte`, `sbyte`, `ushort`, `short`, `uint`, `int`, `ulong`, `long`, `float`, `double`, `bool`, their arrays, `string[]` and `BitmapMetadataBlob`; XMP stores `string` only), accepts a `BitmapMetadata` as a block value (copied) and `SetQuery("/", other)` replaces the content. Unknown first segments throw `IOException`, an unsupported value type `ArgumentException`, a relative path `NotSupportedException`. `RemoveQuery` ignores absent entries. Nested views returned by `GetQuery` write through to their parent. `Clone()` of decoder metadata is mutable and independent. The error types for invalid writes are reconstructed, not observed on Windows.

Encoders embed `BitmapFrame.Metadata` of the frames they save (the metadata of a different container is translated where the blocks are shared):

| Encoder | Written | Not written |
| --- | --- | --- |
| JPEG | APP1 EXIF (`/app1/ifd` with `exif`, `gps`, `interop`, plus `/app1/thumb` as IFD1 entries), APP1 XMP (2048 bytes of padding), APP13 IPTC, COM; inserted after the JFIF segment | a payload above 65533 bytes is dropped silently; no thumbnail image, `/app0` fields or container metadata |
| TIFF | the directory tags (little-endian), EXIF/GPS/interop sub-directories, XMP (tag 700) and IPTC (tag 33723) of each frame | tags the encoder writes itself (dimensions, compression, strip data, resolution) are not overridden |
| PNG | `tEXt` and `iTXt` text (non-Latin-1 `tEXt` values are written as `iTXt`), `gAMA`, `cHRM` (all eight values), `sRGB`, `tIME` (all six values), XMP as `iTXt` | `bKGD`, `hIST` |
| GIF | per frame `Delay`, `Disposal`, `UserInputFlag` of `/grctlext`; container `/commentext/TextEntry` and `/appext` (from `BitmapEncoder.Metadata`) | `logscrdesc`, `imgdesc`, transparency fields (derived from the pixels), repeated comments |

`BitmapEncoder.Metadata` is used by the GIF encoder only. The TIFF encoder now writes correct next-directory offsets for multi-frame files.

The policy setters write: JPEG and TIFF to the EXIF tags (`Title`, `Subject`, `Comment`, `Author`, `Keywords` as null-terminated UTF-16 Windows XP tags with `;` separated lists, `Copyright`, `ApplicationName`, `CameraManufacturer`, `CameraModel`, `DateTaken` as `EXIF DateTimeOriginal`, `Rating` as both rating tags); PNG to `tEXt` (`Title`, `Comment`, `Copyright`, `ApplicationName`), XMP (`Author` as `dc:creator`, `Keywords` as `dc:subject`, camera data, date, rating, and any text that is not Latin-1). They use the same reconstructed paths as the readers and are unconfirmed against native WIC. A list item that contains `;` cannot round-trip through the XP tags. `Subject` on PNG and every policy on GIF throw `NotSupportedException`.

## In-place writer

`BitmapDecoder.CreateInPlaceBitmapMetadataWriter()` and `BitmapFrame.CreateInPlaceBitmapMetadataWriter()` return a writer that starts with a copy of the frame metadata (the decoder-level writer of a GIF starts with the container metadata). The decoder keeps the stream when it is writable and seekable and the cache option is not `OnLoad`. `TrySave()` re-serializes the changed blocks and overwrites the existing bytes without changing the file length. It returns `true` when every change fits the space of the existing data, and `false`, leaving the stream untouched, when a change does not fit or addresses a block or entry that the file does not have. After a successful save the writer keeps working: a later `TrySave()` compares with the new file content. `TrySave` throws `ObjectDisposedException` once the stream is closed. The writer cannot be cloned. PNG, TIFF and GIF re-read the edited bytes with its own metadata reader and saves only when the result equals the edited metadata.

The showcase's inspection gallery edits an existing PNG title from `Pending` to `Checked`, JPEG and TIFF EXIF camera manufacturers from `Contoso` to `Nexus01`, and a GIF frame delay from 100 to 200 milliseconds in writable memory streams, then reopens each frame. The Fedora 45 gallery smoke test verifies the saved values, unchanged stream lengths and unchanged decoded pixels. The Windows WPF showcase cross-builds, but the in-place workflows have not been run on Windows.

| Format | What is rewritten |
| --- | --- |
| JPEG | EXIF, XMP, IPTC and comment segments; EXIF, IPTC and comment are zero-padded, XMP uses the padding inside the packet; a block removed from the writer is written as an empty block |
| PNG | `tEXt` and uncompressed `iTXt` text of an existing keyword, the XMP `iTXt` packet (re-padded to the size of the chunk), `gAMA`, `cHRM`, `sRGB`, `tIME`, `bKGD` and `hIST`. A chunk that becomes shorter is followed by a private ancillary padding chunk (`rpAd`) so that the length is unchanged; a gap of one to eleven bytes cannot be filled and the save returns `false`. A removed text entry or block becomes a padding chunk. CRCs are recomputed. A non-Latin-1 value in a `tEXt` entry is rejected |
| TIFF | the entries of the directory of the frame and of its EXIF, GPS and interoperability directories. A new value may have another type if it fits the old value space (four bytes inline, or the old external length); the old external location is reused. A removed entry is taken out of the directory (the entries move up and the next-directory offset moves with them; the value data stays as unused bytes). The XMP packet of tag 700 is re-padded to its size and the IPTC records of tag 33723 are zero-padded. Offsets of other data stay valid because nothing moves. Both byte orders are supported |
| GIF | frame: the graphics control extension fields and the position (`Left`, `Top`) of the image; container: the first comment extension, application extensions (`Application` of 11 bytes and `Data`). The logical screen cannot be written because the writable GIF metadata has no `/logscrdesc` fields. A shorter comment or application block is followed by filler extensions (label 0xFC, which decoders skip); a gap of one, two or four bytes cannot be filled and the save returns `false`. Changes of the image size, interlace flag or color table fields of an image are rejected. A removed comment or application block becomes filler |

Creation throws `InvalidOperationException` when the stream is read-only, not seekable or the decoder was opened with `OnLoad`, and `NotSupportedException` for BMP, ICO, WMP and other formats.

Repeated chunks or blocks beyond the first (a second chunk of the same PNG keyword, a second `gAMA`) are not addressable and stay unchanged. Unconfirmed: the padding chunk and filler extension are RPF conventions; native WIC does not use them.

## Codec information and stream lifetime

`BitmapDecoder.CodecInfo` and `BitmapEncoder.CodecInfo` return the built-in codec values (`BuiltInBitmapCodecInfo`, covered by `BitmapCodecInfoContractTests`). Decoders read the stream to the end at creation, so every cache option tolerates a closed stream; WPF behavior for `Default` and `OnDemand` with a closed stream is not settled by the WPF sources and is not implemented. Frames are decoded when first read unless the cache option is `OnLoad` without `DelayCreation`; see `docs/bitmap-decoder-options.md`. `BitmapDecoder.Create` does not throw `NotSupportedException` for data it cannot identify because the host decoder may support more formats (for example WebP).

The metadata read, query, policy, write and in-place tests also run in a [Native AOT fixture](../validation/BitmapMetadataAot/README.md), including the XMP `XmlReader` and `XmlWriter` paths. It publishes without trim or AOT warnings and passes on Linux x64 (Windows and macOS were not tested).
