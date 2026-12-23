# Bitmap metadata queries

`BitmapFrame.Metadata` (and `BitmapDecoder.Metadata` for GIF) return a read-only, frozen `BitmapMetadata` that answers WIC metadata query paths and the photo property policies. Encoders write the metadata of their frames, mutable `BitmapMetadata` objects accept `SetQuery`, `RemoveQuery` and the policy setters, and `CreateInPlaceBitmapMetadataWriter` updates JPEG, PNG, TIFF and GIF files in their original stream. The metadata is read from the encoded bytes that `BitmapDecoder` already holds, independently of the pixel decoder host, so it works with any registered `IImageFrameDecoder`. All readers are managed, span-based, bounds-checked and never throw on malformed input: a block that cannot be read is omitted.

Verified on Linux. Not verified on Windows or macOS. Native WIC itself was not available for comparison. The item names, value types, query syntax and policy path lists follow the Microsoft documentation pages "Native Image Format Metadata Queries", "Metadata Query Language Overview", "WIC Metadata Overview", "Photo Metadata Policies" and the property pages of the policies `BitmapMetadata` exposes (`System.Title`, `System.Author`, `System.Subject`, `System.Keywords`, `System.Comment`, `System.Copyright`, `System.ApplicationName`, `System.Photo.CameraManufacturer`, `System.Photo.CameraModel`, `System.Photo.DateTaken`, `System.SimpleRating`, plus `System.Rating`). Where the documentation is silent the earlier behaviour was kept and is marked "not documented" in the table below. What the documentation says but could not be checked against a native implementation is marked "unconfirmed".

## Supported containers and blocks

| Container | Query root | Blocks |
| --- | --- | --- |
| JPEG (frame) | `/` (`jpg`) | `/app0` (JFIF fields), `/app1/ifd` (IFD0, alias `/app1/{ushort=0}`) with `exif` (`{ushort=34665}`), `gps` (`{ushort=34853}`) and `exif/interop` (`{ushort=40965}`), `/app1/thumb` (IFD1, alias `/app1/{ushort=1}`), `/xmp`, `/app13` (alias of `irb`: `/app13/{ushort=0}`) with `/app13/irb/8bimiptc/iptc` (`{ulonglong=61857348781060}`), `/app13/irb/8bimResInfo` (`{ulonglong=61857348781037}`) and the other image resources as `/app13/irb/{ulonglong=n}/{}` blobs, `/com/TextEntry`, `/luminance/TableEntry`, `/chrominance/TableEntry` |
| TIFF (frame = one directory) | `/` (`tiff`) | `/ifd` with `exif`, `gps`, `exif/interop`, `/ifd/xmp` (alias `/ifd/{ushort=700}`), `/ifd/iptc` (alias `/ifd/{ushort=33723}`, bytes or LONG values), `/ifd/irb` (Photoshop resources of tag 34377, read only) |
| PNG (frame) | `/` (`png`) | `/tEXt/{str=Keyword}`, one `/iTXt` block per chunk (`Keyword`, `CompressionFlag`, `LanguageTag`, `TranslatedKeyword`, `TextEntry`), `/gAMA/ImageGamma`, `/cHRM/*`, `/sRGB/RenderingIntent`, `/tIME/*`, `/bKGD/BackgroundColor`, `/hIST/Frequencies`, `/iCCP/ProfileName` and `ProfileData`, `/xmp` (iTXt `XML:com.adobe.xmp`) |
| GIF (decoder) | `/` (`gif`) | `/logscrdesc/*`, repeated `/appext/Application` and `/appext/Data`, repeated `/commentext/TextEntry` |
| GIF (frame) | `/` (`gif`) | `/grctlext/*`, `/imgdesc/*` |

Names are matched case-insensitively. A repeated block name is addressed with the documented index prefix (`/[1]appext`, zero-based) or the older suffix form (`/appext[1]`); `[*]` (`/[*]tEXt/Creation Time`) selects the first block of that name that holds the rest of the query. Block queries return a nested `BitmapMetadata` that shares the block, reports the WIC short name as `Format` (`ifd`, `exif`, `gps`, `interop`, `xmp`, `xmpalt`, `xmpbag`, `xmpseq`, `xmpstruct`, `irb`, `8bimiptc`, `iptc`, `grctlext`, `imgdesc`, ...) and the absolute path of the stored block (an alias is reported by the name of the block) as `Location`, and accepts queries relative to the block (`/{ushort=271}`). Enumerating a metadata object lists blocks as `/name` and items as their bracketed identifier, in file order.

## Query syntax and value types

