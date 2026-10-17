# Int32Collection conversion parity V287 — preparation only

The cohort is `System.Windows.Media.Int32CollectionConverter` (sealed) and `System.Windows.Media.Converters.Int32CollectionValueSerializer` (unsealed), both owned by PresentationCore. The latest starting worklist is `docs/api-parity-worklist-2026-10-17-0009.json`: two absent types, ten strict/SDK debt rows, five declared rows each (constructor and four overrides). Genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 PresentationCore XML confirms both exact namespaces, methods and parameter names. Captured reference DLL hashes were checked against that installed reference package and match; see `Guidance/provenance.json`.

`GenuineCaller` compiles public typed calls, including named arguments, against the retained genuine PresentationCore, WindowsBase and System.Xaml reference assemblies. It has no RPF project or implementation reference. Separate `CallerHost` loads the selected actor and its directory dependencies in an isolated AssemblyLoadContext. Missing PresentationCore, WindowsBase or System.Xaml dependencies cannot silently fall back to the default context. In genuine mode, any loaded `RPF.*` dependency fails availability.

No actual-derived goldens, stub expectations, exception rewriting or learned outputs exist here. This preparer did not build projects, run tests, execute a genuine capture, modify product files, use Git, or use Python. Prepared projects and drafts have not been compiled. Only the root executor performs those operations.

## Root execution and freeze commands

From `/workspace/ReactivePresentationFoundation`, after activating the repository toolchain:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
bash validation/Int32CollectionConversionParityV287/capture-genuine.sh /workspace/scratch/int32-collection-conversion-v287-genuine
```

The script requires a fresh absolute destination and builds only the independent caller and host. Before building, it checks all six selected genuine input DLLs against the prepared identity ledger. It snapshots all six source/project inputs and the canonical compile references, freezes caller DLL/PDB bytes and host artifacts before execution, captures both availability and the entire matrix, and checks host/caller/source/reference/genuine-runtime hashes afterward. Raw stdout, stderr and exit codes remain separate. The frozen csproj defaults to its original canonical reference paths; `closure/reference` retains those identical compile bytes. A relocated source-closure build can pass `-p:OfficialReferenceDirectory=/absolute/capture/closure/reference`. Replay always uses the already frozen DLL.

The exact underlying build and invocation commands are:

```sh
dotnet build validation/Int32CollectionConversionParityV287/GenuineCaller/GenuineCaller.csproj -c Release -p:TargetFramework=net10.0
dotnet build validation/Int32CollectionConversionParityV287/CallerHost/CallerHost.csproj -c Release -p:TargetFramework=net10.0
dotnet /workspace/scratch/int32-collection-conversion-v287-genuine/frozen-host/CallerHost.dll artifacts/resource-reference-exception/oracle/PresentationCore.dll /workspace/scratch/int32-collection-conversion-v287-genuine/frozen-caller/Int32CollectionConversionReferenceCaller.dll Availability genuine
dotnet /workspace/scratch/int32-collection-conversion-v287-genuine/frozen-host/CallerHost.dll artifacts/resource-reference-exception/oracle/PresentationCore.dll /workspace/scratch/int32-collection-conversion-v287-genuine/frozen-caller/Int32CollectionConversionReferenceCaller.dll Run genuine
```

Inspect `availabilityEstablished`, every availability error, stdout/stderr and exit statuses. Exit 1 is an outer host failure; exit 2 means successful host completion with failed availability or an unexpected product dependency. A JSON file, a normal-looking capability result or a captured exception is not successful genuine availability. Both entrypoints preserve original recursive exception type, message, HResult, parameter, stack, inner exception and ReflectionTypeLoadException loader diagnostics. `Run` repeats the availability gate internally and retains its complete result even when blocked; it cannot silently promote a blocked genuine matrix to a successful oracle.

The envelope contains the raw caller JSON strings, selected method/origin, actor and frozen-caller path/SHA256/MVID, and all actor-context managed assembly bindings. Native PresentationCore module/static initialization may block real collection operations on this host. Preserve those original failures and report the limitation. Do not replace them with source-guidance guesses or actual-product outputs.

For later product replay, keep the frozen caller bytes unchanged, substitute only the actor path and set the final argument to `product`. Do not recompile against RPF. Exact comparison must distinguish semantic results and exception contracts from diagnostic stack/path differences; preserve original diagnostics in retained evidence regardless of comparison representation. Root is responsible for actual metadata, complete product builds/tests and collector validation.

## Reachability and dependencies

The public caller records declared surface flags, base types, interfaces, custom attributes, parameter names/flags and return types. Its matrix covers converter null/string/unsupported/InstanceDescriptor capabilities, including base fallbacks; integer grammar/bounds/overflow; empty input, whitespace, repeated/leading/trailing separators and malformed tokens; invariant/en-US/fr-FR/de-DE/ar-SA/custom-sign/null cultures; wrong/null source and destination values; descriptor invocation success/null/wrong type/throw and completeness; empty/signed/extreme/repeated/frozen collections; culture-sensitive converter output; invariant-English serializer output; round trips; TypeDescriptor and ValueSerializer discovery; and passive/null/hostile contexts with callback traces. Current culture and UI culture are restored in `finally`. Each potentially blocked collection construction stays inside a case catch, so one initialization failure does not discard later rows.

ProductDraft contains the straightforward source-guided implementations only. It is outside both project directories and cannot be compiled accidentally by either project. It uses existing `src/RPF.PresentationCore/Media3D/Int32Collection.cs` and the existing ValueSerializer/IValueSerializerContext contracts. Canonical internal `ConvertToString(null, provider)` is adapted to that collection's public `ToString(provider)`; serializer formatting uses an explicit en-US provider, matching upstream's invariant-English intent. These adapters do not certify the existing collection's behavior.

The retained upstream collection uses TokenizerHelper for parsing. The existing product collection uses `Split(...RemoveEmptyEntries)`, which may differ on malformed separators and Unicode whitespace. This is a dependency risk exposed by the matrix, not a request to change collection behavior within this two-type draft. Product collection attributes may also affect discovery; discovery rows retain whatever the genuine and actual actors expose.

## MIT source provenance

`Guidance` contains original generated dotnet/wpf `v10.0.0` sources and MIT license downloaded directly over HTTPS on 2026-10-17. Original headers are preserved. These files are research guidance and excluded from compilation. They are tag-addressed and SHA256-pinned, with no commit-id claim; exact URLs/hashes are in `Guidance/provenance.json` and `Guidance/SHA256SUMS`. Source guidance is separate from genuine reference declarations and from future genuine runtime evidence.
