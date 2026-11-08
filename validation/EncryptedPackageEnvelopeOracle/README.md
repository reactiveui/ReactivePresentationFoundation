# Native encrypted-envelope probe oracle

This project runs only on Windows against native Microsoft.WindowsDesktop.App 10.0.13. Roll-forward is disabled. It references no RPF product assembly.

Run from the repository root:

```powershell
dotnet run --project validation/EncryptedPackageEnvelopeOracle -c Release -- --disable-logo
```

On 2026-11-08 all 169 TUnit cases passed on Windows x64, including linked portable contract cases and native observation and fixture tests. The oracle requires Windows. The Mtpunittestmcp class query found no native `EncryptedPackageEnvelope` instrumentation in the existing coverage report.

## Independent fixtures

`EnvelopeOracleTests.Inspect` invokes native WPF's internal `StorageRoot.CreateOnStream(Stream, FileMode.Create)` through reflection, then creates streams/storages using native `StorageInfo`. It closes the native storage before collecting its bytes. No RPF storage writer is used.

WPF's public `CreateStream` rejects the reserved name `EncryptedPackage`. The generator creates the equal-length neutral name `EncryptedPackagx` (and lowercase variant), then changes the last UTF-16 directory character from `x` to `e`. All compound structure, FAT and directory allocation comes from native Windows OLE. The root storage and nested stream variants receive the same rename. The root marker fixture also includes an unrelated native Unrelated/Child subtree. This reflection/rename mechanism is validation-only and makes no AOT claim.

The run regenerates `bin/Release/net10.0-windows/fixtures/*.ole`, including the five independent native fixtures. Additional malformed fixtures are truncations or a sector-shift mutation of the native root fixture. Nineteen `*-observations.txt` reports and one `callback-trace.txt` report are generated beside the executable. The linked portable tests separately construct their own minimal OLE fixtures; those also pass the native oracle.

## Opening and closing

`EnvelopeOracleTests.Open.cs` creates native fixtures with zero, one, or two rights-management transform instances. It defines the transform metadata and marker mapping through the native data-space manager. A single mapped transform lets WPF open the envelope without a license or crypto provider. Fifteen TUnit cases cover the following behavior.

- Open parses a malformed data-space map before checking whether the root marker exists. With valid metadata, a nested marker or a root storage with the marker name fails the root stream check. A root marker requires exactly one mapped rights-management transform.
- Stream open derives `FileOpenAccess` from `CanWrite`, accepts a nonzero initial position, and leaves the caller's stream open after successful or failed open and repeated close and disposal. A noncompound empty stream produces `IOException` with inner `COMException` `0x80030050`.
- The envelope returns stable `StorageInfo`, `PackageProperties`, and `RightsManagementInformation` objects. Root stream enumeration includes the encrypted marker alongside ordinary streams. Flush works before and after `GetPackage` fails with `InvalidOperationException` because the transform has no provider. Close invalidates the envelope and its cached storage and package properties.
- The opened marker's stream reports `RightsManagement` and `NotCompressed`. A `Visible` stream mapped to the compression-only `Plain` data space reports `None` and `Maximum`. Rewriting a later `vISIBLx` map reference to `vISIBLE` makes the `Protected` mapping take precedence, and the same stream then reports `RightsManagement` and `NotCompressed`.
- A corrupt child directory pointer on an unrelated root storage does not prevent open, root lookup, flush, or close. Looking up the unrelated storage succeeds. Enumerating its child streams throws `COMException` with HRESULT `0x80030109`.
- A one-byte unrelated root stream with a start mini-sector of `int.MaxValue` leaves envelope open, root stream lookup and enumeration, and the unrelated stream's `GetStream` and `Length` usable. Reading one byte throws `COMException`. Flush succeeds before and after the read failure, and close leaves the caller stream readable. The fixture preserves the root mini-stream container that holds the rights-management metadata.
- The default file open is exclusive and read/write. A title written before flush and close is visible on reopening with explicit read access. A missing file gives `FileNotFoundException`. A missing parent directory gives `IOException` with inner `COMException` `0x80030003`.

