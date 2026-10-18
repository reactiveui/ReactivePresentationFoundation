# Genuine-reference Color caller

These selected sources and policies are copied unchanged from the executed `/tmp/color-numeric-caller-v2230`; generated bin/obj, receipts, frozen binaries and old actor pins are excluded. The executed replay passed **145 literal checks** (101 core and 44 numeric), with an eight-physical-assembly guard and all 15 closure negatives rejected. The unsupported scalar-left `float * Color` separately failed genuine-reference compilation with CS0019. Frozen caller SHA-256 was `fa1baae6deab352db5fd801ad09f241a3e2e09ddce42609e4d234e489c824b59`. Receipts remain at `/tmp/color-numeric-caller-v2230/receipts` and `/tmp/color-numeric-v2230-caller`.

Build GenuineCaller against the four exact Microsoft.WindowsDesktop.App.Ref 10.0.13 references selected and hash-checked by OfficialReferences.props. Record resolved references and zero-warning strict build logs. Build CallerHost with an external, absolute root-sealed eight-entry actor manifest. This source placement deliberately supplies no actor manifest. Freeze and hash the caller DLL before replay, then recheck caller and actor afterward. Run from this directory with the pinned SDK/runtime from global.json and Directory.Build.props:

```bash
"$DOTNET" build GenuineCaller/GenuineCaller.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REF_DIR" -warnaserror
"$DOTNET" build CallerHost/CallerHost.csproj -c Release -p:ExpectedActorManifest="$CANDIDATE_DIR/CANDIDATE-SHA256SUMS" -warnaserror
# Copy the newly built caller to an immutable, hashed FROZEN_CALLER path first.
"$DOTNET" CallerHost/bin/Release/net10.0/CallerHost.dll "$FROZEN_CALLER" "$CANDIDATE_DIR" "$REPLAY_JSON"
bash run-closure-controls.sh "$DOTNET" "$PWD/CallerHost/bin/Release/net10.0/CallerHost.dll" "$CANDIDATE_DIR" "$NEW_CONTROL_DIR"
"$DOTNET" build CompilerNegative/CompilerNegative.csproj -c Release -p:OfficialReferenceDirectory="$OFFICIAL_REF_DIR"
```

The last command must fail with CS0019 at UnsupportedLeftMultiply.cs; a successful build invalidates the negative premise. Keep the negative project separate from positive builds. All variables denote caller-selected absolute paths, and NEW_CONTROL_DIR must not already exist. Caller projects use the executed framework-dependent output paths shown above; the focused fixture separately uses RID linux-x64.

This is official-reference compilation followed by RPF execution on Linux .NET 10.0.13. It does not execute Microsoft Windows WPF, and establishes no ICC, native ABI, rendering, complete Color or whole-framework parity.
