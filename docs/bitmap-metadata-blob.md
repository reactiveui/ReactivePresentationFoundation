# Bitmap metadata blobs

> **Status:** `System.Windows.Media.Imaging.BitmapMetadataBlob` is a bounded accepted passive `PresentationCore` contract in technical commit `710aa81928a6fb5f3588e46781d2b80d6a82dbbf`. It retains an opaque `byte[]` by reference and returns a fresh shallow clone of the array's current contents. This slice does not parse, validate, produce, attach, or write image metadata.

Construct a blob from metadata bytes and request an isolated snapshot when a consumer needs the value:

```csharp
using System.Windows.Media.Imaging;

byte[] source = [0x49, 0x49, 0x2A, 0x00];
var blob = new BitmapMetadataBlob(source);

byte[] first = blob.GetBlobValue();
byte[] second = blob.GetBlobValue();

Console.WriteLine(ReferenceEquals(source, first)); // False
Console.WriteLine(ReferenceEquals(first, second)); // False
```

The constructor does not copy the input. It stores the exact array reference, so later changes through that original reference become the contents cloned by the next `GetBlobValue()` call:

```csharp
source[2] = 0x2B;
byte[] current = blob.GetBlobValue();
Console.WriteLine(current[2]); // 43
```

Changing a returned array does not change the stored array. Each call clones the current stored array independently, including when the stored array has length zero.

## Null and identity behavior

The WPF contract is nullable-oblivious. Construction accepts and stores `null` without an explicit guard. The failure is deferred until `GetBlobValue()` tries to call `Clone()` on the stored value, at which point it throws `NullReferenceException`.

RPF also matches the WPF runtime's internal identity boundary. `InternalGetBlobValue()` returns the exact stored reference, including `null`; it does not clone. That method is internal to `PresentationCore` and is not a supported public application API.

The class is public, inheritable, and derives directly from `object`. It has no properties, events, interfaces, public setters, length member, equality override, or serialization API. `GetBlobValue()` is public and nonvirtual. The private `_blob` field is mutable rather than `readonly`, matching the selected WPF runtime metadata, although this slice exposes no method that replaces the field after construction.

## Exact metadata and IL boundary

The official WPF 10.0.13 reference surface contains exactly two public rows: `BitmapMetadataBlob(byte[] blob)` and `byte[] GetBlobValue()`. The reference assembly has no implementation field or internal getter. The pinned WPF runtime and source establish the implementation-only shape: one private mutable `byte[] _blob` field and the internal `byte[] InternalGetBlobValue()` method.

The normalized selected runtime profile matches the candidate on all four target frameworks. The constructor calls `object..ctor`, then stores the supplied array directly. `GetBlobValue()` loads `_blob`, calls `System.Array.Clone`, casts the result to `byte[]`, and returns it. `InternalGetBlobValue()` loads and returns `_blob`. This exactness claim is limited to the selected type metadata and these three managed method bodies; it does not extend to unrelated `PresentationCore` metadata or imaging implementations.

## Validation, delivery, and limits

Strict `RPF.PresentationCore` owner builds pass for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The four focused cases pass on every target, for 16/16 executions. Four source callers and four official-reference compilations pass. The strict main-project matrix passes all four targets with zero warnings, zero errors, no warnings-as-errors exemption, and 16/16 filtered test executions.

Whole-file production coverage is 5/5 executable lines (100%); there are no executable branch points, so branch coverage is N/A. Both the zero-hit and removed-class negative controls fail the coverage gate as intended, and all 14 source mutations are rejected. The new validation tools reach 282/283 executable lines (99.65%) and 155/156 branches (99.36%), above the separate 98% thresholds. The dated dossier and machine manifest retain the exact percentages.

The exact seven-package closure, four `BitmapMetadataBlob` package callers, four `PresentationFramework` regression callers, official-reference-compiled .NET 10 runtime replay against the package, and the missing-dependency negative all pass. See the [dated validation dossier](validation/bitmap-metadata-blob-2026-10-20/README.md) and [machine-readable manifest](validation/bitmap-metadata-blob-2026-10-20/manifest.json).

This accepted slice is an opaque managed byte carrier. It does not supply `BitmapMetadata`, `InPlaceBitmapMetadataWriter`, metadata query readers or writers, container-format interpretation, EXIF/IPTC/XMP validation, decoder or encoder integration, `BitmapFrame` ownership, WIC/native interop, image loading or saving, rendering, Windows execution evidence, or complete WPF imaging parity. The frozen machine-readable parity inventories still record this type as absent because they are dated historical snapshots and were not regenerated for this documentation follow-up.