## Observations

| Input | Native result |
|---|---|
| Empty root stream `EncryptedPackage`, including lowercase | true |
| Empty compound file; root storage marker; nested marker stream | false |
| Read-only seekable stream | accepted; left open |
| Valid native fixture with initial stream position 17 | position ignored; final position 1536; left open |
| Noncompound zero bytes of length 0,1,7,8,511,512,1024 | false; final position min(length,512) |
| Valid fixture truncated to 8 or 511 bytes | false |
| Valid fixture truncated to 512,1024,1535 bytes | IOException, inner COMException 0x80030109 |
| Major-version byte26 or byte-order byte28 set to zero | true |
| Sector-shift byte30 set to zero | IOException, inner COMException 0x80030109 |
| Null stream | ArgumentNullException, parameter stream |
| Null filename | ArgumentNullException, parameter fileName |
| Empty filename | ArgumentException, parameter Path |
| Missing filename | FileNotFoundException |
| Unreadable or disposed stream | ArgumentException, no parameter name |
| Nonseekable stream | NotSupportedException |

The string overload's malformed compound IOException message is `Cannot open specified package file.` The stream overload's message is `Cannot create package on stream.` Both outer exceptions have HRESULT 0x80131620.

Read/Seek callbacks throwing InvalidOperationException, IOException or NotSupportedException are wrapped as IOException (0x80131620), with inner COMException retaining the original HRESULT (0x80131509, 0x80131620 or 0x80131515 respectively) and message `Compound File API failure.` This applies both before and after the header is read. Late callback failures leave the stream open at position512. The stream capability messages are `Cannot create StorageRoot on a nonreadable stream.` and `Streams for exposure as ILockBytes must be seekable.`

These observations establish detection behavior only. They do not establish encryption/decryption, rights-management, envelope lifecycle, full type parity, or Native AOT support.

`DeferredContentValidation` additionally confirms native detection does not open marker contents: marker size1 with start=-2 and root mini-stream size0 returns true, as does marker size0 with start=int.MaxValue. An unrelated root storage with child=int.MaxValue returns false when no root marker exists, and true when the independent root marker exists. In both cases the invalid nested child is ignored. However inconsistent miniFAT header metadata is validated at open: first-miniFAT-sector=1/count0, first=-2/count1, and first=int.MaxValue/count1 all throw the stream IOException with inner COMException0x80030109. Portable probe tests were not modified for these observations.


`TrailingBytes` confirms a complete1536-byte native fixture remains detectable when unused trailing bytes extend the file to1537,1538 or2047 bytes. Truncating it to1535 bytes throws IOException with inner COMException0x80030109. Total file length need not be sector-aligned; truncating a referenced sector is rejected.


`MiniFatDeclarations` confirms count0 accepts absent first-miniFAT-sector values -1 and -2, but rejects -3,-4 and0 with IOException/innerCOM0x80030109. Appending a real one-sector miniFAT chain (all FREE entries, FAT chain terminated with -2) returns true with declared count1 or count2; declared count0 throws. A declaration larger than the actual chain is therefore tolerated for this marker-only operation. Trailing-byte positive probes finish at position1536; truncated1535 finishes at1535.

`ShortReads` confirms native reads exactly512 bytes per callback and does not retry positive short reads. Maximum1/16/256/511 bytes per read gives false at the corresponding position on the header. Full header reads followed by those short sector reads throw IOException with innerCOM0x80030109 at positions513/528/768/1023. Maximum512 succeeds at1536. `CallbackTrace` records successful sequence Seek0/Read512, Seek0/Read512 again, Seek512/Read512, Seek1024/Read512. Native calls neither Position getter nor setter. If only the first callback returns512 and the next returns16, the second header read returns false at position16.