Items are addressed as `{ushort=271}` (IFD tags and the JFIF fields of `/app0`), `{ulonglong=n}` (IRB entries), `{ulong=0}` (XMP array items) and `{str=Title}` (PNG text keywords, case-insensitive). The plain item names of PNG `tEXt` keywords (`/[*]tEXt/Creation Time`) and the IPTC item names below are accepted without the data expression. Identifiers can be written in decimal or `0x` hexadecimal. An implied array block in front of an XMP property (`/xmp/<xmpalt>dc:title`, `<xmpbag>`, `<xmpseq>`) addresses the same property as without it when reading; when writing it creates the array from a string (alternative: stored as `x-default`) or a string array. The query language reference does not say what an implied block returns when read, so this part is unconfirmed. `GetQuery` returns the WIC value type of the stored data:

| Stored as | Returned |
| --- | --- |
| BYTE (1) | `byte`, `byte[]` for a count above one |
| ASCII | `string` (up to the first NUL) |
| SHORT / LONG | `ushort` / `uint`, arrays for a count above one |
| RATIONAL | `ulong` (numerator in the low half, denominator in the high half), `ulong[]` |
| SBYTE / SSHORT / SLONG | `sbyte` / `short` / `int`, arrays for a count above one |
| SRATIONAL | `long` packed the same way, `long[]` |
| FLOAT / DOUBLE | `float` / `double`, arrays for a count above one |
| UNDEFINED | `BitmapMetadataBlob`; the EXIF user comment (`{ushort=37510}`) with character code ASCII or UNICODE is returned as `string` (documented as `VT_LPWSTR`) |
| XMP text | `string`; `rdf:Alt` -> `xmpalt` block keyed by language (`x-default`), `rdf:Bag` -> `xmpbag` and `rdf:Seq` -> `xmpseq` blocks keyed `{ulong=n}`, structures -> `xmpstruct` |
| IPTC dataset | `string` (UTF-8), `string[]` when the dataset repeats; dataset 0 is `ushort` |
| GIF flags | `bool`; sizes and indexes `byte`; positions and delays `ushort`; signature, application identifier and data `byte[]` |

Arrays are returned as copies. `GetQuery` returns `null` for an absent entry, throws `NotSupportedException` for a query that does not start with `/` (and is not a policy name) and `IOException` when the first segment is not a block of the container. `ContainsQuery` returns `false` instead. `SetQuery` and `RemoveQuery` throw `InvalidOperationException` on decoder metadata. `Clone()` returns a mutable copy (`IsReadOnly` is false) that answers the same queries.

The rational note of the "Native Image Format Metadata Queries" page says the numerator is in the high 32 bits and the denominator in the low 32 bits. RPF keeps the numerator in the low half, which is how the values of native WIC are used in WPF code (`(uint)value` is the numerator); the documentation sentence could not be checked against native WIC and is treated as an error of the page. Unconfirmed.

XMP namespaces use the WIC prefixes (`dc`, `xmp`, `xmpRights`, `xmpMM`, `xmpBJ`, `photoshop`, `tiff`, `exif`, `aux`, `crs`, `Iptc4xmpCore`, `MicrosoftPhoto`); other namespaces keep the prefix written in the packet. Packets are read with `XmlReader` (DTD processing disabled, no resolver) and limited in size, depth and property count.

### IPTC item names

The IPTC block is addressed by the item names of the "Photo Metadata Policies" pages: `caption` (dataset 120), `by-line` (80), `keywords` (25), `copyright notice` (116), `originating program` (65), `date created` (55) and `time created` (60). The full application record (datasets of record 2: `object name`, `urgency`, `category`, `headline`, `credit`, `source`, `city`, `caption/abstract` and so on) is named after the IPTC-NAA information interchange model; those names beyond the seven documented ones are unconfirmed against native WIC (the IPTC overview page of the WIC documentation does not exist). The numeric form `{ushort=n}` remains accepted. Datasets 0, 200 and 201 are read and written as `ushort`, datasets 125 and 202 as `byte[]`, all others as `string` or `string[]`.

## Documentation audit

Status: "same" the documented item and type are what RPF exposes; "fixed" RPF differed and was changed; "added" RPF did not have the item; "not documented" the page does not describe the point and the earlier behaviour is kept; "unsupported" the item is documented but not provided.

