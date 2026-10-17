# RibbonControlLength parity V295 — HOLD

Preparation only. No caller/host build, genuine execution, product implementation, product project, test run, metadata closure, or acceptance has occurred in this preparation. The current inventory cohort is three absent types and 30 declaration rows: `RibbonControlLength` (20), `RibbonControlLengthConverter` (5), and `RibbonControlLengthUnitType` (5), all owned by `System.Windows.Controls.Ribbon`. The exact enum is `RibbonControlLengthUnitType`; its declared members are Auto, Pixel, Item, and Star.

`GenuineCaller` uses direct public C# calls compiled solely against the retained canonical Desktop 10.0.13 Ribbon reference. It has no RPF project/assembly reference. `CallerHost` loads an actor and the unchanged caller into a separate assembly load context and resolves WPF dependencies only from the actor directory. Both projects are isolated from repository build/analyzer inheritance by local Directory.Build files. Guidance sources are outside project directory boundaries and never compiled. No Goldens, expected results, stubs, or substitute official implementation are present.

The retained genuine actor is from Desktop runtime **10.0.12 win-x64**; it is not claimed to be runtime 10.0.13. Its SHA256 matches the Ribbon member in the retained official runtime package. The canonical 10.0.13 reference is byte-identical to the cached NuGet reference. Exact paths, hashes, package comparison, source URLs, MIT license, and the HTTP 403 source-commit limitation are recorded in [Guidance/PROVENANCE.md](Guidance/PROVENANCE.md). Preparation located these PE files but did not execute-load either one.

The root executor can run this exact command from `/workspace/ReactivePresentationFoundation`, using a fresh absolute output path:

```sh
bash validation/RibbonControlLengthParityV295/capture-genuine.sh /workspace/ReactivePresentationFoundation/artifacts/ribbon-control-length-v295-genuine-001
```

The script performs the following exact builds before freezing the caller/host:

```sh
dotnet build validation/RibbonControlLengthParityV295/GenuineCaller/GenuineCaller.csproj -c Release -p:TargetFramework=net10.0
dotnet build validation/RibbonControlLengthParityV295/CallerHost/CallerHost.csproj -c Release -p:TargetFramework=net10.0
```

It retains build stdout/stderr, checks preparation/input manifests, verifies canonical/cache reference and package/runtime byte equality, copies source/document/reference closure, freezes caller/host bytes, records full SHA256 and managed MVID/assembly-reference inventories before and after, and captures availability separately from the full matrix. It always attempts `Run` even if availability failed and returns a failing exit if either attempt fails. It never creates a successful parity verdict. Build failure halts with its original build logs retained; runtime failure preserves raw JSON/stdout, stderr, and exit status.

After capture, these commands reproduce the two genuine invocations with unchanged bytes:

```sh
dotnet artifacts/ribbon-control-length-v295-genuine-001/frozen-host/CallerHost.dll artifacts/resource-reference-exception/oracle/System.Windows.Controls.Ribbon.dll artifacts/ribbon-control-length-v295-genuine-001/frozen-caller/RibbonControlLengthReferenceCaller.dll Availability genuine
dotnet artifacts/ribbon-control-length-v295-genuine-001/frozen-host/CallerHost.dll artifacts/resource-reference-exception/oracle/System.Windows.Controls.Ribbon.dll artifacts/ribbon-control-length-v295-genuine-001/frozen-caller/RibbonControlLengthReferenceCaller.dll Run genuine
```

Root must inspect `availabilityEstablished`, all nine availability observations including descriptor invocation, outer failures, bindings, and full nested errors. A file, zero host exit, expected-looking throw, or serialized error is insufficient by itself to establish a valid oracle. Reference assemblies are rejected as actors. Missing resources/native initialization/type-load/dependency failures remain blockers; none are normalized into expected results. Exceptions retain original type, message, HResult, parameter, stack, inner tree, loader exceptions, and aggregate children. Return-value doubles alone receive invariant strings and exact IEEE bits for JSON safety. Descriptor invocation retains its own result/error alongside member, argument, and completeness metadata.

The full caller covers both constructors across signed zero, negative/positive finite values, subnormals, extremes, integer-overflow boundaries, NaN, infinities, near-one values, valid units and undefined enum values; default/Auto/value/unit/flags; typed, boxed, interface equality, operators, hashes; converter capabilities and unsupported/null types; numeric, enum, boolean, character, object, null, DateTime and DBNull inputs; invariant/fr-FR/de-DE/null cultures; explicit current culture; whitespace/case/malformed/exponent/overflow parsing; `items`, `px`, `*`, `in`, `cm`, `pt` plus invalid units; formatting; TypeDescriptor discovery; and InstanceDescriptor construction, member, arguments, completeness, and invocation. Equalities use every pair of valid sampled values. Row IDs use exact IEEE bits so +0 and -0 cases remain distinct. No result/throw counts are claimed until root executes and inventories the output.

Keep the frozen official-reference caller bytes for later actual-product replay. Once the root executor has created a reviewable Ribbon actor with its dependencies, the replay command substitutes only the actor and origin:

```sh
dotnet artifacts/ribbon-control-length-v295-genuine-001/frozen-host/CallerHost.dll /absolute/path/to/product/System.Windows.Controls.Ribbon.dll artifacts/ribbon-control-length-v295-genuine-001/frozen-caller/RibbonControlLengthReferenceCaller.dll Run product
```

Do not rebuild the caller against product sources. Product implementation and project integration remain on HOLD pending root review of the genuine capture and a bounded implementation decision. Ribbon UI controls, rendering, layout, resource infrastructure, and control dependencies are excluded from this cohort; this preparation does not authorize their addition. Any later acceptance must separately close actual assembly ownership, strict 30-row metadata, required tests and coverage, and source/build provenance. Nothing here certifies full Ribbon, native Windows, package, all-TFM, or clean-main acceptance.