`UnrelatedDirectoryMetadata` mutates the native Unrelated storage directory entry while retaining a valid root marker. Odd name length3, excessive length66, missing UTF16 terminator, type255 and left-sibling selfcycle each return true. Right-sibling selfcycle throws IOException `Cannot open data storage.`, with innerCOM0x80030109 `Failed call to 'IStorage::OpenStorage'.` These observations concern this precise tree: root entry0@1024 child1; marker entry1@1152 left2/right-1; Unrelated entry2@1280 left-1/right-1/child3; Child entry3@1408 has no siblings/children. The mutated sibling pointers are bytes1348 or1352 set to entry index2. They do not establish general behavior for arbitrary tree corruption.

`RootPointerMatrix` records further exact-tree cases: marker.left=self or int.MaxValue throws the storage-open IOException above; marker.right=self or int.MaxValue returns true. Unrelated.left=int.MaxValue returns true, while unrelated.right=int.MaxValue throws the storage-open IOException. Marker name length3 or66 and marker type255 return false. These pointer results demonstrate native behavior is not reproduced by validating every entry eagerly or by ordinary single-path target-name lookup alone. A zero-filled512-byte stream generates only Seek0/Read512 and returns false; the second header read occurs after a plausible compound signature.

`DataSpacesLookupPath` confirms the initial lookup target: renaming Unrelated(length9) to UnrelatedLong(length13) reverses which corrupt sibling causes failure (left fails, right succeeds); renaming it exactly to U+0006 DataSpaces(length11) tolerates both corrupt siblings. This agrees with pinned WPF v10.0.13 [StorageInfo.EnsureStreamInfoCore](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/IO/Packaging/CompoundFile/StorageInfo.cs) obtaining the root DataSpaceManager and [DataSpaceManager's constructor](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/IO/Packaging/CompoundFile/DataSpaceManager.cs) checking that root storage before loading map/definitions/transform metadata.

`DataSpacesInitialization` creates additional independent native marker fixtures, creating neutral DataSpacesX and renaming to U+0006 DataSpaces only after native storage closure. Empty DataSpaces storage, empty Version stream, Version containing16 zero bytes, and DataSpaces as wrong-type root stream all return true. Empty DataSpaceMap throws EndOfStreamException0x80070026; DataSpaceMap containing16 zero bytes throws FileFormatException0x80131537. These facts do not establish broader valid DataSpaces transform behavior.

`MarkerLookupFailures` isolates the second lookup: rename marker entry1 to MiddleNameXX(length12), preserve its left Unrelated(length9), and set its right pointer to int.MaxValue. DataSpaces(length11) takes the intact left path to an absent right child; marker(length16) takes the invalid right pointer. Native returns false, without exception.

The same test injects custom-message callback exceptions at native metadata sector offset1536, after compound headers/FAT/directory opened successfully. Read and Seek behave identically: InvalidOperationException0x80131509 becomes direct InvalidOperationException with default message `Operation is not valid due to the current state of the object.`; IOException0x80131620 becomes direct IOException `I/O error occurred.`; NotSupportedException0x80131515 becomes direct NotSupportedException `Specified method is not supported.` All lose the custom sentinel message and have no inner exception. This differs from early compound-open callbacks, which are wrapped as IOException plus innerCOMException.

Additional native DataSpaces fixtures establish missing transform primary as IOException0x80131620 `Cannot open data stream.`, innerCOMException0x80030002 `Failed call to 'IStorage.OpenStream'.` An empty unreferenced DataSpaceInfo definition stream throws EndOfStreamException0x80070026 without inner exception. DataSpaceInfo/TransformInfo absent or wrongly typed as streams are skipped and detection returns true. `MetadataChildrenFailures` sets child pointer76 of either opened DataSpaceInfo or TransformInfo storage to int.MaxValue; native enumeration emits direct COMException0x80030109 `The docfile has been corrupted. (0x80030109)` without inner exception.

`MetadataEntryNameFailures` changes native DataSpaceInfo definition-stream or TransformInfo definition-storage name length to0,3 or66 without changing normal UTF16 name bytes. All six cases throw direct COMException0x80030109 `The docfile has been corrupted. (0x80030109)` without inner exception.

`MissingDirectorySectors` records initial validation positions. Truncating valid bytes to512 or1024 makes native read the header once, Seek1024/Read512 return0, then throw IOException/innerCOM0x80030109 at1024. Length1535 yields one header read, Seek1024/Read511, and fails at1535. Changing header directory start to missing sector2 yields one header read, Seek1536/Read0, then the same error at1536. Changing FAT directory chain from sector1 to nonexistent sector2 instead yields IOException with innerCOM0x800300FA after two header reads and the FAT read, at1024. These invalid cases have an earlier validation sequence than the ordinary successful callback trace.

`PreflightOrder` confirms invalid sectorShift0 and invalid FATcount2/missing second DIFAT fail at512 immediately after first Length/header read. An absent header-referenced FATsector2 instead causes Seek1536/Read0 before second header read. Swapping the equivalent native FAT/directory layout confirms the missing-sector preflight can target FAT as well as directory: truncated FAT fails at1024/1535; complete swapped bytes return true, ending1024. Successful native probes also query Length twice between header passes and twice after directory reading; the failure traces omit those later queries.

`LengthFailures` confirms native checks CanRead, then CanSeek, before touching Length. A throwing Length getter is invoked twice, with no Read or Seek; InvalidOperationException, IOException and NotSupportedException all become compound-open IOException0x80131620 with innerCOM retaining original HRESULT. This holds for valid1536-byte input and noncompound lengths0,7,512. Unreadable plus throwing Length only invokes CanRead and raises the nonreadable ArgumentException; nonseekable plus throwing Length invokes CanRead/CanSeek and raises the seekability NotSupportedException, without querying Length.

`HeaderEdges` confirms FATcount0 and negative first-directory values -1/-2/-3/-4 fail at512 with innerCOM0x80030109. First-directory0 (the FAT sector) and directory next-sector values -1/-3/-4/0/1 fail at1024 with innerCOM0x800300FA. The FAT sector's own FAT allocation entry can contain -1/-2/-3/-4/0/1 without affecting detection. These cases and missing first directory/FAT sectors, a later missing directory-chain sector and truncated stream positions are now asserted in23 portable tests in `tests/RPF.WindowsBase.Tests/EncryptedPackageEnvelopeHeaderTests.cs`. Their embedded compressed fixture is the independently native-generated root-marker/Unrelated fixture described above, captured before byte-field mutations. The native oracle links that test source alongside the original56 portable probe cases.

## Data-space map reference fixtures

`EncryptedPackageEnvelopeMapLookupTests.cs` is linked unchanged into this native oracle. Its eleven cases passed against Windows Desktop 10.0.13 on 2026-11-06. These fixtures were produced with native `StorageRoot.CreateOnStream` and `StorageInfo`, using the same neutral-name rename technique described above. The map payloads were written independently with `BinaryWriter`: header length 8, entry count, then each entry's length, ordered reference component count/type/padded UTF-16 names, and the padded label `MissingDataSpace`. `EncryptedPackageDataSpaceMapTests.cs` preserves the payload serialization and representative reference paths.

The four homogeneous storage-reference fixtures contain, respectively, an empty root reference, `Documents`, ordered `Documents`/`Pages` components, or one `Documents\Pages` component. Native probing throws `InvalidOperationException` (`Failed to compare two elements in the array.`), with inner `ArgumentException` (`Cannot compare different types.`), while comparing that storage key to the marker's stream reference. This also happens when the marker is renamed to `OtherPackage0000`, before testing whether the stream exists. Final caller stream positions are 2100, 2128, 2148 and 2140 respectively.

Two additional fixtures contain a storage reference and a stream reference in opposite entry orders. Both throw the same comparison error while inserting the map entries. A final fixture contains `EncryptedPackage` and `encryptedpackage` stream references; case-insensitive replacement is accepted and detection succeeds. No referenced data-space definition exists, demonstrating that these checks do not require resolution of the mapping label.