| Block | Item | Documented type | RPF type | Status |
| --- | --- | --- | --- | --- |
| GIF `logscrdesc` | `Signature` | `VT_UI1 \| VT_VECTOR` | `byte[]` | same |
| | `Width`, `Height` | `VT_UI2` | `ushort` | same |
| | `GlobalColorTableFlag`, `SortFlag` | `VT_BOOL` | `bool` | same |
| | `ColorResolution`, `GlobalColorTableSize` | `VT_UI1` | `byte`, the raw three-bit field | same; the meaning of the value (field or count) is not documented |
| | `BackgroundColorIndex`, `PixelAspectRatio` | `VT_UI1` | `byte` | same |
| | writing | not stated | `BackgroundColorIndex`, `PixelAspectRatio`, `ColorResolution` and `SortFlag` are written by the encoder and the in-place writer; size and color table fields are derived or rejected | added |
| GIF `commentext` | repeated block, `TextEntry` | block, `VT_LPSTR` | `string` per block, `/[n]commentext` | fixed (only the first comment was exposed) |
| GIF `appext` | repeated block, `Application`, `Data` | block, `VT_UI1 \| VT_VECTOR` | `byte[]` | same |
| GIF `grctlext` | `Disposal`, `TransparentColorIndex` | `VT_UI1` | `byte` | same |
| | `UserInputFlag`, `TransparencyFlag` | `VT_BOOL` | `bool` | same |
| | `Delay` | `VT_UI2` | `ushort` | same |
| GIF `imgdesc` | `Left`, `Top`, `Width`, `Height` | `VT_UI2` | `ushort` | same |
| | `LocalColorTableFlag`, `InterlaceFlag`, `SortFlag` | `VT_BOOL` | `bool` | same |
| | `LocalColorTableSize` | `VT_UI1` | `byte`, the raw three-bit field | same; meaning not documented |
| GIF | plain text extension `/plaintext` (`Left`, `Top`, `Width`, `Height` as `ushort`; `CellWidth`, `CellHeight`, `ForegroundColorIndex`, `BackgroundColorIndex` as `byte`; `TextEntry` as `string`) | not in the tables | block, names chosen by RPF | added (read, written by the GIF encoder and rewritten in place) |
| PNG `tEXt` | `/tEXt/{str=*}`, `/[*]tEXt/{plain keyword}` | `VT_LPSTR` | `string` (Latin-1), grouped in one block | same / added (plain keyword and `[*]`) |
| | `/[*]tEXt/Keyword` (query language sample only) | not in the table | `string`, the keyword of the entry; set renames a block with one entry | added (read and rename) |
| PNG `iTXt` | `Keyword` | `VT_LPSTR` | `string` | fixed (was `/iTXt/{str=keyword}` in one block) |
| | `CompressionFlag` | `VT_UI1` | `byte` | fixed |
| | `LanguageTag` | `LPSTR` | `string` | fixed |
| | `TranslatedKeyword`, `TextEntry` | `LPWSTR` | `string` | fixed |
| | compressed text | flag documented | inflated (zlib, at most 32 MiB) | added |
| PNG `gAMA`, `cHRM`, `sRGB`, `tIME` | `ImageGamma`, `WhitePointX` .. `BlueY` | `VT_UI4` | `uint` | same |
| | `RenderingIntent`, `Month`, `Day`, `Hour`, `Minute`, `Second` | `VT_UI1` | `byte` | same |
| | `Year` | `VT_UI2` | `ushort` | same |
| PNG `bKGD` | `BackgroundColor` | `VT_UI1`, `VT_UI2` or `VT_UI2 \| VT_VECTOR` | palette index `byte`, gray `ushort`, truecolor `ushort[3]` | fixed (truecolor was a packed `uint` of the high bytes) |
| PNG `hIST` | `Frequencies` | `VT_VECTOR \| VT_UI2` | `ushort[]` | same; also written, for a palette image whose palette has as many entries as the vector (see Writing) |
| PNG `iCCP` | `ProfileName` | `VT_LPSTR` | `string` | added |
| | `ProfileData` | `VT_VECTOR \| VT_UI1` | `byte[]`, inflated | added |
| PNG `zTXt` | `Keyword`, `TextEntry` (inflated, Latin-1) | not in the tables | `string`, one block per chunk | added (RPF names; written, and rewritten in place) |
| PNG `pHYs` | `PixelsPerUnitX`, `PixelsPerUnitY` (`uint`), `UnitSpecifier` (`byte`) | not in the tables | as listed | added (RPF names; replaces the encoder's own chunk when written) |
| PNG `sPLT` | `PaletteName` (`string`), `SampleDepth` (`byte`), `Entries` (`byte[]`) | not in the tables | as listed | added (RPF names; written and rewritten in place) |
| TIFF `/ifd` | `/ifd/{ushort=*}` | variable | stored type | same |
| | `/ifd/thumb` = `{ushort=330}` | block | block read from the first sub-directory offset of tag 330, format `ifd` | added (read, and written by the TIFF encoder from `BitmapFrame.Thumbnail` and the block; see Writing) |
| | `/ifd/xmp` = `{ushort=700}` | block | block, alias accepted | added (alias) |
| | `/ifd/exif` = `{ushort=34665}`, `/ifd/gps` = `{ushort=34853}`, `/ifd/exif/interop` = `{ushort=40965}` | block | block, alias accepted | added (alias) |
| | `/ifd/iptc` = `{ushort=33723}` | block | block, alias accepted, bytes or LONG values | added (alias, LONG storage) |
| | `/ifd/iptc/{str=*}` | variable | `string` / `string[]`, by name or dataset | fixed (was only by dataset) |
| | `/ifd/irb/8bimiptc/iptc`, `/ifd/irb/8bimResInfo` | block | block, read from the Photoshop resources of tag 34377 | added (the encoder writes tag 34377 from `/ifd/irb`) |
| JPEG `/app0` | `{ushort=0}` Version | `VT_UI2` | `ushort` | added |
| | `{ushort=1}` Units, `{ushort=4}` Xthumbnail, `{ushort=5}` Ythumbnail | `VT_UI1` | `byte` | added |
| | `{ushort=2}` DpiX, `{ushort=3}` DpiY | `VT_UI2` | `ushort` | added |
| | `{ushort=6}` ThumbnailData | `VT_BLOB` | `BitmapMetadataBlob`, only when the JFIF thumbnail is present | added |
| JPEG `/app1` | `/app1/ifd` = `/app1/{ushort=0}`, `/app1/thumb` = `/app1/{ushort=1}` | block | block, alias accepted | added (alias) |
| | `/app1/ifd/exif` = `{ushort=34665}` | block | block, alias accepted | added (alias) |
| JPEG `/app13` | `/app13/irb` = `/app13/{ushort=0}` | block | block, alias accepted | added (alias) |
| | `/app13/irb/8bimiptc` = `{ulonglong=61857348781060}` | block | block, alias accepted | added (alias) |
| | `/app13/irb/8bimiptc/iptc/{str=*}` | variable | by name or dataset | fixed |
| | `8bimResInfo`: `PString` | `VT_LPSTR` | `string` | added |
| | `HResolution`, `VResolution` | `VT_UI4` | `uint` | added |
| | `WidthUnit`, `HeightUnit`, `HResolutionUnit`, `VResolutionUnit` | `VT_UI2` | `ushort` | added |
| | `/app13/irb/{ulonglong=n}/{}` | `VT_BLOB` | `BitmapMetadataBlob` | added |
| JPEG `/com` | `TextEntry` | `LPSTR` | `string` | same |
| JPEG `/luminance`, `/chrominance` | `TableEntry` | `VT_UI1 \| VT_VECTOR` | `byte[]` of the 64 entries as stored (8-bit tables only) | added; the entry order is not documented. The JPEG codec page lists `Luminance` and `Chrominance` as encoder options (64 entries, `VT_UI4` array), not as metadata that can be written |
| JPEG | `/xmp` | block | block | same |
| JPEG | root alias `/ifd`, `/exif` for `/app1/ifd` | not documented | none: the full path is required | not documented |
| IFD items | ImageWidth .. StripOffsets | `VT_UI2`, `VT_UI4`, vectors, `VT_UI8` for rationals, `VT_LPSTR` for text | the stored type of the file | same |
| EXIF items | blobs (`ExifVersion`, `MakerNote`, `OECF`, ...) | `VT_BLOB` | `BitmapMetadataBlob` | same |
| | `UserComment` | `VT_LPWSTR` | `string` for the ASCII and UNICODE character codes, otherwise a blob | fixed |
| | rationals (`ExposureTime`, `FNumber`, ...) | `VT_UI8` / `VT_I8` | `ulong` / `long` | same; see the numerator note above |
| GPS items | `GPSVersionID` | `VT_VECTOR \| VT_UI1` | `byte[]` | same |
| | `GPSAltitudeRef` | `VT_UI1` | `byte` | same |
| | `GPSLatitude`, `GPSLongitude`, `GPSTimeStamp` | `VT_VECTOR \| VT_UI8` | `ulong[]` | same |
| | reference items | `VT_LPSTR` | `string` | same |

## Policy properties

`Title`, `Subject`, `Comment`, `Author`, `Keywords`, `Copyright`, `ApplicationName`, `CameraManufacturer`, `CameraModel`, `DateTaken` and `Rating` (and the `System.*` policy names through `GetQuery`, `SetQuery`, `RemoveQuery` and `ContainsQuery`) read and write the ordered path lists of the property pages. The lists are stored verbatim in `MetadataPolicyPaths` (one `container|policy|kind|path` line per path, in the order of the pages) and the test table of `BitmapMetadataPolicyPathTests` repeats them, so a change is noticed.

- Reading takes the first read path that has a usable value. `System.Keywords` merges the values of every read path, in path order and without repeats ("Values from different schemas are merged"). Every other policy is "reconciled" on the pages; RPF reads the first usable value.
- Writing stores the value at every write path, in the listed order. A text policy stores UTF-16 bytes with a terminating NUL at the Windows XP tags (`{ushort=40091}` to `{ushort=40095}`, `{ushort=18247}`), the text elsewhere. List policies (`System.Author`, `System.Keywords`) store a string array at XMP bags and sequences and IPTC items, and the items joined with `;` at the XP tags, `{ushort=315}` and plain XMP properties. A date is stored as `yyyy:MM:dd HH:mm:ss` (EXIF), `yyyy-MM-ddTHH:mm:ss` (XMP), `yyyyMMdd` (IPTC date created) and an RFC 1123 UTC date (PNG `Creation Time`). A rating is a `ushort` at tags and the decimal text in XMP. The IPTC `time created` item and the EXIF sub-second tags are only in the remove lists.
- Removing (`RemoveQuery("System.Title")`) removes every remove path.
- Output types follow the pages: text `string`; `System.Author` and `System.Keywords` `string[]`; `System.Photo.DateTaken` `FILETIME` (EXIF, IPTC and XMP dates without a zone are local time; a date with a zone is converted); `System.SimpleRating` (0 to 5) and `System.Rating` (0 to 99) `uint`. `BitmapMetadata.Rating` uses `System.SimpleRating`. A value of the wrong type throws `ArgumentException`.
- JPEG and TIFF have lists for every policy. PNG has the documented `System.Photo.DateTaken` list only (`/[*]tEXt/Creation Time`); reading any other policy from a PNG returns `null` (and `ContainsQuery` is false), writing or removing one throws `NotSupportedException`. GIF has no policy list and throws `NotSupportedException` for every policy. What native WIC does for a policy that the pages do not list for a container is not documented; the null result for reading matches the existing oracle test `UnsetCommonPropertiesUseWpfDefaults`.
- The Photoshop resource paths of the TIFF lists (`/ifd/irb/8bimiptc/iptc/...`) are written to tag 34377 by the TIFF encoder; the `/ifd/iptc/...` paths are written to tag 33723.
- `System.Title` reads and writes `dc:description` and the EXIF user comment paths as the page lists them; the policies `System.Subject` and `System.Title` therefore overlap on the image description tag (270).

## Not supported

- The IPTC names beyond the seven that the policy pages use are unconfirmed, and repeated frame-level application extensions and JPEG `/ifd`, `/exif` aliases of the full path are not documented and not provided. Extended XMP, ICC, `/app14` and other segments are not exposed.
- Other PNG chunks are not in the documentation and are not exposed. The names of `zTXt`, `pHYs`, `sPLT` and GIF `/plaintext` items are chosen by RPF.
- `BitmapFrame.Thumbnail` of a decoded TIFF frame is the image of the thumbnail directory that the frame points to with tag 330 (the decoded `/ifd/{ushort=330}` block with format `sub`, which the TIFF encoder writes from `BitmapFrame.Thumbnail`), decoded by the host as an uncompressed or compressed strip image; a frame without that directory, or whose directory holds no decodable image, has `null`. Windows WPF 11.0.0 native observations confirm tag 330 for the tested fixtures. The name `/ifd/thumb` accepts an explicit `ifd` block on insertion, but reads return null; use the numeric tag for nested reads and writes. Direct nested writes through the name throw `NotSupportedException`.
- GIF frames are numbered by image descriptor, so a host that returns a different number of frames than the file has image descriptors gets no metadata for the extra frames.
- Decoder-level metadata is provided for GIF only; BMP, ICO, JPEG, PNG, TIFF and WMP decoders return `null` from `BitmapDecoder.Metadata`, as the "IWICBitmapDecoder::GetMetadataQueryReader" page says that GIF is the only Windows format with container-level metadata (WPF turns the unsupported-operation code into `null`).
- `IsFixedSize` is true only for the metadata of a TIFF decoder frame and of a TIFF encoder, as in WPF; nested blocks and constructed metadata report false and clones copy the flag.
- Writing: the JPEG quantization tables (the "JPEG Format Overview" page lists `Luminance` and `Chrominance` as encoder options of the codec, not as writable metadata; RPF's JPEG encoder has only `QualityLevel`, so `luminance` and `chrominance` stay read only and the JPEG encoder ignores them), the JPEG thumbnail image, and unknown XMP namespaces (a property whose prefix is not in the list above is skipped when writing) are not written. A WMP (JPEG XR) file cannot be written in place: no WMP metadata reader exists, so the in-place writer of a WMP decoder throws `NotSupportedException` like BMP and ICO.

## Writing

`new BitmapMetadata("jpg")`, `("tiff")`, `("png")` and the nested formats (`ifd`, `exif`, `gps`, `xmp`, `iptc`, `app1`, `irb`, `8bimiptc`, `tEXt`, `xmpalt`, `xmpbag`, `xmpseq`) are mutable block trees. `SetQuery` creates the blocks on the way (`/app1/ifd/exif/{ushort=36867}` creates `app1`, `ifd` and `exif`), stores typed values (`string`, `byte`, `sbyte`, `ushort`, `short`, `uint`, `int`, `ulong`, `long`, `float`, `double`, `bool`, their arrays, `string[]` and `BitmapMetadataBlob`; XMP stores `string` only, or a `string[]` through an implied array block), accepts a `BitmapMetadata` as a block value (copied) and `SetQuery("/", other)` replaces the content. Aliases (`/app1/{ushort=0}`) and IPTC item names write the named block or dataset. Unknown first segments throw `IOException`, an unsupported value type `ArgumentException`, a relative path `NotSupportedException`. `RemoveQuery` ignores absent entries. Nested views returned by `GetQuery` write through to their parent. `Clone()` of decoder metadata is mutable and independent. The error types for invalid writes are reconstructed, not observed on Windows. The constructed `gif` metadata accepts the documented fields of `grctlext`, `imgdesc`, `logscrdesc` (`Signature` of six bytes, `Width`, `Height`, `GlobalColorTableFlag`, `ColorResolution`, `SortFlag`, `GlobalColorTableSize`, `BackgroundColorIndex`, `PixelAspectRatio`), `commentext` and `appext`.

Encoders embed `BitmapFrame.Metadata` of the frames they save (the metadata of a different container is translated where the blocks are shared):

| Encoder | Written | Not written |
| --- | --- | --- |
| JPEG | APP1 EXIF (`/app1/ifd` with `exif`, `gps`, `interop`, plus `/app1/thumb` as IFD1 entries), APP1 XMP (2048 bytes of padding), APP13 IPTC, COM; inserted after the JFIF segment | a payload above 65533 bytes is dropped silently; no thumbnail image; the quantization tables are not written (the encoder builds them from `QualityLevel`); `/app0` fields replace the JFIF segment and `/app13/irb` writes the `8bimiptc` IPTC resource, the `8bimResInfo` resolution and blob resources |
| TIFF | the directory tags (little-endian), EXIF/GPS/interop sub-directories, XMP (tag 700) and IPTC (tag 33723) and Photoshop resources (tag 34377, from `/ifd/irb`) of each frame; a string at the user comment tag is stored as a UNICODE user comment; the thumbnail of `BitmapFrame.Thumbnail` is written as an uncompressed sub-directory with its own strips, reached by tag 330 (SubIFDs), and the tags of `/ifd/thumb` are added to it | tags the encoder writes itself (dimensions, compression, strip data, resolution) are not overridden, in the thumbnail directory too; WIC documents neither the layout of a TIFF thumbnail nor how the TIFF codec stores `SetThumbnail`, so tag 330 is an RPF choice that the RPF reader reads back |
| PNG | `tEXt` text (non-Latin-1 values are written as `iTXt`), one `iTXt` chunk per `iTXt` block (compressed when `CompressionFlag` is not zero), `iCCP`, `pHYs` (replaces the encoder's own chunk), `zTXt` (an entry that is not Latin-1 becomes a compressed `iTXt`), `sPLT`, `gAMA`, `cHRM` (all eight values), `sRGB`, `tIME` (all six values), `bKGD` (truecolor `ushort[3]` for the truecolor images the encoder writes; placed before the image data), XMP as `iTXt`, `hIST` (after `PLTE`, only for a palette image and only when `Frequencies` is a `ushort[]` with one value per palette entry; the encoder writes `Indexed1`, `Indexed2`, `Indexed4` and `Indexed8` sources with a palette as palette images, with `PLTE` and a `tRNS` chunk for transparent entries) | `hIST` of a truecolor image (it has no palette) |
| GIF | per frame `Delay`, `Disposal`, `UserInputFlag` of `/grctlext`; container `/logscrdesc` `BackgroundColorIndex`, `PixelAspectRatio`, `ColorResolution`, `SortFlag`; `/commentext/TextEntry` (every comment block) and `/appext` (from `BitmapEncoder.Metadata`) | `logscrdesc` size and color table fields, `imgdesc`, transparency fields (derived from the pixels) |

`BitmapEncoder.Metadata` is used by the GIF encoder only. The TIFF encoder writes correct next-directory offsets for multi-frame files.

### Padding

The "Overview of Reading and Writing Image Metadata" page (section "Adding Padding to Metadata Blocks") adds padding with a `VT_UI4` value, the number of padding bytes, at `/app1/ifd/PaddingSchema:Padding` (JPEG) or `/ifd/PaddingSchema:Padding` (TIFF), the same name below `exif` and `gps`, and at `/xmp/PaddingSchema:Padding` (JPEG) or `/ifd/xmp/PaddingSchema:Padding` (TIFF). RPF accepts these queries (the name is matched ignoring case, because the page's sample spells it `padding`) on `ifd`, `exif`, `gps` and `xmp` blocks, and only with a `uint`; other types throw `ArgumentException`. The encoders write the padding as follows; the file representation is not documented and is an RPF choice:

| Block | Representation |
| --- | --- |
| `ifd`, `exif`, `gps` (JPEG APP1 and TIFF) | an UNDEFINED entry with tag 0xEA1C (59932) whose value points at that many zero bytes directly after the next-directory field of the directory. Readers that do not know the tag see an unknown entry; RPF's reader exposes it as `{ushort=59932}` |
| `xmp` | that many spaces before the packet trailer (2048 when no padding is set) |

An in-place save of a JPEG EXIF segment re-serializes the structure without the padding entry and fits it into the capacity of the existing segment, so the padding is the room for new entries. The padding entry is not part of the metadata that the in-place save compares.

## In-place writer

`BitmapDecoder.CreateInPlaceBitmapMetadataWriter()` and `BitmapFrame.CreateInPlaceBitmapMetadataWriter()` return a writer that starts with a copy of the frame metadata (the decoder-level writer of a GIF starts with the container metadata). The decoder keeps the stream when it is writable and seekable and the cache option is not `OnLoad`. `TrySave()` re-serializes the changed blocks and overwrites the existing bytes without changing the file length. It returns `true` when every change fits the space of the existing data, and `false`, leaving the stream untouched, when a change does not fit or addresses a block or entry that the file does not have. After a successful save the writer keeps working: a later `TrySave()` compares with the new file content. `TrySave` throws `ObjectDisposedException` once the stream is closed. The writer cannot be cloned. PNG, TIFF and GIF re-read the edited bytes with its own metadata reader and saves only when the result equals the edited metadata.

The showcase's inspection gallery edits an existing PNG title from `Pending` to `Checked`, JPEG and TIFF EXIF camera manufacturers from `Contoso` to `Nexus01`, and a GIF frame delay from 100 to 200 milliseconds in writable memory streams, then reopens each frame. The Fedora 45 gallery smoke test verifies the saved values, unchanged stream lengths and unchanged decoded pixels. The Windows WPF showcase cross-builds, but the in-place workflows have not been run on Windows.

| Format | What is rewritten |
| --- | --- |
| JPEG | EXIF, XMP, IPTC and comment segments; EXIF, IPTC and comment are zero-padded, XMP uses the padding inside the packet; a block removed from the writer is written as an empty block. The JFIF segment (`/app0`) and the Photoshop resources are rewritten when the new bytes fit; the quantization tables are not written: a new, removed or changed `luminance` or `chrominance` block fails the save and an unchanged one does not. A removed `/app0` block fails the save. New EXIF entries are added when the EXIF segment has room (padding) |
| PNG | `tEXt` text of an existing keyword, the n-th `iTXt` block (its fields are rebuilt; compressed text is deflated again), the XMP `iTXt` packet (re-padded to the size of the chunk), `gAMA`, `cHRM`, `sRGB`, `tIME`, `bKGD` and `hIST`. A chunk that becomes shorter is followed by a private ancillary padding chunk (`rpAd`) so that the length is unchanged; a gap of one to eleven bytes cannot be filled and the save returns `false`. A removed text entry or block becomes a padding chunk. CRCs are recomputed. A non-Latin-1 value in a `tEXt` entry is rejected. `iCCP` is deflated again, and `zTXt`, `sPLT` and `pHYs` are rewritten the same way |
| TIFF | the entries of the directory of the frame and of its EXIF, GPS and interoperability directories. A new value may have another type if it fits the old value space (four bytes inline, or the old external length); the old external location is reused. A removed entry is taken out of the directory (the entries move up and the next-directory offset moves with them; the value data stays as unused bytes). The XMP packet of tag 700 is re-padded to its size and the IPTC records of tag 33723 are zero-padded. Offsets of other data stay valid because nothing moves. Both byte orders are supported. An added entry is possible when the directory carries the padding entry (tag 0xEA1C) directly after its next-directory field: the entries, the moved next-directory field and the values that do not fit inline are taken from the padding, and the padding entry shrinks; without padding or with too little the save returns `false` |
| GIF | frame: the graphics control extension fields and the position (`Left`, `Top`) of the image; container: `ColorResolution`, `SortFlag`, `BackgroundColorIndex` and `PixelAspectRatio` of the logical screen, the first comment extension, application extensions (`Application` of 11 bytes and `Data`). A shorter comment or application block is followed by filler extensions (label 0xFC, which decoders skip); a gap of one, two or four bytes cannot be filled and the save returns `false`. The logical screen size is rewritten; the first plain text extension and the following ones (`plaintext`, `plaintext[1]`, ...; `Left`, `Top`, `Width`, `Height`, `CellWidth`, `CellHeight`, `ForegroundColorIndex`, `BackgroundColorIndex` and `TextEntry`, rewritten the same way as a comment); changes of the global color table flag or size (they fix the layout of the file), the image size, interlace flag or color table fields of an image are rejected. A removed comment, application or plain text block becomes filler |

Creation throws `InvalidOperationException` when the stream is read-only, not seekable or the decoder was opened with `OnLoad`, and `NotSupportedException` for BMP, ICO, WMP and other formats.

### Fast metadata encoding and the padding gaps

The "IWICFastMetadataEncoder" page says that only the IFD, Exif, XMP and GPS handlers support fast metadata encoding, and "Overview of Reading and Writing Image Metadata" says the encoding fails when the padding of the block is too small, and that padding is added by re-encoding. RPF follows this where the file has a place for it, case by case:

| Case | WIC documentation | RPF |
| --- | --- | --- |
| Change an existing IFD, Exif, GPS or XMP value that fits the existing space | supported | `true` |
| Add an entry to an IFD, Exif or GPS block with enough padding | supported | `true` for JPEG EXIF and TIFF directories (tag 0xEA1C padding) |
| Add an entry without padding, or with less padding than the entry needs (12 bytes plus an external value) | the fast encoder fails | `false`, file unchanged |
| Add an XMP property | supported while the packet padding holds it | `true` while the packet has spaces to take it, else `false` |
| Add an EXIF, XMP or comment block to a JPEG file that has no segment for it | not documented | `false` |
| JFIF (`/app0`), Photoshop resources, `tEXt`, `iTXt`, `zTXt`, `sPLT`, `pHYs`, GIF and PNG chunks | not in the list of formats that support fast encoding | rewritten when the new bytes fit: an RPF extension |
| Remove the JFIF block | not documented | `false` |
| Change a JPEG quantization table | not documented (the tables are image data) | `false` |
| PNG: a chunk becomes 1 to 11 bytes shorter | not documented (PNG has no padding concept) | `false`: a padding chunk takes 12 bytes |
| GIF: an extension becomes 1, 2 or 4 bytes shorter | not documented | `false`: filler extensions cannot fill these gaps |
| BMP, ICO | no metadata handler for fast encoding | `NotSupportedException` at creation |
| WMP | JPEG XR metadata queries are listed for padding; the page does not describe fast encoding for it | `NotSupportedException` at creation: RPF has no WMP metadata reader or container writer |

Repeated chunks or blocks beyond the first (a second chunk of the same PNG keyword, a second `gAMA`, a second GIF comment) are not addressable by the in-place writer and stay unchanged. Unconfirmed: the padding chunk and filler extension are RPF conventions; native WIC does not use them.

## Codec information and stream lifetime

`BitmapDecoder.CodecInfo` and `BitmapEncoder.CodecInfo` return the built-in codec values (`BuiltInBitmapCodecInfo`, covered by `BitmapCodecInfoContractTests`). Decoders read the stream to the end at creation, so every cache option tolerates a closed stream; WPF behavior for `Default` and `OnDemand` with a closed stream is not settled by the WPF sources and is not implemented. Frames are decoded when first read unless the cache option is `OnLoad` without `DelayCreation`; see `docs/bitmap-decoder-options.md`. `BitmapDecoder.Create` does not throw `NotSupportedException` for data it cannot identify because the host decoder may support more formats (for example WebP).

The metadata read, query, policy, write and in-place tests also run in a [Native AOT fixture](../validation/BitmapMetadataAot/README.md), including the XMP `XmlReader` and `XmlWriter` paths. It publishes without trim or AOT warnings and passes on Linux x64 (Windows and macOS were not tested). The fixture was last published before the documented-block changes described here; the coordinator republishes it.

Verified on Linux. Not verified on Windows or macOS.
