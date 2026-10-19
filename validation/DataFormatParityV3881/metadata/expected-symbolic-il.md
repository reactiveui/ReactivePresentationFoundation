# Symbolic body expectations

Raw tokens, offsets, short/long branch encodings, local numbering, metadata row order, and compiler-specific null-guard expansion are not parity requirements. Decode calls and fields symbolically.

## `DataFormat::.ctor(string name, int id)`

1. Call `System.Object::.ctor()` on `this`.
2. Perform the semantic equivalent of `ArgumentNullException.ThrowIfNull(name)` before dereferencing or storing either input. A null input must throw `ArgumentNullException` with `ParamName == "name"`.
3. Read `name.Length` and compare it with zero. No trimming, whitespace test, normalization, interning, lookup, registration, or OLE call may occur.
4. On exactly the zero-length path, obtain `DataFormatResources.DataObject_EmptyFormatNotAllowed` using `CurrentUICulture` and throw `new ArgumentException(message)`. The called exception constructor must be `ArgumentException(String)`, leaving `ParamName` null. Neither field may be stored first.
5. On the nonempty path, store the exact `name` reference into `<Name>k__BackingField` and the exact signed `id` bits into `<Id>k__BackingField`, then return.

## Accessors

- `get_Name()` loads `this.<Name>k__BackingField` and returns it.
- `get_Id()` loads `this.<Id>k__BackingField` and returns it.
- Neither accessor allocates, converts, validates, looks up, registers, or mutates.

## Resource helper adaptation

The helper initializes one private static `ResourceManager` from `typeof(DataFormatResources)`. Its sole accessor calls `ResourceManager.GetString("DataObject_EmptyFormatNotAllowed", CultureInfo.CurrentUICulture)` and returns the result. The helper and generated resource machinery must expose zero public/protected rows.

## Disclosed private difference

Official source declares the generic `System.Private.Windows.Ole.IDataFormat<DataFormat>` contract and its explicit static `Create`, which simply constructs `new DataFormat(name, id)`. Compiled runtime metadata expands that source shape to two direct interface rows (nongeneric `IDataFormat` and generic `IDataFormat<DataFormat>`), virtual/final/new-slot getter flags `2534`, and one explicit `Create` with flags `145` plus one MethodImpl mapping. REF omits all interface rows and `Create`, and keeps getter flags `2182`. Candidate omission and nonvirtual getters are required by this packet's REF-scoped decision; every runtime-only difference must remain visible rather than being normalized away or mislabeled as whole-private-shape equality.
